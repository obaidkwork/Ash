using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace Ash;

public sealed record UpdateRelease(Version Version,string AssetName,Uri Url,long Size,string Sha256,string Notes);

public static class UpdateCatalog
{
    public const string ReleasesApi="https://api.github.com/repos/obaidkwork/Ash/releases?per_page=50";
    public static string AssetName(Version version)=>$"Ash-{version.ToString(3)}-Windows-x64-Setup.exe";
    public static string DownloadUrl(Version version)=>$"https://github.com/obaidkwork/Ash/releases/download/v{version.ToString(3)}/{AssetName(version)}";
    public static UpdateRelease? Select(string json, Version current)
    {
        using var doc=JsonDocument.Parse(json);
        if(doc.RootElement.ValueKind!=JsonValueKind.Array)throw new InvalidDataException("Unexpected GitHub release response.");
        UpdateRelease? best=null;
        foreach(var release in doc.RootElement.EnumerateArray())
        {
            if(release.ValueKind!=JsonValueKind.Object||!release.TryGetProperty("draft",out var draft)||draft.ValueKind!=JsonValueKind.False)continue;
            if(!release.TryGetProperty("tag_name",out var tagElement)||tagElement.ValueKind!=JsonValueKind.String)continue;
            var tag=tagElement.GetString()!;
            if(!tag.StartsWith('v')||!Version.TryParse(tag[1..],out var version)||version.Build<0||version.Revision!=-1||tag!="v"+version.ToString(3)||version<=current)continue;
            if(!release.TryGetProperty("assets",out var assets)||assets.ValueKind!=JsonValueKind.Array)continue;
            foreach(var asset in assets.EnumerateArray())
            {
                if(asset.ValueKind!=JsonValueKind.Object||!asset.TryGetProperty("name",out var name)||name.ValueKind!=JsonValueKind.String||name.GetString()!=AssetName(version))continue;
                if(!asset.TryGetProperty("state",out var state)||state.ValueKind!=JsonValueKind.String||state.GetString()!="uploaded")continue;
                if(!asset.TryGetProperty("browser_download_url",out var url)||url.ValueKind!=JsonValueKind.String||url.GetString()!=DownloadUrl(version))continue;
                if(!asset.TryGetProperty("size",out var size)||size.ValueKind!=JsonValueKind.Number||!size.TryGetInt64(out var bytes)||bytes<1||bytes>512L*1024*1024)continue;
                if(!asset.TryGetProperty("digest",out var digest)||digest.ValueKind!=JsonValueKind.String)continue;
                var hash=digest.GetString()!;
                if(hash.Length!=71||!hash.StartsWith("sha256:",StringComparison.Ordinal)||!hash.AsSpan(7).ToArray().All(Uri.IsHexDigit))continue;
                var notes=release.TryGetProperty("body",out var body)&&body.ValueKind==JsonValueKind.String?body.GetString()??"":"";
                if(best==null||version>best.Version)best=new(version,AssetName(version),new Uri(DownloadUrl(version)),bytes,hash[7..].ToLowerInvariant(),notes);
            }
        }
        return best;
    }
    public static bool IsAssetRedirect(Uri uri) => uri.IsAbsoluteUri&&uri.Scheme=="https"&&uri.IsDefaultPort&&uri.UserInfo.Length==0&&
        (uri.Host is "release-assets.githubusercontent.com" or "objects.githubusercontent.com" or "github-releases.githubusercontent.com");
    public static async Task<bool> VerifyFile(string path,UpdateRelease release,CancellationToken token=default)
    {
        var info=new FileInfo(path);
        if(!info.Exists||info.Length!=release.Size)return false;
        await using var file=info.OpenRead();
        var hash=Convert.ToHexString(await SHA256.HashDataAsync(file,token));
        return hash.Equals(release.Sha256,StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class UpdaterClient:IDisposable
{
    readonly HttpClient client=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromMinutes(10)};
    public UpdaterClient(){client.DefaultRequestHeaders.UserAgent.ParseAdd("AshBrowser/1.0");}
    public async Task<UpdateRelease?> Check(Version current,CancellationToken token)
    {
        using var req=new HttpRequestMessage(HttpMethod.Get,UpdateCatalog.ReleasesApi);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var response=await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead,token);
        response.EnsureSuccessStatusCode();
        if(response.Content.Headers.ContentLength>8*1024*1024)throw new IOException("GitHub release response is too large.");
        // Bounded response even when the server does not provide Content-Length.
        await using var input=await response.Content.ReadAsStreamAsync(token);
        using var buffer=new MemoryStream();var block=new byte[65536];
        int n;while((n=await input.ReadAsync(block,token))!=0){if(buffer.Length+n>8*1024*1024)throw new IOException("GitHub release response is too large.");buffer.Write(block,0,n);}
        return UpdateCatalog.Select(System.Text.Encoding.UTF8.GetString(buffer.ToArray()),current);
    }
    public async Task<string> Download(UpdateRelease release,string folder,IProgress<double> progress,CancellationToken token)
    {
        if(release.Url.AbsoluteUri!=UpdateCatalog.DownloadUrl(release.Version)||release.AssetName!=UpdateCatalog.AssetName(release.Version))throw new IOException("Unexpected update asset.");
        Directory.CreateDirectory(folder);
        var file=Path.Combine(folder,release.AssetName);var temp=file+".partial";
        HttpResponseMessage? response=null;
        try
        {
            var url=release.Url;
            for(int i=0;i<4;i++)
            {
                response=await client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,token);
                if((int)response.StatusCode is >=300 and <400)
                {
                    var location=response.Headers.Location;
                    response.Dispose();response=null;
                    if(location==null||!location.IsAbsoluteUri||!UpdateCatalog.IsAssetRedirect(location))throw new IOException("Unexpected update download redirect.");
                    url=location;continue;
                }
                break;
            }
            if(response==null)throw new IOException("Too many update redirects.");
            response.EnsureSuccessStatusCode();
            if(response.Content.Headers.ContentLength is long length&&length!=release.Size)throw new IOException("Update size does not match GitHub.");
            await using(var input=await response.Content.ReadAsStreamAsync(token))
            await using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true))
            {
                long done=0;var buffer=new byte[65536];int n;
                while((n=await input.ReadAsync(buffer,token))!=0){done+=n;if(done>release.Size)throw new IOException("Update exceeded the published size.");await output.WriteAsync(buffer.AsMemory(0,n),token);progress.Report((double)done/release.Size);}
                await output.FlushAsync(token);
            }
            if(!await UpdateCatalog.VerifyFile(temp,release,token))throw new IOException("Update checksum did not match the GitHub asset. The installer was not started.");
            File.Move(temp,file);
            return file;
        }
        finally{response?.Dispose();if(File.Exists(temp))File.Delete(temp);}
    }
    public void Dispose()=>client.Dispose();
}

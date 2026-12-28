using System.IO;
using System.Text.Json;

namespace Ash;

// Review this local package before granting its code access to the normal profile.
// WebView2 requires the unpacked folder to remain available at its original path.
internal sealed record ExtensionManifest(string Directory,string Name,string Version,int ManifestVersion,string[] Permissions,string[] OptionalPermissions,string[] SiteMatches,string Json)
{
    public static ExtensionManifest Read(string directory)
    {
        directory=Path.GetFullPath(directory);
        if(!System.IO.Directory.Exists(directory))throw new IOException("Choose an unpacked extension folder.");
        var path=Path.Combine(directory,"manifest.json");
        var file=new FileInfo(path);
        if(!file.Exists||file.Length>1024*1024||file.Length<2)throw new IOException("Choose the folder containing a valid manifest.json (up to 1 MB).");
        if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0||(file.Attributes&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Choose a normal local extension folder, not a linked folder or manifest.");
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        using var doc=JsonDocument.Parse(stream,new(){MaxDepth=32});
        var root=doc.RootElement;
        if(root.ValueKind!=JsonValueKind.Object)throw new IOException("The extension manifest must be a JSON object.");
        if(root.EnumerateObject().GroupBy(x=>x.Name,StringComparer.Ordinal).Any(x=>x.Count()>1))
            throw new IOException("The manifest contains duplicate fields.");
        string Field(string key,int maximum)
        {
            if(!root.TryGetProperty(key,out var value)||value.ValueKind!=JsonValueKind.String||value.GetString() is not string s||s.Length==0||s.Length>maximum||string.IsNullOrWhiteSpace(s)||s.Any(char.IsControl))
                throw new IOException("The extension manifest is missing a valid "+key+".");
            return s;
        }
        var name=Field("name",256);var version=Field("version",32);
        if(!root.TryGetProperty("manifest_version",out var manifest)||!manifest.TryGetInt32(out int mv)||mv is not (2 or 3))
            throw new IOException("Only standard Chromium Manifest V2 or V3 extension folders can be reviewed. Runtime support varies.");
        static string[] Strings(JsonElement value)
        {
            if(value.ValueKind!=JsonValueKind.Array)throw new IOException("Invalid permissions or site matches in manifest.");
            var result=new List<string>();
            foreach(var entry in value.EnumerateArray())
            {
                if(entry.ValueKind!=JsonValueKind.String||entry.GetString() is not string s||s.Length==0||s.Length>4096||s.Any(char.IsControl))
                    throw new IOException("Invalid permissions or site matches in manifest.");
                result.Add(s);
                if(result.Count>512)throw new IOException("Too many permissions or site matches to review.");
            }
            return result.ToArray();
        }
        string[] ReadList(string key)=>root.TryGetProperty(key,out var value)?Strings(value):[];
        var permissions=ReadList("permissions").Concat(ReadList("host_permissions")).Distinct(StringComparer.Ordinal).ToArray();
        var optional=ReadList("optional_permissions").Concat(ReadList("optional_host_permissions")).Distinct(StringComparer.Ordinal).ToArray();
        if(permissions.Concat(optional).Contains("nativeMessaging",StringComparer.OrdinalIgnoreCase))
            throw new IOException("Ash does not install extensions requesting native messaging (communication with programs on this PC).");
        var sites=new List<string>();
        if(root.TryGetProperty("content_scripts",out var scripts))
        {
            if(scripts.ValueKind!=JsonValueKind.Array)throw new IOException("Invalid content scripts in manifest.");
            foreach(var script in scripts.EnumerateArray())
            {
                if(script.ValueKind!=JsonValueKind.Object||!script.TryGetProperty("matches",out var matches))throw new IOException("Content scripts must specify website matches.");
                sites.AddRange(Strings(matches));
                if(sites.Count>512)throw new IOException("Too many content script sites to review.");
            }
        }
        // Full manifest available for review without executing extension code.
        var formatted=JsonSerializer.Serialize(root,new JsonSerializerOptions{WriteIndented=true});
        return new(directory,name,version,mv,permissions,optional,sites.Distinct(StringComparer.Ordinal).ToArray(),formatted);
    }
    public string PermissionSummary()
    {
        static string Join(string[] values)=>values.Length==0?"None declared":string.Join("\n",values);
        return $"Required permissions and requested hosts\n{Join(Permissions)}\n\nOptional permissions and requested hosts\n{Join(OptionalPermissions)}\n\nContent script sites\n{Join(SiteMatches)}";
    }
}

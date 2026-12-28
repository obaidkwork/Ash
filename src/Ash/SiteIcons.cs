using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ash;

// Website-provided favicon, never a third-party icon lookup. Cache only ordinary profile icons.
internal sealed class SiteIcons
{
    readonly string directory;
    readonly bool persistent;
    readonly Dictionary<string,ImageSource> memory=new();
    readonly HashSet<string> attempted=new();
    static readonly HttpClient http=new(new HttpClientHandler{UseCookies=false,UseDefaultCredentials=false,AllowAutoRedirect=false,AutomaticDecompression=DecompressionMethods.All}){Timeout=TimeSpan.FromSeconds(6)};
    public SiteIcons(string directory,bool persistent){this.directory=directory;this.persistent=persistent;}
    static string? Origin(string url)=>Address.IsWeb(url)?new Uri(url).GetLeftPart(UriPartial.Authority):null;
    string FileFor(string origin)=>Path.Combine(directory,"Favicons",Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(origin)))+".png");
    public ImageSource? Find(string url)
    {
        var origin=Origin(url);if(origin==null)return null;
        if(memory.TryGetValue(origin,out var value))return value;
        if(!persistent)return null;
        try{var p=FileFor(origin);if(!File.Exists(p)||new FileInfo(p).Length>256*1024)return null;using var stream=File.OpenRead(p);var image=Decode(stream);memory[origin]=image;return image;}catch{return null;}
    }
    static BitmapSource Decode(Stream stream)
    {
        var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
        var frame=decoder.Frames.OrderBy(f=>Math.Abs(f.PixelWidth-48)).First();
        if(frame.PixelWidth<=0||frame.PixelHeight<=0||frame.PixelWidth>1024||frame.PixelHeight>1024)throw new IOException("Invalid favicon size.");
        var factor=Math.Min(1,64d/Math.Max(frame.PixelWidth,frame.PixelHeight));
        BitmapSource bitmap=factor<1?new TransformedBitmap(frame,new ScaleTransform(factor,factor)):frame;
        var bgra=new FormatConvertedBitmap(bitmap,PixelFormats.Bgra32,null,0);
        int stride=bgra.PixelWidth*4;var bytes=new byte[stride*bgra.PixelHeight];bgra.CopyPixels(bytes,stride,0);
        var copy=BitmapSource.Create(bgra.PixelWidth,bgra.PixelHeight,96,96,PixelFormats.Bgra32,null,bytes,stride);copy.Freeze();return copy;
    }
    public ImageSource? Remember(string url,Stream stream)
    {
        var origin=Origin(url);if(origin==null)return null;
        try{
            var bitmap=Decode(stream);memory[origin]=bitmap;
            if(persistent)
            {
                var path=FileFor(origin);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                // Atomic replacement lets adjacent windows share the cache.
                var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{using(var file=new FileStream(tmp,FileMode.CreateNew)){var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));encoder.Save(file);}File.Move(tmp,path,true);}
                finally{if(File.Exists(tmp))File.Delete(tmp);}
            }
            return bitmap;
        }catch{return memory.GetValueOrDefault(origin);}
    }
    public async Task<ImageSource?> Fetch(string url)
    {
        var origin=Origin(url);if(origin==null||!persistent)return null;
        var cached=Find(url);if(cached!=null)return cached;
        if(!attempted.Add(origin))return null;
        try{
            var uri=new Uri(origin+"/favicon.ico");
            using var response=await http.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead);
            if(!response.IsSuccessStatusCode||response.Content.Headers.ContentLength>256*1024)return null;
            using var stream=await response.Content.ReadAsStreamAsync();using var data=new MemoryStream();var buffer=new byte[8192];
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(6));
            int read;
            while((read=await stream.ReadAsync(buffer,timeout.Token))>0)
            {
                if(data.Length+read>256*1024)return null;data.Write(buffer,0,read);
            }
            data.Position=0;return Remember(origin,data);
        }catch{return null;}
    }
}

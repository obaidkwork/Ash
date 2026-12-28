using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ash;

// Actual website-provided favicons. Same-profile windows share in-flight fetches and get
// notified about changes; Private windows keep a per-window memory-only cache and never
// perform HTTP discovery or access another window's disk cache.
internal sealed class SiteIcons
{
    const int MaxIconBytes=512*1024,MaxHtmlBytes=384*1024;
    static readonly TimeSpan FreshFor=TimeSpan.FromHours(12),RetryAfter=TimeSpan.FromMinutes(2);
    readonly string directory;
    readonly bool persistent;
    readonly Cache cache;
    string theme="Dark";
    public string Theme=>theme;
    // Raised for the changed canonical origin and only for the receiver's current theme.
    public event Action<string>? Changed;
    readonly record struct Key(string Origin,string Theme);
    sealed record Entry(BitmapSource Image,string Fingerprint,DateTime Stamp,long Revision);
    sealed class Cache
    {
        public readonly Dictionary<Key,Entry> Memory=new();
        public readonly Dictionary<Key,Task<ImageSource?>> Pending=new();
        public readonly Dictionary<Key,DateTime> Failed=new();
        public readonly HashSet<Key> DiskChecked=new();
        public readonly List<WeakReference<SiteIcons>> Listeners=new();
        public long Revision;
    }
    static readonly Dictionary<string,Cache> Profiles=new(StringComparer.OrdinalIgnoreCase);
    static readonly HttpClient direct=new(new HttpClientHandler{UseCookies=false,UseDefaultCredentials=false,AllowAutoRedirect=false,AutomaticDecompression=DecompressionMethods.All}){Timeout=Timeout.InfiniteTimeSpan};
    // An icon declared by a site can be on its CDN. Cross-origin requests only use HTTPS,
    // are anonymous, and pin the actual connection to public IPs to avoid an arbitrary
    // document redirecting the icon fetcher onto an intranet/loopback endpoint.
    static readonly HttpClient publicOnly=new(new SocketsHttpHandler
    {
        UseCookies=false,AllowAutoRedirect=false,AutomaticDecompression=DecompressionMethods.All,UseProxy=false,ConnectTimeout=TimeSpan.FromSeconds(4),
        ConnectCallback=ConnectPublic
    }){Timeout=Timeout.InfiniteTimeSpan};
    public SiteIcons(string directory,bool persistent)
    {
        this.directory=Path.GetFullPath(directory);this.persistent=persistent;
        if(persistent){lock(Profiles){if(!Profiles.TryGetValue(this.directory,out var existing))Profiles[this.directory]=existing=new();cache=existing;}}
        else cache=new();
        cache.Listeners.RemoveAll(x=>!x.TryGetTarget(out _));
        cache.Listeners.Add(new(this));
    }
    public void SetTheme(string? value)=>theme=NormalizeTheme(value);
    static string NormalizeTheme(string? value)=>value?.Equals("Light",StringComparison.OrdinalIgnoreCase)==true?"Light":"Dark";
    static string? Origin(string url)=>Address.IsWeb(url)?new Uri(url).GetLeftPart(UriPartial.Authority):null;
    public static bool SameOrigin(string a,string b)=>Origin(a) is string first&&Origin(b)==first;
    // Preserve a real site's artwork. A low-contrast transparent mark can be put on a
    // small contrasting neutral plate by the caller rather than recoloring its logo.
    public bool NeedsContrastPlate(ImageSource image)
    {
        if(image is not BitmapSource bitmap||bitmap.PixelWidth<=0||bitmap.PixelHeight<=0||bitmap.PixelWidth>128||bitmap.PixelHeight>128)return false;
        try
        {
            var bgra=bitmap.Format==PixelFormats.Bgra32?bitmap:new FormatConvertedBitmap(bitmap,PixelFormats.Bgra32,null,0);
            int stride=bgra.PixelWidth*4;var bytes=new byte[stride*bgra.PixelHeight];bgra.CopyPixels(bytes,stride,0);
            double Linear(byte c){var v=c/255d;return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);}
            double background=Linear(theme=="Light"?(byte)245:(byte)32);
            double visible=0,low=0;
            for(int i=0;i<bytes.Length;i+=4)
            {
                if(bytes[i+3]<80)continue;
                double weight=bytes[i+3]/255d;
                double foreground=.2126*Linear(bytes[i+2])+.7152*Linear(bytes[i+1])+.0722*Linear(bytes[i]);
                double contrast=(Math.Max(foreground,background)+.05)/(Math.Min(foreground,background)+.05);
                visible+=weight;if(contrast<2.2)low+=weight;
            }
            return visible>0&&low/visible>.72;
        }catch{return false;}
    }
    public Brush ContrastPlate=>theme=="Light"?Brushes.DarkSlateGray:Brushes.WhiteSmoke;
    Key? KeyFor(string url,string? forTheme=null)=>Origin(url) is string origin?new Key(origin,NormalizeTheme(forTheme??theme)):null;
    string FileFor(Key key)=>Path.Combine(directory,"Favicons",key.Theme.ToLowerInvariant(),Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key.Origin)))+".png");
    public ImageSource? Find(string url)=>KeyFor(url) is Key key?Find(key)?.Image:null;
    Entry? Find(Key key)
    {
        if(cache.Memory.TryGetValue(key,out var value))return value;
        if(!persistent||!cache.DiskChecked.Add(key))return null;
        try
        {
            var path=FileFor(key);if(!File.Exists(path)||new FileInfo(path).Length>MaxIconBytes)return null;
            using var stream=File.OpenRead(path);var bitmap=Decode(stream,out var fingerprint);
            return cache.Memory[key]=new(bitmap,fingerprint,File.GetLastWriteTimeUtc(path),++cache.Revision);
        }catch{return null;}
    }
    static BitmapSource Decode(Stream stream,out string fingerprint)
    {
        if(stream.CanSeek){stream.Position=0;if(stream.Length>MaxIconBytes)throw new IOException("Favicon is too large.");}
        // WPF's lazy decoders need a seekable stream. Copy bounded data before decoding so
        // memory remains independent of WebView2's asynchronous returned image stream.
        using var input=new MemoryStream();var buffer=new byte[8192];int count;
        while((count=stream.Read(buffer,0,buffer.Length))>0)
        {if(input.Length+count>MaxIconBytes)throw new IOException("Favicon is too large.");input.Write(buffer,0,count);}
        if(input.Length==0)throw new IOException("Favicon is empty.");
        input.Position=0;
        var decoder=BitmapDecoder.Create(input,BitmapCreateOptions.PreservePixelFormat|BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
        if(decoder is not (PngBitmapDecoder or IconBitmapDecoder or JpegBitmapDecoder or GifBitmapDecoder or BmpBitmapDecoder))throw new IOException("Unsupported favicon image.");
        var frame=decoder.Frames.Where(f=>f.PixelWidth>0&&f.PixelHeight>0&&f.PixelWidth<=1024&&f.PixelHeight<=1024)
            .OrderBy(f=>Math.Abs(Math.Min(f.PixelWidth,f.PixelHeight)-64)+(Math.Min(f.PixelWidth,f.PixelHeight)<24?96:0)).FirstOrDefault();
        if(frame==null)throw new IOException("Invalid favicon dimensions.");
        var factor=Math.Min(1,96d/Math.Max(frame.PixelWidth,frame.PixelHeight));
        BitmapSource bitmap=factor<1?new TransformedBitmap(frame,new ScaleTransform(factor,factor)):frame;
        var bgra=new FormatConvertedBitmap(bitmap,PixelFormats.Bgra32,null,0);
        int stride=bgra.PixelWidth*4;var bytes=new byte[stride*bgra.PixelHeight];bgra.CopyPixels(bytes,stride,0);
        fingerprint=bgra.PixelWidth+"x"+bgra.PixelHeight+":"+Convert.ToHexString(SHA256.HashData(bytes));
        var copy=BitmapSource.Create(bgra.PixelWidth,bgra.PixelHeight,96,96,PixelFormats.Bgra32,null,bytes,stride);copy.Freeze();return copy;
    }
    public ImageSource? Remember(string url,Stream stream,string? expectedTheme=null)
    {
        if(expectedTheme!=null&&NormalizeTheme(expectedTheme)!=theme)return null;
        if(KeyFor(url) is not Key key)return null;
        try{var bitmap=Decode(stream,out var fingerprint);return Save(key,bitmap,fingerprint);}
        catch{return Find(key)?.Image;}
    }
    ImageSource Save(Key key,BitmapSource bitmap,string fingerprint)
    {
        var previous=Find(key);bool different=previous?.Fingerprint!=fingerprint;
        // Fresh runtime observations invalidate a pending network result even if its pixels
        // are identical. Notifications only happen when the visible pixels changed.
        var kept=different?bitmap:previous!.Image;
        cache.Memory[key]=new(kept,fingerprint,DateTime.UtcNow,++cache.Revision);
        cache.Failed.Remove(key);
        if(persistent)
        {
            try
            {
                var path=FileFor(key);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                if(!different&&File.Exists(path))File.SetLastWriteTimeUtc(path,DateTime.UtcNow);
                else
                {
                    var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try{using(var file=new FileStream(tmp,FileMode.CreateNew)){var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(kept));encoder.Save(file);}File.Move(tmp,path,true);}
                    finally{if(File.Exists(tmp))File.Delete(tmp);}
                }
            }catch{ /* Keep the decoded image even if the optional disk cache is unavailable. */ }
        }
        if(different)
        {
            cache.Listeners.RemoveAll(x=>!x.TryGetTarget(out _));
            foreach(var weak in cache.Listeners.ToArray())
                if(weak.TryGetTarget(out var listener)&&listener.theme==key.Theme)
                    try{listener.Changed?.Invoke(key.Origin);}catch{ /* One closed window must not prevent other tiles updating. */ }
        }
        return kept;
    }
    public Task<ImageSource?> Fetch(string url,bool refresh=false)
    {
        if(KeyFor(url) is not Key key)return Task.FromResult<ImageSource?>(null);
        var existing=Find(key);
        if(!persistent)return Task.FromResult<ImageSource?>(existing?.Image);
        if(cache.Pending.TryGetValue(key,out var pending))return pending;
        if(!refresh&&existing!=null&&DateTime.UtcNow-existing.Stamp<FreshFor)return Task.FromResult<ImageSource?>(existing.Image);
        if(!refresh&&cache.Failed.TryGetValue(key,out var failed)&&DateTime.UtcNow-failed<RetryAfter)return Task.FromResult<ImageSource?>(existing?.Image);
        var completion=new TaskCompletionSource<ImageSource?>(TaskCreationOptions.RunContinuationsAsynchronously);
        cache.Pending[key]=completion.Task;
        _=FetchCore(key,existing?.Revision,completion);
        return completion.Task;
    }
    async Task FetchCore(Key key,long? expectedRevision,TaskCompletionSource<ImageSource?> completion)
    {
        try
        {
            using var limit=new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var origin=new Uri(key.Origin+"/");
            var candidates=new List<Uri>();
            try
            {
                using var htmlTimeout=CancellationTokenSource.CreateLinkedTokenSource(limit.Token);htmlTimeout.CancelAfter(TimeSpan.FromSeconds(4));
                var document=await Get(origin,origin,key.Theme,true,htmlTimeout.Token);
                // Login redirects can be to a completely different product. Prefer the
                // original site's conventional favicon before unrelated destination art.
                if(document is not null&&document.Value.Final.IdnHost!=origin.IdnHost)candidates.Add(new Uri(origin,"/favicon.ico"));
                if(document is not null&&document.Value.Body.Length>0)
                    candidates.AddRange(SiteIconDiscovery.Candidates(DecodeHtml(document.Value.Body,document.Value.Charset),document.Value.Final,key.Theme=="Dark").Take(4));
                if(document is not null)candidates.Add(new Uri(document.Value.Final.GetLeftPart(UriPartial.Authority)+"/favicon.ico"));
            }catch{ /* The site may block anonymous HTML; still try its own favicon endpoint. */ }
            candidates.Add(new Uri(origin,"/favicon.ico"));
            foreach(var candidate in candidates.Distinct().Take(8))
            {
                if(limit.IsCancellationRequested)break;
                // Never overwrite a new favicon reported from a real page.
                if(Find(key)?.Revision!=expectedRevision)break;
                try
                {
                    using var perImage=CancellationTokenSource.CreateLinkedTokenSource(limit.Token);perImage.CancelAfter(TimeSpan.FromSeconds(2));
                    var result=await Get(origin,candidate,key.Theme,false,perImage.Token);
                    if(result is null)continue;
                    using var stream=new MemoryStream(result.Value.Body,false);
                    var bitmap=Decode(stream,out var fingerprint);
                    if(Find(key)?.Revision==expectedRevision)Save(key,bitmap,fingerprint);
                    return;
                }catch{ /* Try the next valid declared image or /favicon.ico. */ }
            }
            if(Find(key)?.Revision==expectedRevision)cache.Failed[key]=DateTime.UtcNow;
        }
        catch{cache.Failed[key]=DateTime.UtcNow;}
        finally
        {
            // Remove before completion; retries can be coalesced again after a transient error.
            cache.Pending.Remove(key);
            completion.TrySetResult(Find(key)?.Image);
        }
    }
    readonly record struct Download(Uri Final,byte[] Body,string? Charset);
    static async Task<Download?> Get(Uri original,Uri requested,string theme,bool html,CancellationToken token)
    {
        Uri current=requested;
        for(int redirects=0;redirects<=4;redirects++)
        {
            if(!Address.IsWeb(current.AbsoluteUri)||(original.Scheme=="https"&&current.Scheme!="https"))return null;
            bool own=current.GetLeftPart(UriPartial.Authority)==original.GetLeftPart(UriPartial.Authority)
                ||(original.Scheme=="http"&&current.Scheme=="https"&&original.IsDefaultPort&&current.IsDefaultPort&&original.IdnHost==current.IdnHost);
            if(!own&&current.Scheme!="https")return null;
            using var req=new HttpRequestMessage(HttpMethod.Get,current);
            req.Headers.UserAgent.ParseAdd("Ash-Favicon/1.0");
            req.Headers.Accept.ParseAdd(html?"text/html, application/xhtml+xml;q=0.9, */*;q=0.1":"image/png, image/x-icon, image/vnd.microsoft.icon, image/jpeg, image/gif, image/*;q=0.8");
            req.Headers.TryAddWithoutValidation("Sec-CH-Prefers-Color-Scheme",theme.ToLowerInvariant());
            using var response=await (own?direct:publicOnly).SendAsync(req,HttpCompletionOption.ResponseHeadersRead,token);
            if((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                if(response.Headers.Location is not Uri location||!Uri.TryCreate(current,location,out var next)||(current.Scheme=="https"&&next.Scheme!="https"))return null;
                current=next;continue;
            }
            if(!response.IsSuccessStatusCode)return null;
            var max=html?MaxHtmlBytes:MaxIconBytes;
            if(!html&&response.Content.Headers.ContentLength>max)return null;
            using var stream=await response.Content.ReadAsStreamAsync(token);using var data=new MemoryStream();var buffer=new byte[8192];
            while(data.Length<max)
            {
                int amount=await stream.ReadAsync(buffer.AsMemory(0,(int)Math.Min(buffer.Length,max-data.Length)),token);
                if(amount==0)break;data.Write(buffer,0,amount);
            }
            if(!html&&data.Length==max&&await stream.ReadAsync(buffer.AsMemory(0,1),token)>0)return null;
            return new Download(current,data.ToArray(),response.Content.Headers.ContentType?.CharSet);
        }
        return null;
    }
    static string DecodeHtml(byte[] data,string? charset)
    {
        if(!string.IsNullOrWhiteSpace(charset))
            try{return Encoding.GetEncoding(charset.Trim(' ','"', '\'')).GetString(data);}catch{}
        return Encoding.UTF8.GetString(data);
    }
    static async ValueTask<Stream> ConnectPublic(SocketsHttpConnectionContext context,CancellationToken token)
    {
        var addresses=await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host,token);
        foreach(var address in addresses.Where(IsPublic))
        {
            var socket=new Socket(address.AddressFamily,SocketType.Stream,ProtocolType.Tcp){NoDelay=true};
            try{await socket.ConnectAsync(new IPEndPoint(address,context.DnsEndPoint.Port),token);return new NetworkStream(socket,true);}
            catch{socket.Dispose();if(token.IsCancellationRequested)throw;}
        }
        throw new HttpRequestException("Icon host is not reachable at a public address.");
    }
    static bool IsPublic(IPAddress address)
    {
        if(address.IsIPv4MappedToIPv6)address=address.MapToIPv4();
        if(IPAddress.IsLoopback(address))return false;
        byte[] p=address.GetAddressBytes();
        if(p.Length==4)
            return p[0] is >0 and <224 and not 10 and not 127
                &&!(p[0]==169&&p[1]==254)&&!(p[0]==172&&p[1]>=16&&p[1]<=31)
                &&!(p[0]==192&&(p[1]==168||p[1]==0||p[1]==88&&p[2]==99))
                &&!(p[0]==100&&p[1]>=64&&p[1]<=127)
                &&!(p[0]==198&&(p[1] is 18 or 19||p[1]==51&&p[2]==100))
                &&!(p[0]==203&&p[1]==0&&p[2]==113);
        if(p.Length!=16)return false;
        // Require globally routable unicast; omit Teredo, documentation and 6to4 ranges.
        return (p[0]&0xe0)==0x20&&!(p[0]==0x20&&p[1]==0x02)
            &&!(p[0]==0x20&&p[1]==0x01&&(p[2]==0||p[2]==0x0d&&p[3]==0xb8));
    }
}

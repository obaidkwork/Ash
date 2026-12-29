using System.Net;
using System.Text.RegularExpressions;

namespace Ash;

// Only the document head is inspected. No scripts are executed, no cookies/credentials are sent,
// and discovered URLs are subsequently validated by the favicon transport.
public static class SiteIconDiscovery
{
    // 64 source pixels cover even the larger sidebar tiles on a scaled display.
    // Never replace a genuinely different live favicon just to get more pixels.
    public const int SharpPixels=64;
    public const int PinnedSharpPixels=96;
    public static bool NeedsPinnedUpgrade(int width,int height)=>Math.Min(width,height)<PinnedSharpPixels;
    public static int PinnedRasterScore(int size)=>size>=PinnedSharpPixels?
        Math.Abs(size-128):1000+128-size;
    // Raster artwork may always be reduced, but never enlarge a 16px source to
    // fill the 36-DIP bento tile (especially on a 150–200% monitor).
    public static double PinnedDisplaySize(int width,int height,double requested,double scale)
    {
        if(width<=0||height<=0||requested<=0||!double.IsFinite(scale)||scale<=0)return 0;
        return Math.Min(requested,Math.Max(width,height)/scale);
    }
    public static bool PreferPinned(int width,int height,int regularWidth,int regularHeight)=>
        Math.Min(width,height)>Math.Min(regularWidth,regularHeight);
    public static bool SameLandingHost(Uri origin,Uri document)
    {
        static string Host(Uri uri)=>uri.IdnHost.StartsWith("www.",StringComparison.OrdinalIgnoreCase)?uri.IdnHost[4..]:uri.IdnHost;
        return string.Equals(Host(origin),Host(document),StringComparison.OrdinalIgnoreCase);
    }
    public static bool NeedsSharper(int width,int height)=>Math.Min(width,height)<SharpPixels;
    public static bool IsSharper(int width,int height,int oldWidth,int oldHeight)=>
        Math.Min(width,height)>Math.Min(oldWidth,oldHeight)&&Math.Max(width,height)>=Math.Max(oldWidth,oldHeight);
    public static bool SameArtwork(ReadOnlySpan<byte> first,int firstWidth,int firstHeight,ReadOnlySpan<byte> second,int secondWidth,int secondHeight)
    {
        if(firstWidth<1||firstHeight<1||firstWidth>128||firstHeight>128||secondWidth<1||secondHeight<1||secondWidth>128||secondHeight>128
            ||first.Length!=firstWidth*firstHeight*4||second.Length!=secondWidth*secondHeight*4)return false;
        double firstAspect=(double)firstWidth/firstHeight,secondAspect=(double)secondWidth/secondHeight;
        if(Math.Max(firstAspect,secondAspect)/Math.Min(firstAspect,secondAspect)>1.18)return false;
        var a=Signature(first,firstWidth,firstHeight);
        var b=Signature(second,secondWidth,secondHeight);
        // Compare premultiplied color and alpha, normalized by the visible union
        // rather than rewarding large empty transparent regions.
        double distance=0,visible=0;
        for(int i=0;i<a.Length;i+=4)
        {
            visible+=Math.Max(a[i+3],b[i+3])*4;
            for(int c=0;c<4;c++)distance+=Math.Abs(a[i+c]-b[i+c]);
        }
        return visible>0&&distance/visible<=.13;
    }
    static double[] Signature(ReadOnlySpan<byte> image,int width,int height)
    {
        const int cells=8;
        var signature=new double[cells*cells*4];
        for(int y=0;y<cells;y++)for(int x=0;x<cells;x++)
        {
            int left=x*width/cells,top=y*height/cells;
            int right=Math.Max(left+1,(x+1)*width/cells),bottom=Math.Max(top+1,(y+1)*height/cells);
            int i=(y*cells+x)*4;
            double count=(right-left)*(bottom-top);
            for(int py=top;py<bottom;py++)for(int px=left;px<right;px++)
            {
                int p=(py*width+px)*4;
                double alpha=image[p+3]/255d;
                for(int c=0;c<3;c++)signature[i+c]+=image[p+c]*alpha/count;
                signature[i+3]+=image[p+3]/count;
            }
        }
        return signature;
    }
    static readonly TimeSpan Timeout=TimeSpan.FromMilliseconds(150);
    static readonly Regex Tags=new(@"<(?<name>base|link)\b(?<attrs>(?:[^>""']|""[^""]*""|'[^']*')*)>",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,Timeout);
    static readonly Regex Attributes=new(@"(?<name>[A-Za-z_:][\w:.-]*)(?:\s*=\s*(?:""(?<quoted>[^""]*)""|'(?<quoted>[^']*)'|(?<unquoted>[^\s>]+)))?",RegexOptions.CultureInvariant,Timeout);
    static readonly Regex Inert=new(@"<!--.*?(?:-->|$)|<(script|style|template)\b[^>]*>.*?(?:</\1\s*>|$)",RegexOptions.IgnoreCase|RegexOptions.Singleline|RegexOptions.CultureInvariant,Timeout);
    static readonly Regex ColorMedia=new(@"prefers-color-scheme\s*:\s*(dark|light)\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,Timeout);
    static readonly Regex Sizes=new(@"(?<width>\d{1,4})[xX](?<height>\d{1,4})",RegexOptions.CultureInvariant,Timeout);
    static Dictionary<string,string> ReadAttributes(string raw)
    {
        var values=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(Match m in Attributes.Matches(raw))
        {
            var value=m.Groups["quoted"].Success?m.Groups["quoted"].Value:m.Groups["unquoted"].Value;
            values.TryAdd(m.Groups["name"].Value,WebUtility.HtmlDecode(value));
        }
        return values;
    }
    static Uri? Resolve(Uri current,string? value)
    {
        if(string.IsNullOrWhiteSpace(value)||value.Length>8192||value.Any(char.IsControl)||!Uri.TryCreate(current,value.Trim(),out var uri)||!Address.IsWeb(uri.AbsoluteUri))return null;
        return new UriBuilder(uri){Fragment=""}.Uri;
    }
    static int MediaRank(string? media,bool dark)
    {
        if(string.IsNullOrWhiteSpace(media)||media.Trim().Equals("all",StringComparison.OrdinalIgnoreCase)||media.Trim().Equals("screen",StringComparison.OrdinalIgnoreCase))return 1;
        var schemes=ColorMedia.Matches(media).Select(m=>m.Groups[1].Value.ToLowerInvariant()).Distinct().ToArray();
        // Other media conditions are not evaluated by this lightweight icon fetcher.
        if(schemes.Length==0||media.TrimStart().StartsWith("not ",StringComparison.OrdinalIgnoreCase))return 0;
        if(schemes.Length>1)return 1;
        return schemes[0]==(dark?"dark":"light")?2:0;
    }
    public static IReadOnlyList<Uri> Candidates(string html,Uri document,bool dark,bool pinned=false)
    {
        if(html.Length>384*1024)html=html[..(384*1024)];
        try
        {
            var headEnd=html.IndexOf("</head",StringComparison.OrdinalIgnoreCase);if(headEnd>=0)html=html[..headEnd];
            else{var body=html.IndexOf("<body",StringComparison.OrdinalIgnoreCase);if(body>=0)html=html[..body];}
            html=Inert.Replace(html,"");
            var tags=Tags.Matches(html);
            var basis=document;
            foreach(Match m in tags)
            {
                if(!m.Groups["name"].Value.Equals("base",StringComparison.OrdinalIgnoreCase))continue;
                var attrs=ReadAttributes(m.Groups["attrs"].Value);
                if(Resolve(document,attrs.GetValueOrDefault("href")) is Uri found){basis=found;break;}
            }
            var choices=new List<(Uri Url,int Media,int Rel,int Size,int Order)>();
            foreach(Match m in tags)
            {
                if(!m.Groups["name"].Value.Equals("link",StringComparison.OrdinalIgnoreCase))continue;
                var attrs=ReadAttributes(m.Groups["attrs"].Value);
                var rel=(attrs.GetValueOrDefault("rel")??"").Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
                int relRank=rel.Contains("icon",StringComparer.OrdinalIgnoreCase)?2:rel.Any(r=>r.Equals("apple-touch-icon",StringComparison.OrdinalIgnoreCase)||r.Equals("apple-touch-icon-precomposed",StringComparison.OrdinalIgnoreCase))?1:0;
                int mediaRank=MediaRank(attrs.GetValueOrDefault("media"),dark);
                if(relRank==0||mediaRank==0||Resolve(basis,attrs.GetValueOrDefault("href")) is not Uri url)continue;
                var type=attrs.GetValueOrDefault("type")??"";
                // WPF decodes ordinary bitmap/ICO images. SVGs are still captured from the
                // actual WebView2 page when visited, avoiding a custom SVG/XML renderer.
                if(type.Contains("svg",StringComparison.OrdinalIgnoreCase)||url.AbsolutePath.EndsWith(".svg",StringComparison.OrdinalIgnoreCase))continue;
                var sizes=Sizes.Matches(attrs.GetValueOrDefault("sizes")??"").Select(m=>Math.Min(int.Parse(m.Groups["width"].Value),int.Parse(m.Groups["height"].Value))).ToArray();
                // Prefer an image close to 64 physical px, but prefer bigger raster art over
                // magnifying a tiny 16px bitmap.
                int score=sizes.Length==0?(pinned?500:64):sizes.Min(size=>pinned?PinnedRasterScore(size):Math.Abs(size-64)+(size<24?96:0));
                choices.Add((url,mediaRank,relRank,score,choices.Count));
            }
            var themed=choices.OrderByDescending(x=>x.Media);
            // Large tiles may use a site's own high-resolution touch icon even
            // when it intentionally has a different background from its tab icon.
            // Ordinary tab icon ranking remains unchanged.
            return (pinned?themed.ThenBy(x=>x.Size).ThenByDescending(x=>x.Rel):
                themed.ThenByDescending(x=>x.Rel).ThenBy(x=>x.Size))
                .ThenByDescending(x=>x.Order).Select(x=>x.Url).Distinct().Take(6).ToArray();
        }
        catch(RegexMatchTimeoutException){return [];}
    }
}

using System.Net;
using System.Text.RegularExpressions;

namespace Ash;

// Only the document head is inspected. No scripts are executed, no cookies/credentials are sent,
// and discovered URLs are subsequently validated by the favicon transport.
public static class SiteIconDiscovery
{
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
    public static IReadOnlyList<Uri> Candidates(string html,Uri document,bool dark)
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
                int score=sizes.Length==0?64:sizes.Min(size=>Math.Abs(size-64)+(size<24?96:0));
                choices.Add((url,mediaRank,relRank,score,choices.Count));
            }
            return choices.OrderByDescending(x=>x.Media).ThenByDescending(x=>x.Rel).ThenBy(x=>x.Size).ThenByDescending(x=>x.Order).Select(x=>x.Url).Distinct().Take(6).ToArray();
        }
        catch(RegexMatchTimeoutException){return [];}
    }
}

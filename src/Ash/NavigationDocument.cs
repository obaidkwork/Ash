namespace Ash;

// The last document that actually completed in a single live WebView. A
// download can abort a provisional navigation without replacing that document.
internal sealed class NavigationDocument
{
    string? url;
    string title="";
    bool https;
    ulong requestId;
    string? requestUrl;
    bool attachment;
    public void Begin(ulong id,string target)
    {
        if(requestId!=id){requestId=id;attachment=false;}
        requestUrl=target;
    }
    public void Download(ulong id,string target)
    {
        if(requestId==id&&Uri.TryCreate(requestUrl,UriKind.Absolute,out var pending)&&Uri.TryCreate(target,UriKind.Absolute,out var actual)
            &&string.Equals(pending.AbsoluteUri,actual.AbsoluteUri,StringComparison.Ordinal))attachment=true;
    }
    public bool IsAttachment(ulong id)=>requestId==id&&attachment;
    public void Commit(string source,string documentTitle,bool secure)
    {
        url=Address.IsWeb(source)?source:null;
        title=documentTitle;https=secure&&url!=null&&source.StartsWith("https://",StringComparison.OrdinalIgnoreCase);
    }
    public void SameDocument(string source,string documentTitle)
    {
        if(url!=null&&Address.IsWeb(source)&&Uri.TryCreate(url,UriKind.Absolute,out var old)&&Uri.TryCreate(source,UriKind.Absolute,out var next)&&old.Scheme==next.Scheme&&old.Authority==next.Authority)
        {url=source;title=documentTitle;}
        else Invalidate();
    }
    public void Invalidate(){url=null;title="";https=false;attachment=false;}
    // Do not restore on network/certificate errors or after new document content
    // (including error-page content) has replaced the committed page.
    public bool TryRetain(string source,bool interrupted,out string documentTitle,out bool secure)
    {
        if(interrupted&&url!=null&&string.Equals(source,url,StringComparison.Ordinal))
        {documentTitle=title;secure=https;return true;}
        documentTitle="";secure=false;return false;
    }
}

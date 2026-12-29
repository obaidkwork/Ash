namespace Ash;

// A shortcut always points to a website, never to a search or an external scheme.
internal static class ShortcutInput
{
    public static string? NormalizeUrl(string input)
    {
        if(input.Any(char.IsControl))return null;
        var value=input.Trim();
        if(value.Length==0)return null;
        if(Address.IsWeb(value))return new Uri(value).AbsoluteUri;
        if(value.Any(char.IsWhiteSpace)||value.Contains("://")||value.Contains('@')||value.StartsWith('/')||value.StartsWith('\\'))return null;
        if(!Address.IsWeb("https://"+value))return null;
        var address=new Uri("https://"+value);
        if(!address.Host.Contains('.')&&!address.Host.Equals("localhost",StringComparison.OrdinalIgnoreCase)
            &&!System.Net.IPAddress.TryParse(address.Host,out _))return null;
        return address.AbsoluteUri;
    }
    public static Shortcut? Create(string name,string address)
    {
        var title=name.Trim();
        if(title.Length==0||title.Any(char.IsControl))return null;
        var url=NormalizeUrl(address);
        return url==null?null:new Shortcut{Title=title,Url=url};
    }
}

namespace Ash;

// Persist independently of workspace metadata; existing session JSON remains compatible.
public sealed class BrowserAppearance
{
    public string Theme {get;set;} = "Dark";
    public string Tint {get;set;} = "#b0a0ff";
    public string Wallpaper {get;set;} = "";
    public void Normalize()
    {
        Theme = Theme is "Light" or "Glass" ? Theme : "Dark";
        Tint = ValidTint(Tint) ? Tint.ToLowerInvariant() : "#b0a0ff";
        Wallpaper = ValidWallpaper(Wallpaper) ? Wallpaper : "";
    }
    public static bool ValidTint(string? s) => s?.Length==7 && s[0]=='#' && s.Skip(1).All(Uri.IsHexDigit);
    // Only a locally imported, generated filename is accepted, never a URL or arbitrary path.
    public static bool ValidWallpaper(string? s) => s!=null && s.Length==36 && s.EndsWith(".png",StringComparison.Ordinal) && Guid.TryParseExact(s[..32],"N",out _);
    public BrowserAppearance Copy()=>new(){Theme=Theme,Tint=Tint,Wallpaper=Wallpaper};
}

public static class BrowserPalette
{
    public static string Mix(string a,string b,double amount)
    {
        int Channel(int i)=>(int)Math.Round(Convert.ToInt32(a.Substring(i,2),16)*(1-amount)+Convert.ToInt32(b.Substring(i,2),16)*amount);
        return $"#{Channel(1):x2}{Channel(3):x2}{Channel(5):x2}";
    }
    public static double Contrast(string a,string b)
    {
        double Lum(string s) {
            double C(int i){double c=Convert.ToInt32(s.Substring(i,2),16)/255d;return c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4);}
            return .2126*C(1)+.7152*C(3)+.0722*C(5);
        }
        double l=Lum(a),r=Lum(b);return (Math.Max(l,r)+.05)/(Math.Min(l,r)+.05);
    }
    static string ReadableTint(string tint,bool light)
    {
        string surface=light?"#e7e8ed":"#27292e", destination=light?"#20222c":"#ffffff";
        for(int i=0;i<=20;i++){var value=Mix(tint,destination,i/20d);if(Contrast(value,surface)>=4.5)return value;}
        return destination;
    }
    public static string Color(string original,BrowserAppearance settings)
    {
        bool light=settings.Theme=="Light", glass=settings.Theme=="Glass";
        string key=original.ToLowerInvariant(), tint=settings.Tint;
        if(!light&&!glass&&tint=="#b0a0ff")return key;
        if(key=="#b0a0ff")return ReadableTint(tint,light);
        if(key is "#393646" or "#494355" or "#555169")return Mix(light?"#e5e7ed":glass?"#252936":key,tint,light?.27:.24);
        if(key=="#7766ed")return Mix(tint,"#212328",.30);
        if(light)return key switch {
            "#212328"=>"#e7e8ed","#232730"=>"#f4f5f8","#27292e"=>"#f9f9fb","#30333a"=>"#e4e6ec","#17191f"=>"#ffffff",
            "#30323a"=>"#eceef3","#2b2d35"=>"#e1e3e9","#3b3e46"=>"#d9dce5","#494b58"=>"#d5d9e3","#373a42"=>"#dee1e8",
            "#383b41" or "#3b3d43" or "#3c3f47" or "#42454e" or "#454852"=>"#cbd0db",
            "#292b31"=>"#fafafd","#292c33"=>"#e9ebf1","#393b43"=>"#d7d9e1","#51545f"=>"#b9c0d0","#24262c"=>"#f5f6fa",
            "#efeff5" or "#eff0f9" or "#dce0e9" or "#e2e5ed" or "#d5d6de" or "#daddf0"=>"#202530",
            "#bbbeca" or "#aeb1c5" or "#b5b8c6" or "#c8cad5" or "#b6b9c7" or "#abb0bf"=>"#535d70",
            "#9396a5" or "#9296a4" or "#a7aab6" or "#9094a0"=>"#626b7c",
            "#80c3a2"=>"#277253","#e7c579"=>"#866216","#d4c7fc"=>"#6756a8","#8cb9ef"=>"#386a9b","#a2d2aa"=>"#477950","#ff7779"=>"#b53d40",
            _=>key};
        if(glass)return key switch {
            "#212328"=>Mix("#252935",tint,.09), "#232730"=>Mix("#202a3c",tint,.15),
            "#27292e"=>"#a9"+Mix("#1b202d",tint,.12)[1..],
            "#30333a"=>"#94"+Mix("#242b3c",tint,.14)[1..],
            "#17191f"=>"#b5131722", "#292b31"=>"#ed"+Mix("#1b202c",tint,.12)[1..],
            "#42454e"=>Mix("#555e75",tint,.18), "#30323a"=>Mix("#2e3446",tint,.14),
            "#292c33"=>Mix("#292e3e",tint,.13), "#2b2d35"=>Mix("#252b39",tint,.12),
            "#3b3e46"=>Mix("#3c4356",tint,.13), "#51545f"=>Mix("#606b87",tint,.10),
            _=>key};
        return key;
    }
}

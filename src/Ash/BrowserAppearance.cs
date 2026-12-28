namespace Ash;

// Theme and material are independent. Older sessions stored Glass as the
// third theme, so migrate them to Dark + Glass without losing their preference.
public sealed class BrowserAppearance
{
    public string Theme {get;set;} = "Dark";
    public bool GlassEnabled {get;set;}
    public string Tint {get;set;} = "#b0a0ff";
    public string Wallpaper {get;set;} = "";
    public void Normalize()
    {
        if(Theme=="Glass"){Theme="Dark";GlassEnabled=true;}
        else Theme=Theme=="Light"?"Light":"Dark";
        Tint = ValidTint(Tint) ? Tint.ToLowerInvariant() : "#b0a0ff";
        Wallpaper = ValidWallpaper(Wallpaper) ? Wallpaper : "";
    }
    public static bool ValidTint(string? s) => s?.Length==7 && s[0]=='#' && s.Skip(1).All(Uri.IsHexDigit);
    // Only a locally imported, generated filename is accepted, never a URL or arbitrary path.
    public static bool ValidWallpaper(string? s) => s!=null && s.Length==36 && s.EndsWith(".png",StringComparison.Ordinal) && Guid.TryParseExact(s[..32],"N",out _);
    public BrowserAppearance Copy()=>new(){Theme=Theme,GlassEnabled=GlassEnabled,Tint=Tint,Wallpaper=Wallpaper};
}

public static class BrowserPalette
{
    public static string Mix(string a,string b,double amount)
    {
        int Channel(int i)=>(int)Math.Round(Convert.ToInt32(a.Substring(i,2),16)*(1-amount)+Convert.ToInt32(b.Substring(i,2),16)*amount);
        return $"#{Channel(1):x2}{Channel(3):x2}{Channel(5):x2}";
    }
    public static (string Start,string Middle,string End) NewTabGradient(BrowserAppearance appearance)
    {
        bool light=appearance.Theme=="Light";
        string basis=light?"#f5f5f5":"#202020";
        string tint=BrowserAppearance.ValidTint(appearance.Tint)?appearance.Tint:"#b0a0ff";
        // Visible, restrained diagonal tint; the base corner preserves the exact theme.
        return (basis,Mix(basis,tint,.065),Mix(basis,tint,light?.13:.18));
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
        string surface=light?"#f5f5f5":"#202020", destination=light?"#202020":"#ffffff";
        for(int i=0;i<=20;i++){var value=Mix(tint,destination,i/20d);if(Contrast(value,surface)>=4.5)return value;}
        return destination;
    }
    public static string Color(string original,BrowserAppearance settings)
    {
        bool light=settings.Theme=="Light",glass=settings.GlassEnabled||settings.Theme=="Glass";
        string key=original.ToLowerInvariant(), tint=BrowserAppearance.ValidTint(settings.Tint)?settings.Tint:"#b0a0ff";
        if(key is "#212328" or "#232730")return light?"#f5f5f5":"#202020"; // Exact, untinted base in either material.
        if(key=="#b0a0ff")return ReadableTint(tint,light);
        if(key is "#393646" or "#494355" or "#555169")return Mix(light?"#ededed":"#292929",tint,light?.24:.18);
        if(key=="#7766ed")return Mix(tint,"#202020",.30);
        if(light)return key switch {
            "#27292e"=>"#ffffff","#30333a"=>"#eeeeee","#17191f"=>glass?"#baffffff":"#ffffff",
            "#30323a"=>"#ebebeb","#2b2d35"=>"#e7e7e7","#3b3e46"=>"#dedede","#494b58"=>"#d4d4d4","#373a42"=>"#dddddd",
            "#383b41" or "#3b3d43" or "#3c3f47" or "#42454e" or "#454852"=>"#d0d0d0",
            "#292b31"=>"#ffffff","#292c33"=>"#eeeeee","#393b43"=>"#dadada","#51545f"=>"#c3c3c3","#24262c"=>"#f5f5f5",
            "#efeff5" or "#eff0f9" or "#dce0e9" or "#e2e5ed" or "#d5d6de" or "#daddf0"=>"#202020",
            "#bbbeca" or "#aeb1c5" or "#b5b8c6" or "#c8cad5" or "#b6b9c7" or "#abb0bf"=>"#535353",
            "#9396a5" or "#9296a4" or "#a7aab6" or "#9094a0"=>"#686868",
            "#80c3a2"=>"#277253","#e7c579"=>"#866216","#d4c7fc"=>"#6756a8","#8cb9ef"=>"#386a9b","#a2d2aa"=>"#477950","#ff7779"=>"#b53d40",
            _=>key};
        return key switch {
            "#27292e"=>"#292929","#30333a"=>"#303030","#17191f"=>glass?"#b5161616":"#161616",
            "#30323a"=>"#303030","#2b2d35"=>"#2b2b2b","#3b3e46"=>"#3b3b3b","#494b58"=>"#494949","#373a42"=>"#373737",
            "#383b41" or "#3b3d43" or "#3c3f47"=>"#3b3b3b","#42454e" or "#454852"=>"#474747",
            "#292b31"=>"#292929","#292c33"=>"#2c2c2c","#393b43"=>"#393939","#51545f"=>"#515151","#24262c"=>"#242424",
            "#efeff5" or "#eff0f9" or "#dce0e9" or "#e2e5ed" or "#d5d6de" or "#daddf0"=>"#efefef",
            "#bbbeca" or "#aeb1c5" or "#b5b8c6" or "#c8cad5" or "#b6b9c7" or "#abb0bf"=>"#bbbbbb",
            "#9396a5" or "#9296a4" or "#a7aab6" or "#9094a0"=>"#a0a0a0",
            _=>key};
    }
}

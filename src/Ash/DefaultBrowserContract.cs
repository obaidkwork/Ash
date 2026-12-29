namespace Ash;

// Only handle links for which Ash already has a safe navigation policy.
// Windows owns the user's default choice; never write UserChoice or scheme defaults.
public static class DefaultBrowserContract
{
    public const string RegisteredName="Ash Browser";
    public const string ClientPath=@"SOFTWARE\Clients\StartMenuInternet\AshBrowser";
    public const string CapabilityPath=ClientPath+@"\Capabilities";
    public const string ProgId="AshBrowser.URL";
    public const string OpenFlag="--open-url";
    public static string SettingsUri=>"ms-settings:defaultapps?registeredAppMachine="+Uri.EscapeDataString(RegisteredName);
    public static string Command(string executable)=>"\""+executable+"\" "+OpenFlag+" \"%1\"";
    public static string? NormalizeUrl(string? value)
    {
        if(value==null||value.Length>8192||value.Any(char.IsControl)||!Uri.TryCreate(value,UriKind.Absolute,out var uri)||
            (uri.Scheme!=Uri.UriSchemeHttp&&uri.Scheme!=Uri.UriSchemeHttps)||string.IsNullOrWhiteSpace(uri.Host)||!string.IsNullOrEmpty(uri.UserInfo))return null;
        return uri.AbsoluteUri.Length<=8192?uri.AbsoluteUri:null;
    }
    public static string? Parse(string[] args)=>args.Length==2&&args[0]==OpenFlag?NormalizeUrl(args[1]):null;
}

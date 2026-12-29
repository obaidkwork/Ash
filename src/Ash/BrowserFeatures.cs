using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace Ash;

public sealed class SpacePin
{
    public string Salt { get; set; } = "";
    public string Hash { get; set; } = "";
    const int Iterations = 250_000;
    public static bool Valid(string? pin) => pin is {Length:4} && pin.All(c=>c is >= '0' and <= '9');
    public static SpacePin Create(string pin)
    {
        if(!Valid(pin)) throw new ArgumentException("Enter exactly four digits.");
        var salt=RandomNumberGenerator.GetBytes(16);
        var digest=Rfc2898DeriveBytes.Pbkdf2(pin,salt,Iterations,HashAlgorithmName.SHA256,32);
        return new(){Salt=Convert.ToBase64String(salt),Hash=Convert.ToBase64String(digest)};
    }
    public bool Verify(string? pin)
    {
        if(!Valid(pin))return false;
        try{
            var salt=Convert.FromBase64String(Salt);var expected=Convert.FromBase64String(Hash);
            if(salt.Length!=16||expected.Length!=32)return false;
            var actual=Rfc2898DeriveBytes.Pbkdf2(pin!,salt,Iterations,HashAlgorithmName.SHA256,32);
            return CryptographicOperations.FixedTimeEquals(expected,actual);
        }catch(FormatException){return false;}catch(ArgumentNullException){return false;}
    }
}

public sealed class PinAttempts
{
    int failures;
    DateTimeOffset until;
    public TimeSpan Remaining(DateTimeOffset now)=>until>now?until-now:TimeSpan.Zero;
    public bool Try(SpacePin pin,string input,DateTimeOffset now)
    {
        if(Remaining(now)>TimeSpan.Zero)return false;
        if(pin.Verify(input)){failures=0;until=default;return true;}
        if(++failures>=3){failures=0;until=now.AddSeconds(30);}
        return false;
    }
}

public sealed class Visit
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid SpaceId {get;set;}
    public string Url {get;set;}="";
    public string Title {get;set;}="";
    public DateTimeOffset Time {get;set;}
}

public static class BrowsingHistory
{
    public const int Limit=2500;
    public static string Title(string? title,string url)=>string.IsNullOrWhiteSpace(title)?url[..Math.Min(400,url.Length)]:title[..Math.Min(400,title.Length)];
    public static void Record(List<Visit> history,Guid space,string url,string? title,DateTimeOffset time,bool isPrivate)
    {
        if(isPrivate||!Address.IsWeb(url)||url.Length>8192)return;
        var last=history.FirstOrDefault();
        if(last!=null&&last.SpaceId==space&&last.Url==url&&Math.Abs((last.Time-time).TotalSeconds)<2)
        {last.Title=Title(title,url);last.Time=time;return;}
        history.Insert(0,new Visit{SpaceId=space,Url=url,Title=Title(title,url),Time=time});
        if(history.Count>Limit)history.RemoveRange(Limit,history.Count-Limit);
    }
    public static void UpdateTitle(List<Visit> history,Guid space,string url,string title)
    {
        var last=history.FirstOrDefault(v=>v.SpaceId==space&&v.Url==url);
        if(last!=null)last.Title=Title(title,url);
    }
    public static IEnumerable<Visit> Visible(BrowserState state,Guid current,bool unlocked)
    {
        var allowed=state.Workspaces.Where(w=>w.Pin==null||w.Id==current&&unlocked).Select(w=>w.Id).ToHashSet();
        return state.History.Where(v=>allowed.Contains(v.SpaceId));
    }
}

public static class SpaceLaunch
{
    // Lock is a visibility/input gate for the current open Space, not a view lifetime
    // boundary. Switching Space or closing the window changes the epoch and destroys views.
    public static bool OwnsLiveView(Workspace space,BrowserTab tab,bool closing)=>!closing&&space.Tabs.Contains(tab);
    public static bool CanStartView(Workspace space,BrowserTab tab,bool closing,bool locked)=>!locked&&OwnsLiveView(space,tab,closing);
    public static bool IsViewVisible(Guid selected,Guid tab,bool locked)=>!locked&&selected==tab;
    public static bool CanInteract(Guid selected,Guid tab,bool locked,bool closing)=>!closing&&IsViewVisible(selected,tab,locked);

    // A Space only holds active WebViews while attached to a window; automatic pins
    // load when that Space is opened (including the selected Space at browser startup).
    public static IEnumerable<BrowserTab> AutoTabs(Workspace space,bool unlocked)
        =>unlocked?space.Tabs.Where(t=>t.Pinned&&t.AutoStart&&Address.IsWeb(t.Url)):Enumerable.Empty<BrowserTab>();
}

using System.IO;
using System.Text.Json;

namespace Ash;

public static class Address
{
    public static bool IsWeb(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var u) &&
        (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp) && !string.IsNullOrWhiteSpace(u.Host) && string.IsNullOrEmpty(u.UserInfo);
    public static string? Interpret(string input)
    {
        var s = input.Trim();
        if (s.Length == 0) return null;
        if (s.Any(char.IsControl)) return null;
        if (IsWeb(s)) return new Uri(s).AbsoluteUri;
        // Refuse explicit non-web schemes, including file:, javascript:, data: and custom protocols.
        var colon = s.IndexOf(':');
        if (colon > 0 && !s.Contains(' ') && !s[..colon].Contains('.') && !s.StartsWith("localhost:", StringComparison.OrdinalIgnoreCase)) return null;
        if (s.Contains("://", StringComparison.Ordinal)) return null;
        if (!s.Any(char.IsWhiteSpace) && (s.Contains('.') || s.StartsWith("localhost", StringComparison.OrdinalIgnoreCase)))
        {
            var url = "https://" + s;
            if (IsWeb(url) && !s.Contains('@')) return new Uri(url).AbsoluteUri;
        }
        return "https://www.google.com/search?q=" + Uri.EscapeDataString(s);
    }
}
public class BrowserState
{
    public List<Workspace> Workspaces { get; set; } = [new() { Name = "Personal" }];
    public Guid ActiveWorkspace { get; set; }
    public bool SidebarOpen { get; set; }
    public List<Shortcut> Shortcuts { get; set; } = [new() { Title="Google", Url="https://www.google.com/" },new(){Title="YouTube",Url="https://www.youtube.com/"},new(){Title="Gmail",Url="https://mail.google.com/"},new(){Title="GitHub",Url="https://github.com/"}];
    public List<Shortcut> Bookmarks { get; set; } = [];
    public void Normalize()
    {
        Workspaces ??= [];
        if (Workspaces.Count == 0) Workspaces.Add(new());
        foreach (var w in Workspaces)
        {
            w.Tabs ??= []; w.Groups ??= [];
            foreach(var t in w.Tabs) { if(!Address.IsWeb(t.Url)) { t.Url=""; t.Title="New tab"; } if(!w.Groups.Any(g=>g.Id==t.GroupId)) t.GroupId=null; }
            if(w.Tabs.Count==0) w.Tabs.Add(new());
            if(!w.Tabs.Any(t=>t.Id==w.ActiveTab)) w.ActiveTab=w.Tabs[0].Id;
        }
        if(!Workspaces.Any(w=>w.Id==ActiveWorkspace)) ActiveWorkspace=Workspaces[0].Id;
        Shortcuts ??= []; Bookmarks ??= [];
        Shortcuts.RemoveAll(s=>s.Children==null && !Address.IsWeb(s.Url));
        foreach(var s in Shortcuts.Where(s=>s.Children!=null)) s.Children!.RemoveAll(c=>!Address.IsWeb(c.Url));
        Bookmarks.RemoveAll(s=>!Address.IsWeb(s.Url));
    }
}
public class Workspace
{
    public Guid Id { get; set; }=Guid.NewGuid(); public string Name { get; set; }="Personal";
    public List<BrowserTab> Tabs {get;set;}=[new()]; public List<TabGroup> Groups {get;set;}=[]; public Guid ActiveTab {get;set;}
}
public class BrowserTab
{
    public Guid Id {get;set;}=Guid.NewGuid(); public string Title {get;set;}="New tab"; public string Url {get;set;}=""; public Guid? GroupId {get;set;}
}
public class TabGroup { public Guid Id {get;set;}=Guid.NewGuid(); public string Name {get;set;}="Group"; public bool Collapsed {get;set;} }
public class Shortcut { public string Title {get;set;}="Site"; public string Url {get;set;}=""; public List<Shortcut>? Children {get;set;} }
public class StateStore(string directory)
{
    public string PathName => Path.Combine(directory,"session.json");
    public bool LoadFailed {get;private set;}
    public BrowserState Load()
    {
        BrowserState state;
        try { state=File.Exists(PathName)?JsonSerializer.Deserialize<BrowserState>(File.ReadAllText(PathName)) ?? new():new(); state.Normalize(); }
        catch { LoadFailed=true; state=new(); state.Normalize(); }
        return state;
    }
    public void Save(BrowserState state)
    {
        Directory.CreateDirectory(directory);
        // No partial session rewrite if the process dies during serialization.
        if(LoadFailed && File.Exists(PathName)) { File.Copy(PathName, PathName+".corrupt-"+Guid.NewGuid().ToString("N")); LoadFailed=false; }
        var temp=PathName+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(temp,PathName,true);
    }
}

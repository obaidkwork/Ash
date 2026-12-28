using System.IO;
using System.Text.Json;

namespace Ash;

public static class Address
{
    public static bool IsWeb(string? value) => value is not null && !value.Any(char.IsControl) && Uri.TryCreate(value, UriKind.Absolute, out var u) &&
        (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp) && !string.IsNullOrWhiteSpace(u.Host) && string.IsNullOrEmpty(u.UserInfo);
    public static string? Interpret(string input)
    {
        if (input.Any(char.IsControl)) return null;
        var s = input.Trim();
        if (s.Length == 0) return null;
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
    public BrowserAppearance Appearance {get;set;} = new();
    public bool PasswordSavingEnabled {get;set;}=true;
    public List<Visit> History {get;set;}=[];
    public List<Shortcut> Shortcuts { get; set; } = [new() { Title="Google", Url="https://www.google.com/" },new(){Title="YouTube",Url="https://www.youtube.com/"},new(){Title="Gmail",Url="https://mail.google.com/"},new(){Title="GitHub",Url="https://github.com/"}];
    public List<Shortcut> Bookmarks { get; set; } = [];
    public void Normalize()
    {
        Appearance ??= new(); Appearance.Normalize();
        Workspaces ??= [];
        Workspaces.RemoveAll(w => w is null);
        if (Workspaces.Count == 0) Workspaces.Add(new());
        var workspaceIds = new HashSet<Guid>();
        var tabIds = new HashSet<Guid>(); // Views are keyed globally, not per workspace.
        foreach (var w in Workspaces)
        {
            w.Id = UniqueId(w.Id, workspaceIds);
            w.Name = ValidTitle(w.Name, "Space");
            w.Color=AppearanceCatalog.NormalizeColor(w.Color,true); w.Icon=AppearanceCatalog.NormalizeIcon(w.Icon,true);
            w.Tabs ??= []; w.Groups ??= [];
            w.Tabs.RemoveAll(t => t is null);
            w.Groups.RemoveAll(g => g is null);
            var groupIds = new HashSet<Guid>();
            foreach (var g in w.Groups)
            {
                g.Id = UniqueId(g.Id, groupIds);
                g.Name = ValidTitle(g.Name, "Group");
                g.Color=AppearanceCatalog.NormalizeColor(g.Color,false); g.Icon=AppearanceCatalog.NormalizeIcon(g.Icon,false);
            }
            foreach (var t in w.Tabs)
            {
                t.Id = UniqueId(t.Id, tabIds);
                if (!Address.IsWeb(t.Url)) { t.Url = ""; t.Title = "New tab"; }
                else t.Title = ValidTitle(t.Title, t.Url);
                if (!t.GroupId.HasValue || !groupIds.Contains(t.GroupId.Value)) t.GroupId = null;
                if(!t.Pinned)t.AutoStart=false;
            }
            if (w.Tabs.Count == 0)
            {
                var tab = new BrowserTab();
                tab.Id = UniqueId(tab.Id, tabIds);
                w.Tabs.Add(tab);
            }
            if (!w.Tabs.Any(t => t.Id == w.ActiveTab)) w.ActiveTab = w.Tabs[0].Id;
        }
        if (!Workspaces.Any(w => w.Id == ActiveWorkspace)) ActiveWorkspace = Workspaces[0].Id;
        History ??= [];History=History.Where(v=>v!=null&&workspaceIds.Contains(v.SpaceId)&&Address.IsWeb(v.Url)&&v.Url.Length<=8192).OrderByDescending(v=>v.Time).Take(BrowsingHistory.Limit).ToList();
        foreach(var v in History){if(v.Id==Guid.Empty)v.Id=Guid.NewGuid();v.Title=BrowsingHistory.Title(v.Title,v.Url);}
        Shortcuts ??= []; Bookmarks ??= [];
        Shortcuts.RemoveAll(s => s is null || (s.Children == null && !Address.IsWeb(s.Url)));
        foreach (var s in Shortcuts)
        {
            s.Title = ValidTitle(s.Title, s.Children == null ? s.Url : "Folder");
            if (s.Children == null) continue;
            s.Url = "";
            s.Children.RemoveAll(c => c is null || c.Children != null || !Address.IsWeb(c.Url));
            foreach (var c in s.Children) c.Title = ValidTitle(c.Title, c.Url);
        }
        Bookmarks.RemoveAll(s => s is null || s.Children != null || !Address.IsWeb(s.Url));
        foreach (var s in Bookmarks) s.Title = ValidTitle(s.Title, s.Url);
    }

    static string ValidTitle(string? value, string fallback)
        => string.IsNullOrWhiteSpace(value) ? fallback : value;

    static Guid UniqueId(Guid id, HashSet<Guid> used)
    {
        if (id != Guid.Empty && used.Add(id)) return id;
        do { id = Guid.NewGuid(); } while (!used.Add(id));
        return id;
    }
}
public class Workspace
{
    public Guid Id { get; set; }=Guid.NewGuid(); public string Name { get; set; }="Personal";
    public string Color {get;set;}="#61538b"; public string Icon {get;set;}="briefcase";
    public SpacePin? Pin {get;set;}
    public List<BrowserTab> Tabs {get;set;}=[new()]; public List<TabGroup> Groups {get;set;}=[]; public Guid ActiveTab {get;set;}
}
public class BrowserTab
{
    public Guid Id {get;set;}=Guid.NewGuid(); public string Title {get;set;}="New tab"; public string Url {get;set;}=""; public Guid? GroupId {get;set;} public bool Pinned {get;set;} public bool AutoStart {get;set;}
}
public class TabGroup { public Guid Id {get;set;}=Guid.NewGuid(); public string Name {get;set;}="Group"; public bool Collapsed {get;set;} public string Color {get;set;}=""; public string Icon {get;set;}="dot"; }
public class Shortcut { public string Title {get;set;}="Site"; public string Url {get;set;}=""; public List<Shortcut>? Children {get;set;} }
public class StateStore(string directory)
{
    public string PathName => Path.Combine(directory, "session.json");
    public string BackupPath => PathName + ".bak";
    public bool LoadFailed { get; private set; }
    public bool RecoveredFromBackup { get; private set; }

    public BrowserState Load()
    {
        LoadFailed = false;
        RecoveredFromBackup = false;
        if (File.Exists(PathName))
        {
            try { return Read(PathName); }
            catch (JsonException) { LoadFailed = true; }
        }
        if (File.Exists(BackupPath))
        {
            try
            {
                var recovered = Read(BackupPath);
                RecoveredFromBackup = true;
                return recovered;
            }
            catch (JsonException) { /* Keep both unreadable inputs until a successful save. */ }
        }
        var fresh = new BrowserState();
        fresh.Normalize();
        return fresh;
    }

    static BrowserState Read(string path)
    {
        var state = JsonSerializer.Deserialize<BrowserState>(File.ReadAllText(path))
            ?? throw new JsonException("Session root is null.");
        state.Normalize();
        return state;
    }

    public void Save(BrowserState state)
    {
        Directory.CreateDirectory(directory);
        var temp = PathName + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            // Write and flush a complete new snapshot before replacing anything.
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, state, new JsonSerializerOptions { WriteIndented = true });
                stream.Flush(flushToDisk: true);
            }
            if (File.Exists(PathName))
            {
                if (LoadFailed)
                {
                    // Archive the damaged primary without overwriting the last good backup.
                    File.Replace(temp, PathName, PathName + ".corrupt-" + Guid.NewGuid().ToString("N"));
                }
                else
                {
                    File.Replace(temp, PathName, BackupPath);
                }
            }
            else File.Move(temp, PathName);
            LoadFailed = false;
            RecoveredFromBackup = false;
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}

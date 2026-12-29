using System.IO;
using System.Text.Json;
using System.Security.Cryptography;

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
    public int? OnboardingVersion { get; set; }
    public BrowserAppearance Appearance {get;set;} = new();
    public bool PasswordSavingEnabled {get;set;}=true;
    public bool SleepInactiveTabs {get;set;}
    public List<Visit> History {get;set;}=[];
    public List<DownloadRecord> DownloadHistory {get;set;}=[];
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
                (t.PinWidth,t.PinHeight)=PinnedTabLayout.Normalize(t.PinWidth,t.PinHeight);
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
        DownloadHistory=Ash.DownloadHistory.Restore(DownloadHistory,workspaceIds);
        Shortcuts ??= []; Bookmarks ??= [];
        ShortcutTree.Normalize(Shortcuts);
        ShortcutTree.Normalize(Bookmarks);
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
    public Guid Id {get;set;}=Guid.NewGuid(); public string Title {get;set;}="New tab"; public string Url {get;set;}=""; public Guid? GroupId {get;set;} public bool Pinned {get;set;} public bool AutoStart {get;set;} public int PinWidth {get;set;}=2; public int PinHeight {get;set;}=2;
}
// Width and height are cells, not device pixels. Each bento sheet is four by four;
// additional sheets preserve access if the pinned set exceeds a single grid.
public static class PinnedTabLayout
{
    public const int Side=4;
    public static (int Width,int Height) Normalize(int width,int height)
        => (width,height) is (1,1) or (2,2) or (1,2) or (2,3) or (2,1) or (3,2) ? (width,height) : (2,2);
    public record Placement(BrowserTab Tab,int Page,int Column,int Row,int Width,int Height);
    public static List<Placement> Pack(IEnumerable<BrowserTab> tabs)
    {
        List<Placement> result=[];
        var pages=new List<bool[,]>();
        foreach(var tab in tabs.Where(t=>t.Pinned))
        {
            var (width,height)=Normalize(tab.PinWidth,tab.PinHeight);
            for(int page=0;;page++)
            {
                if(page==pages.Count)pages.Add(new bool[Side,Side]);
                var grid=pages[page];
                bool placed=false;
                for(int row=0;row<=Side-height&&!placed;row++)
                for(int col=0;col<=Side-width&&!placed;col++)
                {
                    bool free=true;
                    for(int y=row;y<row+height;y++)
                    for(int x=col;x<col+width;x++)free &= !grid[y,x];
                    if(!free)continue;
                    for(int y=row;y<row+height;y++)
                    for(int x=col;x<col+width;x++)grid[y,x]=true;
                    result.Add(new(tab,page,col,row,width,height));placed=true;
                }
                if(placed)break;
            }
        }
        return result;
    }
}
public static class TabOrganization
{
    // A drag moves the existing object: IDs, selection, history and live view stay intact.
    public static bool Move(Workspace space,BrowserTab source,bool pinned,Guid? groupId,BrowserTab? target=null,bool after=false)
    {
        if(!space.Tabs.Contains(source)||ReferenceEquals(source,target))return false;
        if(groupId.HasValue&&!space.Groups.Any(g=>g.Id==groupId))return false;
        if(target!=null&&(!space.Tabs.Contains(target)||target.Pinned!=pinned||(!pinned&&target.GroupId!=groupId)))return false;
        if(pinned){if(!source.Pinned)source.AutoStart=true;source.Pinned=true;source.GroupId=null;}
        else {source.Pinned=false;source.AutoStart=false;source.GroupId=groupId;}
        space.Tabs.Remove(source);
        int index=target!=null?space.Tabs.IndexOf(target)+(after?1:0):space.Tabs.FindLastIndex(t=>t.Pinned==pinned&&(pinned||t.GroupId==groupId))+1;
        if(target==null&&index==0)index=space.Tabs.Count;
        space.Tabs.Insert(index,source);
        if(groupId.HasValue)space.Groups.First(g=>g.Id==groupId).Collapsed=false;
        return true;
    }
}
public class TabGroup { public Guid Id {get;set;}=Guid.NewGuid(); public string Name {get;set;}="Group"; public bool Collapsed {get;set;} public string Color {get;set;}=""; public string Icon {get;set;}="dot"; }
public class Shortcut { public string Title {get;set;}="Site"; public string Url {get;set;}=""; public List<Shortcut>? Children {get;set;} }
public class StateStore(string directory)
{
    public string PathName => Path.Combine(directory, "session.json");
    public string BackupPath => PathName + ".bak";
    public bool LoadFailed { get; private set; }
    public bool RecoveredFromBackup { get; private set; }
    public bool RecoveredFromInterruptedSave { get; private set; }
    string? recoveredTemp;
    static readonly JsonSerializerOptions WriteOptions=new(){WriteIndented=true};
    byte[]? lastDigest;
    long lastLength;
    DateTime lastWriteUtc;

    public BrowserState Load()
    {
        lastDigest=null;
        LoadFailed = false;
        RecoveredFromBackup = false;RecoveredFromInterruptedSave=false;recoveredTemp=null;
        if (File.Exists(PathName))
        {
            try { return Read(PathName); }
            catch (JsonException) { LoadFailed = true; }
        }
        // A crash can occur after a complete snapshot has been flushed but before
        // it is renamed into place. Only consider exact Ash temporary filenames;
        // a valid primary always wins. Do not follow filesystem links.
        if(Directory.Exists(directory))
        {
            var candidates=Directory.EnumerateFiles(directory,"session.json.tmp-*")
                .Where(path=>Guid.TryParseExact(Path.GetFileName(path)["session.json.tmp-".Length..],"N",out _))
                .Select(path=>new FileInfo(path)).Where(file=>!file.Attributes.HasFlag(FileAttributes.ReparsePoint))
                .Where(file=>!File.Exists(BackupPath)||file.LastWriteTimeUtc>=File.GetLastWriteTimeUtc(BackupPath))
                .OrderByDescending(file=>file.LastWriteTimeUtc).Take(8);
            foreach(var candidate in candidates)
            {
                try
                {
                    using var document=JsonDocument.Parse(File.ReadAllText(candidate.FullName));
                    if(document.RootElement.ValueKind!=JsonValueKind.Object||!document.RootElement.TryGetProperty("Workspaces",out var spaces)||spaces.ValueKind!=JsonValueKind.Array||spaces.GetArrayLength()==0)
                        continue;
                    var recovered=document.RootElement.Deserialize<BrowserState>()??throw new JsonException("Session root is null.");
                    recovered.Normalize();
                    RecoveredFromInterruptedSave=true;recoveredTemp=candidate.FullName;
                    return recovered;
                }
                catch(JsonException){ /* Incomplete snapshot: preserve and try older candidates. */ }
                catch(FileNotFoundException){ /* The temp vanished; try another. */ }
            }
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
        var fresh = new BrowserState { OnboardingVersion = !LoadFailed && !File.Exists(PathName) && !File.Exists(BackupPath) ? 0 : null };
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

    // True means a fresh snapshot reached disk. No-op events must not
    // rotate the previous good backup or trigger another synchronous flush.
    public bool Save(BrowserState state)
    {
        Directory.CreateDirectory(directory);
        var payload=JsonSerializer.SerializeToUtf8Bytes(state,WriteOptions);
        var digest=SHA256.HashData(payload);
        var existing=new FileInfo(PathName);
        if(!LoadFailed&&!RecoveredFromBackup&&!RecoveredFromInterruptedSave&&lastDigest!=null&&
            existing.Exists&&existing.Length==lastLength&&existing.LastWriteTimeUtc==lastWriteUtc&&
            digest.AsSpan().SequenceEqual(lastDigest))return false;
        var temp = PathName + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            // Write and flush a complete new snapshot before replacing anything.
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(payload);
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
            RecoveredFromBackup = false;RecoveredFromInterruptedSave=false;
            if(recoveredTemp is string recovered)
            {
                // Only retire the exact recovered snapshot after committing the replacement.
                try{if(File.Exists(recovered)&&!File.GetAttributes(recovered).HasFlag(FileAttributes.ReparsePoint))File.Delete(recovered);}
                catch(IOException){}catch(UnauthorizedAccessException){}
                recoveredTemp=null;
            }
            var saved=new FileInfo(PathName);
            lastDigest=digest;lastLength=saved.Length;lastWriteUtc=saved.LastWriteTimeUtc;
            return true;
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}

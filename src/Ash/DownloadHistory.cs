namespace Ash;

public enum DownloadPhase { Downloading, Completed, Interrupted }

// Metadata only: no source URLs or credentials. Private history lives only in its
// isolated window state; callers must never use the normal session store for it.
public sealed class DownloadRecord
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid SpaceId {get;set;}
    public string FileName {get;set;}="";
    public string FilePath {get;set;}="";
    public DateTimeOffset Started {get;set;}
    public DownloadPhase Phase {get;set;}
}

public static class DownloadHistory
{
    public const int RecentLimit=5;
    public static IEnumerable<DownloadRecord> Visible(BrowserState state,Guid current,bool unlocked)
    {
        var allowed=state.Workspaces.Where(w=>w.Pin==null||w.Id==current&&unlocked).Select(w=>w.Id).ToHashSet();
        return state.DownloadHistory.Where(d=>allowed.Contains(d.SpaceId)).OrderByDescending(d=>d.Started);
    }
    public static IEnumerable<DownloadRecord> Recent(IEnumerable<DownloadRecord> visible)
        =>visible.OrderByDescending(d=>d.Started).Take(RecentLimit);
    public static List<DownloadRecord> Restore(IEnumerable<DownloadRecord>? records,ISet<Guid> validSpaces)
    {
        var ids=new HashSet<Guid>();
        var restored=(records??Enumerable.Empty<DownloadRecord>()).Where(d=>d!=null&&validSpaces.Contains(d.SpaceId)).OrderByDescending(d=>d.Started).ToList();
        foreach(var d in restored)
        {
            while(d.Id==Guid.Empty||!ids.Add(d.Id))d.Id=Guid.NewGuid();
            d.FileName=string.IsNullOrWhiteSpace(d.FileName)?"Download":d.FileName;
            d.FilePath??="";
            // A process restart cannot restore the native download operation handle.
            if(d.Phase!=DownloadPhase.Completed)d.Phase=DownloadPhase.Interrupted;
        }
        return restored;
    }
}

namespace Ash;

/// <summary>Grace period before asking the engine for a lower memory target.
/// The hint must never suspend, discard, or reload a page.</summary>
public sealed class BackgroundMemoryBudget(long graceMilliseconds=BackgroundMemoryBudget.GraceMilliseconds)
{
    public const long GraceMilliseconds=10_000;
    public const long SleepGraceMilliseconds=300_000;
    readonly Dictionary<Guid,long> eligibleSince=new();

    public static bool CanTrim(bool selected,bool navigating,bool playingAudio,bool downloading)
        =>!selected&&!navigating&&!playingAudio&&!downloading;
    public static bool CanSleep(bool enabled,bool selected,bool pinned,bool navigating,bool playingAudio,bool downloading,bool locked,bool privateMode)
        =>enabled&&!pinned&&!locked&&!privateMode&&CanTrim(selected,navigating,playingAudio,downloading);

    /// <summary>Returns a target and, if needed, the time until it is safe to lower it.
    /// Pass a monotonic timestamp (Environment.TickCount64); normal is immediate.</summary>
    public (bool Low,long? RecheckInMilliseconds) Evaluate(Guid tab,bool eligible,long now)
    {
        if(!eligible)
        {
            eligibleSince.Remove(tab);
            return (false,null);
        }
        if(!eligibleSince.TryGetValue(tab,out var since))eligibleSince[tab]=since=now;
        var elapsed=now>=since?now-since:0;
        if(elapsed>=graceMilliseconds)return (true,null);
        return (false,graceMilliseconds-elapsed);
    }
    public void Forget(Guid tab)=>eligibleSince.Remove(tab);
    public void Clear()=>eligibleSince.Clear();
}

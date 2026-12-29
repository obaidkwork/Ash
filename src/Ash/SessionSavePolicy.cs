namespace Ash;

/// <summary>Coalesce bursty browser events without indefinitely postponing
/// durable session snapshots while a page's title or address keeps changing.</summary>
public sealed class SessionSavePolicy
{
    public const long QuietMilliseconds=350;
    public const long MaximumMilliseconds=2000;
    long? first;
    public bool Pending=>first.HasValue;

    public long Request(long now)
    {
        first??=now;
        long elapsed=now>=first.Value?now-first.Value:0;
        return Math.Max(0,Math.Min(QuietMilliseconds,MaximumMilliseconds-elapsed));
    }

    public void Complete()=>first=null;
}

namespace Ash;

// A tab can begin a second navigation before the completion of the first arrives.
// Redirects reuse the ID; only the matching completion clears the visible load state.
public sealed class NavigationActivity
{
    readonly Dictionary<Guid,ulong> active=new();
    public void Start(Guid tab,ulong id)=>active[tab]=id;
    public bool Complete(Guid tab,ulong id)
    {
        if(!active.TryGetValue(tab,out var current)||current!=id)return false;
        active.Remove(tab);return true;
    }
    public bool IsLoading(Guid selected,bool locked)=>!locked&&active.ContainsKey(selected);
    public void Forget(Guid tab)=>active.Remove(tab);
    public void Clear()=>active.Clear();
}
public static class ToolbarTraceGeometry
{
    // Length of the rounded rectangle's stroke centerline, including four quarter arcs.
    public static double Perimeter(double width,double height,double radius)
    {
        if(!double.IsFinite(width)||!double.IsFinite(height)||!double.IsFinite(radius)||width<=0||height<=0)return 0;
        radius=Math.Clamp(radius,0,Math.Min(width,height)/2);
        return 2*(width+height-4*radius)+2*Math.PI*radius;
    }
}

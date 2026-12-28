namespace Ash;

// WebView2 exposes navigation milestones, not a total byte count. Estimate
// visual progress using the current main-frame milestone and reserve 100%
// exclusively for successful NavigationCompleted.
public enum NavigationMilestone { Starting, Content, Document }
public readonly record struct NavigationProgress(Guid Tab,ulong Id,NavigationMilestone Milestone)
{
    public double Target=>Milestone switch {NavigationMilestone.Starting=>.28,NavigationMilestone.Content=>.68,_=>.94};
    public int DurationMilliseconds=>Milestone switch {NavigationMilestone.Starting=>1250,NavigationMilestone.Content=>850,_=>1800};
}

// Redirects reuse a navigation ID. Ignore stale or out-of-order milestones.
public sealed class NavigationActivity
{
    readonly Dictionary<Guid,NavigationProgress> active=new();
    public bool Start(Guid tab,ulong id,bool redirect=false)
    {
        if(active.TryGetValue(tab,out var current)&&current.Id==id)return true;
        // A redirect from a superseded request must not replace the new request.
        if(redirect)return false;
        active[tab]=new(tab,id,NavigationMilestone.Starting);
        return true;
    }
    public bool Advance(Guid tab,ulong id,NavigationMilestone milestone)
    {
        if(!active.TryGetValue(tab,out var current)||current.Id!=id||milestone<=current.Milestone)return false;
        active[tab]=current with {Milestone=milestone};return true;
    }
    public bool Complete(Guid tab,ulong id)
    {
        if(!active.TryGetValue(tab,out var current)||current.Id!=id)return false;
        active.Remove(tab);return true;
    }
    public NavigationProgress? Progress(Guid selected,bool locked)=>!locked&&active.TryGetValue(selected,out var current)?current:null;
    public bool IsLoading(Guid selected,bool locked)=>Progress(selected,locked)!=null;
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
    public static double FilledLength(double width,double height,double radius,double fraction)=>
        double.IsFinite(fraction)?Perimeter(width,height,radius)*Math.Clamp(fraction,0,1):0;
}

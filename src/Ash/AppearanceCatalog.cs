namespace Ash;

// Stored values are constrained to the built-in palette and icon set. Legacy sessions keep V9 defaults.
public static class AppearanceCatalog
{
    public static readonly (string Label,string Color)[] Colors=[
        ("Lavender","#b0a0ff"),("Violet","#61538b"),("Mint","#6ab8a3"),("Amber","#d7ac6b"),
        ("Blue","#8eafd2"),("Rose","#d495a0"),("Slate","#9098af"),("Graphite","#565965")];
    public static readonly (string Label,string Key)[] Icons=[
        ("Color mark","dot"),("Work","briefcase"),("Favorites","star"),("Folder","folder"),
        ("Web","globe"),("Calendar","calendar"),("Mail","mail"),("Media","play"),
        ("Design","palette"),("Code","code"),("Home","home"),("Research","search")];
    static readonly string[] V9GroupColors=["#b0a0ff","#6ab8a3","#a77942","#8eafd2"];
    public static string NormalizeColor(string? value,bool workspace)
        => Colors.FirstOrDefault(c=>string.Equals(c.Color,value,StringComparison.OrdinalIgnoreCase)).Color??(workspace?"#61538b":"");
    public static string NormalizeIcon(string? value,bool workspace)
        => Icons.Any(i=>i.Key==value)?value!:(workspace?"briefcase":"dot");
    public static string GroupColor(string? value,int index)
    {
        var color=NormalizeColor(value,false);
        return color.Length>0?color:V9GroupColors[Math.Max(0,index)%V9GroupColors.Length];
    }
    public static string WorkspaceColor(string? value)=>NormalizeColor(value,true);
}

public static class MenuPointerGeometry
{
    public static double TipX(double anchorX,double width)
      => width<=36?Math.Max(0,width/2):Math.Clamp(anchorX,18,width-18);
    // No fixed 440 DIP cap: fit the actual menu until available responsive space
    // runs out, then let the ScrollViewer expose its thumb.
    public static double FitHeight(double available,double gap)
        => Math.Max(1,Math.Floor(Math.Max(0,available)-Math.Max(0,gap)-6));
    public static bool PreferAbove(bool above,double availableAbove,double availableBelow,double gap)
        => above ? FitHeight(availableAbove,gap)>=72||availableAbove>=availableBelow
                 : FitHeight(availableBelow,gap)<72&&availableAbove>availableBelow;
    public static bool IsAbove(double anchorY,double menuHeight)=>anchorY>=menuHeight/2;

    // Coordinates are device-independent and relative to the anchor's left edge.
    // Intersect the owning window with the monitor work area; a popup should not
    // leak into the desktop even when its host is much narrower than the monitor.
    public static (double Left,double Right) HorizontalBounds(double ownerWidth,double anchorLeft,
        double monitorLeft=double.NegativeInfinity,double monitorRight=double.PositiveInfinity,double margin=8)
    {
        var left=Math.Max(margin-anchorLeft,monitorLeft+margin);
        var right=Math.Min(ownerWidth-anchorLeft-margin,monitorRight-margin);
        return (left,Math.Max(left+1,right));
    }
    public static double FitX(double popupWidth,double targetWidth,double left,double right,double offset=0)
    {
        var center=(targetWidth-popupWidth)/2+offset;
        return Math.Clamp(center,left,Math.Max(left,right-popupWidth));
    }
}

// Tab preview geometry is expressed entirely in device-independent window
// coordinates, so no placement decision depends on a monitor edge or DPI.
public readonly record struct PreviewRect(double X,double Y,double Width,double Height)
{
    public double Right=>X+Width;
    public double Bottom=>Y+Height;
    public double CenterX=>X+Width/2;
    public double CenterY=>Y+Height/2;
}
public enum PreviewNotchEdge { Left,Right,Top,Bottom }
public readonly record struct TabPreviewPosition(PreviewRect Panel,PreviewNotchEdge Notch,double TipAlong,double BaseAlong)
{
    public const double NotchLength=8,NotchHalfWidth=8;
}
public static class TabPreviewPlacement
{
    const double Margin=8,Gap=10,PanelWidth=284,PanelHeight=210,MinimumWidth=160,MinimumHeight=112,CornerClearance=20;

    public static TabPreviewPosition? Fit(double windowWidth,double windowHeight,PreviewRect anchor)
    {
        if(new[]{windowWidth,windowHeight,anchor.X,anchor.Y,anchor.Width,anchor.Height}.Any(n=>!double.IsFinite(n))
            ||windowWidth<MinimumWidth+2*Margin||windowHeight<MinimumHeight+2*Margin||anchor.Width<=0||anchor.Height<=0)return null;
        double ax=Math.Max(0,anchor.X),ay=Math.Max(0,anchor.Y),ar=Math.Min(windowWidth,anchor.Right),ab=Math.Min(windowHeight,anchor.Bottom);
        if(ar<=ax||ab<=ay)return null;
        anchor=new(ax,ay,ar-ax,ab-ay);
        double w=Math.Min(PanelWidth,windowWidth-2*Margin),h=Math.Min(PanelHeight,windowHeight-2*Margin);
        double rightStart=anchor.Right+Gap,leftEnd=anchor.X-Gap;
        double rightRoom=windowWidth-Margin-rightStart,leftRoom=leftEnd-Margin;
        double bottomStart=anchor.Bottom+Gap,topEnd=anchor.Y-Gap;
        double bottomRoom=windowHeight-Margin-bottomStart,topRoom=topEnd-Margin;
        bool right=rightRoom>=w;
        bool left=!right&&leftRoom>=w;

        // Prefer the full-size card beside the exact tab; on a narrow
        // window shrink it to the available side before using vertical space.
        if(!right&&!left&&Math.Max(rightRoom,leftRoom)>=MinimumWidth)
        {
            right=rightRoom>=leftRoom;left=!right;
            w=Math.Min(w,right?rightRoom:leftRoom);
        }
        if(right||left)
        {
            double x=right?rightStart:leftEnd-w;
            double y=Math.Clamp(anchor.CenterY-h/2,Margin,windowHeight-Margin-h);
            double tip=anchor.CenterY;
            double basis=Math.Clamp(tip,y+CornerClearance,y+h-CornerClearance);
            return new(new(x,y,w,h),right?PreviewNotchEdge.Left:PreviewNotchEdge.Right,tip,basis);
        }

        if(Math.Max(bottomRoom,topRoom)<MinimumHeight)return null;
        bool below=bottomRoom>=h||topRoom<h&&bottomRoom>=topRoom;
        h=Math.Min(h,below?bottomRoom:topRoom);
        double px=Math.Clamp(anchor.CenterX-w/2,Margin,windowWidth-Margin-w);
        double py=below?bottomStart:topEnd-h;
        double center=anchor.CenterX;
        return new(new(px,py,w,h),below?PreviewNotchEdge.Top:PreviewNotchEdge.Bottom,center,
            Math.Clamp(center,px+CornerClearance,px+w-CornerClearance));
    }
}

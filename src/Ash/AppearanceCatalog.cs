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
}

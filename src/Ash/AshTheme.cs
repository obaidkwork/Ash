using System.Windows;
using System.Windows.Media;

namespace Ash;

internal static class AshTheme
{
    static BrowserAppearance settings=new();
    public static bool IsLight=>settings.Theme=="Light";
    static readonly Dictionary<string,SolidColorBrush> brushes=new(StringComparer.OrdinalIgnoreCase);
    public static SolidColorBrush Paint(string hex)
    {
        if(!brushes.TryGetValue(hex,out var brush))
        {
            brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(BrowserPalette.Color(hex,settings)));
            brushes[hex]=brush;
        }
        return brush;
    }
    // Resource-backed templates are sealed by WPF; give them dynamic rather than frozen shared brushes.
    public static string Resource(string hex)
    {
        string key="Ash.Theme."+hex;
        var app=Application.Current;
        if(app!=null&&!app.Resources.Contains(key))app.Resources[key]=new SolidColorBrush(Paint(hex).Color);
        return key;
    }
    public static void Apply(BrowserAppearance next)
    {
        next.Normalize();settings=next.Copy();
        foreach(var (hex,brush) in brushes.ToArray())
        {
            var color=(Color)ColorConverter.ConvertFromString(BrowserPalette.Color(hex,settings));
            if(!brush.IsFrozen)brush.Color=color;
            else brushes[hex]=new SolidColorBrush(color);
            if(Application.Current?.Resources.Contains("Ash.Theme."+hex)==true)Application.Current.Resources["Ash.Theme."+hex]=new SolidColorBrush(color);
        }
    }
}

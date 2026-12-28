using System.IO;
using System.Threading;
using System.Windows;

namespace Ash;
public static class App
{
    [STAThread] public static void Main()
    {
        using var mutex = new Mutex(true, "Local\\Ash.Browser.Profile", out bool first);
        if (!first) { MessageBox.Show("Ash is already open.", "Ash"); return; }
        var app = new Application { ShutdownMode = ShutdownMode.OnLastWindowClose };
        try {
        app.Resources[typeof(System.Windows.Controls.Button)]=AshVisuals.ButtonStyle();
        app.Resources[typeof(System.Windows.Controls.TextBox)]=AshVisuals.TextFieldStyle();
        app.Resources[typeof(System.Windows.Controls.ToolTip)]=AshVisuals.TooltipStyle();
        app.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=AshVisuals.ThinScrollbars();
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AshBrowser");
        Directory.CreateDirectory(directory); Directory.SetCurrentDirectory(directory); var session=new BrowserSession(directory);session.Start();app.Run(); }
        catch (Exception ex) { MessageBox.Show("Ash could not start.\n"+ex.Message,"Ash",MessageBoxButton.OK,MessageBoxImage.Error); }
    }
}

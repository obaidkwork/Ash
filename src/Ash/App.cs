using System.IO;
using System.Threading;
using System.Windows;

namespace Ash;
public static class App
{
    [STAThread] public static void Main(string[] args)
    {
        var url=DefaultBrowserContract.Parse(args);
        if(args.Length!=0&&url==null){MessageBox.Show("Ash can open only HTTP and HTTPS links.","Ash");return;}
        using var mutex = new Mutex(true, "Local\\Ash.Browser.Profile", out bool first);
        if(!first)
        {
            if(url!=null)
            {
                if(!ExternalUrlPipe.Send(url).GetAwaiter().GetResult())MessageBox.Show("Ash could not forward the link to its open window. Try again.","Ash");
            }
            else MessageBox.Show("Ash is already open.","Ash");
            return;
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        try {
        app.Resources[typeof(System.Windows.Controls.Button)]=AshVisuals.ButtonStyle();
        app.Resources[typeof(System.Windows.Controls.TextBox)]=AshVisuals.TextFieldStyle();
        app.Resources[typeof(System.Windows.Controls.ToolTip)]=AshVisuals.TooltipStyle();
        app.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=AshVisuals.ThinScrollbars();
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AshBrowser");
        Directory.CreateDirectory(directory); Directory.SetCurrentDirectory(directory); var session=new BrowserSession(directory);using var links=new ExternalUrlPipe(link=>app.Dispatcher.InvokeAsync(()=>session.OpenExternalUrl(link)).Task);session.StartWithOnboarding(url);if(app.Windows.Count==0){app.Shutdown();return;}app.MainWindow=app.Windows.OfType<MainWindow>().First();app.ShutdownMode=ShutdownMode.OnLastWindowClose;app.Run(); }
        catch (Exception ex) { MessageBox.Show("Ash could not start.\n"+ex.Message,"Ash",MessageBoxButton.OK,MessageBoxImage.Error); }
    }
}

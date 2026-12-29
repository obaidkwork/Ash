using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using Microsoft.Win32;

namespace Ash.Setup;

public static class SetupApp
{
#if ASH_UNINSTALL
    static readonly bool Removing=true;
#else
    static readonly bool Removing=false;
#endif
    const string RegistryPath=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AshBrowser";
    static string ProgramFiles => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
    static string InstallDir => Path.Combine(ProgramFiles,"Ash");
    static string Shortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),"Ash Browser.lnk");
    static string Version => typeof(SetupApp).Assembly.GetName().Version!.ToString(3);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool MoveFileEx(string existing,string? destination,int flags);
    [STAThread] public static void Main(string[] args)
    {
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        string? workerToRemove=null;
        try
        {
            // A ShellExecute update launched by an older Ash may inherit the installed
            // directory as its working directory. Windows then locks the very directory
            // setup needs to rename, even after the browser process exits.
            if(string.IsNullOrWhiteSpace(ProgramFiles))throw new IOException("Could not locate Program Files.");
            if((File.GetAttributes(ProgramFiles)&FileAttributes.ReparsePoint)!=0)throw new IOException("Program Files is not a normal directory.");
            Directory.SetCurrentDirectory(ProgramFiles);
            if(Removing&&!string.Equals(Path.GetDirectoryName(Environment.ProcessPath),InstallDir,StringComparison.OrdinalIgnoreCase))
            {
                var dir=Path.GetDirectoryName(Environment.ProcessPath)!;
                if(args.Length!=2||args[0]!="--worker"||!int.TryParse(args[1],out var parent)||parent<=0
                    ||!UninstallWorkerFiles.OwnsWorker(dir,ProgramFiles)
                    ||!string.Equals(Path.GetFileName(Environment.ProcessPath),"Ash-Uninstall.exe",StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Run the uninstaller from Windows Installed apps or the Ash installation folder.");
                InstallerFiles.RejectReparseTree(dir);
                workerToRemove=dir;
            }
            int? updaterPid=null;
            if(!Removing&&args.Length==2&&args[0]=="--wait-for-ash"&&int.TryParse(args[1],out var pid)&&pid>0)updaterPid=pid;
            using var mutex=new System.Threading.Mutex(false,@"Global\Ash.Browser.Setup");
            bool locked=false;
            try{locked=mutex.WaitOne(0);}catch(AbandonedMutexException){locked=true;}
            if(!locked){MessageBox.Show("Another Ash setup is already running.","Ash");return;}
            TryCleanupOldWorkers(workerToRemove);
            // The uninstaller now shares Ash's installed self-contained runtime.
            // Stage only its verified, enumerated runtime and uninstall files in
            // an administrator-owned sibling before freeing the install directory.
            if(Removing&&workerToRemove==null)
            {
                var temp=Path.Combine(ProgramFiles,UninstallWorkerFiles.Prefix+Guid.NewGuid().ToString("N"));
                UninstallWorkerFiles.Stage(InstallDir,temp,ProgramFiles);
                var copy=Path.Combine(temp,"Ash-Uninstall.exe");
                var psi=new ProcessStartInfo(copy){UseShellExecute=true,WorkingDirectory=ProgramFiles};psi.ArgumentList.Add("--worker");psi.ArgumentList.Add(Environment.ProcessId.ToString());
                mutex.ReleaseMutex();locked=false;
                try{Process.Start(psi);return;}
                catch{TryCleanupWorker(temp);throw;}
            }
            if(Removing)
            {
                // Wait for the original uninstaller process to release its apphost
                // and shared runtime DLLs before moving/deleting the installation.
                int parent=int.Parse(args[1]);
                try{using var p=Process.GetProcessById(parent);if(p.ProcessName=="Ash-Uninstall"&&!p.WaitForExit(60000))throw new IOException("The previous uninstaller is still closing. Please retry.");}catch(ArgumentException){}
            }
            bool applicationRemoved=false;
            var win=new SetupWindow(Removing,InstallDir,(p,removeData)=>Run(p,updaterPid,removeData,ref applicationRemoved),
                hwnd=>InstalledBrowserLaunch.OpenAsync(InstallDir,ProgramFiles,hwnd));app.Run(win);
            if(locked)mutex.ReleaseMutex();
        }
        catch(Exception ex){MessageBox.Show(ex.Message,"Ash setup",MessageBoxButton.OK,MessageBoxImage.Error);}
        finally{if(workerToRemove!=null)TryCleanupWorker(workerToRemove);}
    }
    static void TryCleanupOldWorkers(string? current)
    {
        try
        {
            // A power loss or failed reboot deletion must not strand a large
            // worker forever. Skip the current child and recently staged siblings.
            foreach(var path in Directory.GetDirectories(ProgramFiles,UninstallWorkerFiles.Prefix+"*"))
                if(!string.Equals(path,current,StringComparison.OrdinalIgnoreCase)
                    && Directory.GetCreationTimeUtc(path)<DateTime.UtcNow.AddHours(-24)
                    && UninstallWorkerFiles.OwnsWorker(path,ProgramFiles))
                {
                    try{UninstallWorkerFiles.Cleanup(path,ProgramFiles,p=>MoveFileEx(p,null,4));}
                    catch(IOException){}catch(UnauthorizedAccessException){}
                }
        }
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static void TryCleanupWorker(string dir)
    {
        try
        {
            // Remove unlocked files now; mapped files are removed at next reboot
            // before their directories. Never queue deletions outside a recognized worker.
            if(!UninstallWorkerFiles.Cleanup(dir,ProgramFiles,path=>MoveFileEx(path,null,4)))
                MessageBox.Show("Windows could not fully clean the temporary Ash uninstaller. You can restart and retry cleanup by running Ash setup.","Ash setup");
        }
        catch(IOException){}
        catch(UnauthorizedAccessException){}
    }
    static void WaitForBrowser(IProgress<(double Value,string Text)> progress,int? updaterPid)
    {
        progress.Report((3,"Waiting for Ash to close…"));
        if(updaterPid is int id)
        {
            try
            {
                using var parent=Process.GetProcessById(id);
                if(parent.ProcessName.Equals("Ash",StringComparison.OrdinalIgnoreCase)&&!parent.WaitForExit(60000))
                    throw new IOException("Ash has not finished closing. Close it and retry setup.");
            }
            catch(ArgumentException){} // The browser already exited.
        }
        var until=DateTime.UtcNow.AddSeconds(60);
        while(true)
        {
            var running=false;
            foreach(var p in Process.GetProcessesByName("Ash"))
            {
                using(p)
                {
                    try{if(string.Equals(p.MainModule?.FileName,Path.Combine(InstallDir,"Ash.exe"),StringComparison.OrdinalIgnoreCase))running=true;}
                    catch(System.ComponentModel.Win32Exception){if(!p.HasExited)running=true;}
                    catch(InvalidOperationException){}
                }
            }
            if(!running)return;
            if(DateTime.UtcNow>until)throw new IOException("Close Ash in all Windows sessions, then retry setup.");
            Thread.Sleep(350);
        }
    }
    static void Run(IProgress<(double Value,string Text)> progress,int? updaterPid,bool removeData,ref bool applicationRemoved)
    {
        if(string.IsNullOrWhiteSpace(ProgramFiles))throw new IOException("Could not locate the Windows Program Files folder.");
        if((File.GetAttributes(ProgramFiles)&FileAttributes.ReparsePoint)!=0)throw new IOException("Program Files is not a normal directory.");
        progress.Report((3,"Checking installation…"));WaitForBrowser(progress,updaterPid);
        if(Removing)
        {
            if(!applicationRemoved)
            {
                Uninstall(progress);applicationRemoved=true;
            }
            if(removeData)
            {
                progress.Report((90,"Removing your local Ash data…"));
                try{InteractiveUserProfile.Remove();}
                catch(Exception ex){throw new IOException("Ash is uninstalled, but your local data could not completely be removed. "+ex.Message+" Close Ash and retry cleanup, or remove the AshBrowser folder in your Windows local application data manually.",ex);}
            }
            progress.Report((100,"Ash has been uninstalled."));
            return;
        }
        Install(progress);
    }
    static void Install(IProgress<(double Value,string Text)> progress)
    {
        BrowserRegistration.EnsureNoConflict();
        bool hadExisting=Directory.Exists(InstallDir);
        string? previousVersion;
        using(var existingRegistration=Registry.LocalMachine.OpenSubKey(RegistryPath))
            previousVersion=existingRegistration?.GetValue("DisplayVersion") as string;
        if(hadExisting)
        {
            if(!InstallerFiles.OwnsDirectory(InstallDir))throw new IOException("Program Files\\Ash already exists but is not owned by Ash setup. Nothing was changed.");
            InstallerFiles.RejectReparseTree(InstallDir);
        }
        if(!Directory.Exists(InstallDir)&&File.Exists(Shortcut))throw new IOException("An Ash Browser Start menu shortcut already exists. Setup will not overwrite an unrecognized shortcut.");
        var stage=Path.Combine(ProgramFiles,"Ash.Stage-"+Guid.NewGuid().ToString("N"));
        var backup=Path.Combine(ProgramFiles,"Ash.Backup-"+Guid.NewGuid().ToString("N"));
        bool oldMoved=false,newMoved=false,committed=false,registrationStarted=false;
        bool hadBrowserRegistration=BrowserRegistration.IsOwned();
        try
        {
            Directory.CreateDirectory(stage);
            using var payload=typeof(SetupApp).Assembly.GetManifestResourceStream("Ash.InstallPayload.zip")??throw new IOException("The install package is missing.");
            InstallerFiles.Extract(payload,stage,p=>progress.Report((5+p*71,"Installing Ash…")));
            progress.Report((77,"Verifying the shared runtime…"));UninstallWorkerFiles.ValidateInstall(stage);
            progress.Report((83,"Finalizing installation…"));
            if(hadExisting)
            {
                InstallMoveRetry.DirectoryMove(InstallDir,backup,attempt=>{
                    if(attempt==1||attempt%10==0)progress.Report((83,"Waiting for Ash files to be released…"));
                });
                oldMoved=true;
            }
            InstallMoveRetry.DirectoryMove(stage,InstallDir);newMoved=true;
            registrationStarted=true;Register();
            BrowserRegistration.Register(Path.Combine(InstallDir,"Ash.exe"));
            committed=true;
            if(oldMoved)try{Directory.Delete(backup,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            progress.Report((100,"Ash is installed."));
        }
        catch
        {
            if(!committed)
            {
                if(newMoved&&InstallerFiles.OwnsDirectory(InstallDir))Directory.Delete(InstallDir,true);
                if(oldMoved&&Directory.Exists(backup)&&!Directory.Exists(InstallDir))InstallMoveRetry.DirectoryMove(backup,InstallDir);
                if(!hadBrowserRegistration&&registrationStarted)try{BrowserRegistration.Remove();}catch{}
                if(hadExisting&&registrationStarted&&previousVersion!=null)
                    try{using var restored=Registry.LocalMachine.OpenSubKey(RegistryPath,true);restored?.SetValue("DisplayVersion",previousVersion);}catch{}
                if(!hadExisting&&registrationStarted){try{Registry.LocalMachine.DeleteSubKeyTree(RegistryPath,false);}catch{}try{if(File.Exists(Shortcut))File.Delete(Shortcut);}catch{}}
            }
            throw;
        }
        finally{if(Directory.Exists(stage))try{Directory.Delete(stage,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
    static void Register()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Shortcut)!);
        var type=Type.GetTypeFromProgID("WScript.Shell")??throw new IOException("Windows shortcut service unavailable.");
        dynamic shell=Activator.CreateInstance(type)!;dynamic link=shell.CreateShortcut(Shortcut);
        link.TargetPath=Path.Combine(InstallDir,"Ash.exe");link.WorkingDirectory=ProgramFiles;link.IconLocation=Path.Combine(InstallDir,"Ash.exe")+",0";link.Description="Ash Browser";link.Save();
        using var key=Registry.LocalMachine.CreateSubKey(RegistryPath,true);
        key.SetValue("DisplayName","Ash Browser");key.SetValue("DisplayVersion",Version);key.SetValue("Publisher","Obaid K.");key.SetValue("DisplayIcon",Path.Combine(InstallDir,"Ash.exe"));key.SetValue("InstallLocation",InstallDir);key.SetValue("UninstallString","\""+Path.Combine(InstallDir,"Ash-Uninstall.exe")+"\"");key.SetValue("NoModify",1,RegistryValueKind.DWord);key.SetValue("NoRepair",1,RegistryValueKind.DWord);
    }
    static void Uninstall(IProgress<(double Value,string Text)> progress)
    {
        if(!InstallerFiles.OwnsDirectory(InstallDir))throw new IOException("No recognized Ash installation was found. Nothing was removed.");
        InstallerFiles.RejectReparseTree(InstallDir);
        var removed=Path.Combine(ProgramFiles,"Ash.Remove-"+Guid.NewGuid().ToString("N"));
        progress.Report((25,"Removing Ash…"));InstallMoveRetry.DirectoryMove(InstallDir,removed,attempt=>{if(attempt==1||attempt%10==0)progress.Report((25,"Waiting for Ash files to be released…"));});
        try
        {
            progress.Report((65,"Removing Windows registration…"));
            if(File.Exists(Shortcut))File.Delete(Shortcut);
            Registry.LocalMachine.DeleteSubKeyTree(RegistryPath,false);
            BrowserRegistration.Remove();
        }
        catch
        {
            if(!Directory.Exists(InstallDir))InstallMoveRetry.DirectoryMove(removed,InstallDir);
            try{Register();BrowserRegistration.Register(Path.Combine(InstallDir,"Ash.exe"));}catch{}
            throw;
        }
        Directory.Delete(removed,true);
    }
}

internal sealed class SetupWindow:Window
{
    readonly TextBlock status=new(), detail=new();readonly Border fill=new(),track=new();readonly Button primary=new(),close=new();
    readonly CheckBox openAsh=new(){Content="Open Ash",IsChecked=true,Visibility=Visibility.Collapsed,FontSize=12,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,12),Cursor=System.Windows.Input.Cursors.Hand};
    readonly CheckBox removeLocalData=new(){Content="Delete all Ash files, including my local data",IsChecked=false,Visibility=Visibility.Collapsed,FontSize=12,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,12),Cursor=System.Windows.Input.Cursors.Hand};
    readonly SetupFlow flow;readonly string installDirectory;readonly Func<IntPtr,Task> launch;
    readonly bool removing;readonly Action<IProgress<(double Value,string Text)>,bool> operation;
    bool openingAsh;
    static Brush B(string value)=>(Brush)new BrushConverter().ConvertFromString(value)!;
    public SetupWindow(bool removing,string installDirectory,Action<IProgress<(double Value,string Text)>,bool> operation,Func<IntPtr,Task> launch)
    {
        this.removing=removing;this.operation=operation;this.installDirectory=installDirectory;this.launch=launch;flow=new SetupFlow(removing);
        Title=removing?"Uninstall Ash":"Ash Setup";Width=500;Height=removing?355:310;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterScreen;WindowStyle=WindowStyle.None;
        Background=B("#202020");Foreground=B("#efefef");FontFamily=new FontFamily(new Uri("pack://application:,,,/"),"./assets/fonts/#Inter, Segoe UI");
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(0),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(12),UseAeroCaptionButtons=false});
        var root=new Grid{ClipToBounds=true};root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(3)});Content=root;
        var frame=new Border{BorderBrush=B("#383b41"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),IsHitTestVisible=false};Grid.SetRowSpan(frame,3);Panel.SetZIndex(frame,10);root.Children.Add(frame);
        var central=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(22,18,22,6)};
        central.Children.Add(new Image{Source=AshBrand.Icon,Width=66,Height=66,Margin=new Thickness(0,0,0,12)});
        central.Children.Add(new TextBlock{Text="Ash",FontSize=28,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Foreground=Foreground});
        status.Text=removing?"Uninstall Ash?":"Ready to install Ash";status.Foreground=B("#d5d6de");status.TextAlignment=TextAlignment.Center;status.FontSize=13;status.Margin=new Thickness(0,14,0,0);central.Children.Add(status);
        detail.Text=removing?"Browsing data and preferences will be kept.":"Install location: "+installDirectory;detail.TextAlignment=TextAlignment.Center;detail.TextWrapping=TextWrapping.Wrap;detail.MaxWidth=430;detail.FontSize=11;detail.Foreground=B("#9396a5");detail.Margin=new Thickness(0,7,0,0);central.Children.Add(detail);root.Children.Add(central);
        var footer=new StackPanel{HorizontalAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(0,0,0,18)};
        Grid.SetRow(footer,1);root.Children.Add(footer);
        openAsh.Foreground=Foreground;openAsh.FocusVisualStyle=null;StyleCheckBox(openAsh);footer.Children.Add(openAsh);
        removeLocalData.Foreground=Foreground;removeLocalData.FocusVisualStyle=null;StyleCheckBox(removeLocalData);footer.Children.Add(removeLocalData);
        removeLocalData.Checked+=(_,_)=>detail.Text="Permanently removes this Windows user's Ash profile, history, saved passwords, Spaces and preferences. Downloads outside Ash's profile and other users' data are kept.";
        removeLocalData.Unchecked+=(_,_)=>detail.Text="Browsing data and preferences will be kept.";
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
        footer.Children.Add(buttons);
        StyleButton(primary);primary.Background=B("#393646");buttons.Children.Add(primary);
        primary.Click+=async (_,_)=>{
            if(openingAsh)return;
            if(flow.Stage==SetupStage.Complete)
            {
                if(flow.ShouldOpenAsh(openAsh.IsChecked==true))
                {
                    openingAsh=true;primary.IsEnabled=false;close.IsEnabled=false;openAsh.IsEnabled=false;
                    status.Text="Opening Ash…";
                    try{await launch(new WindowInteropHelper(this).Handle);}
                    catch(Exception){openAsh.IsChecked=false;status.Text="Ash is installed.";detail.Text="Windows could not open Ash without administrator privileges. Open Ash manually from Start.";return;}
                    finally{openingAsh=false;primary.IsEnabled=true;close.IsEnabled=true;openAsh.IsEnabled=true;}
                }
                Close();
            }
            else Begin();
        };
        StyleButton(close);close.Content="×";close.Width=30;close.Height=30;
        close.HorizontalAlignment=HorizontalAlignment.Right;close.VerticalAlignment=VerticalAlignment.Top;close.Margin=new Thickness(0,4,6,0);
        close.Background=Brushes.Transparent;close.ToolTip="Close";System.Windows.Automation.AutomationProperties.SetName(close,"Close setup");
        close.Click+=(_,_)=>{if(flow.CanClose)Close();};root.Children.Add(close);
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape&&flow.CanClose){e.Handled=true;Close();}};
        central.MouseLeftButtonDown+=(_,e)=>{try{DragMove();}catch(InvalidOperationException){}};
        track.Background=B("#393b43");fill.Background=B("#b0a0ff");fill.HorizontalAlignment=HorizontalAlignment.Left;fill.Width=0;track.Child=fill;Grid.SetRow(track,2);root.Children.Add(track);
        Closing+=(_,e)=>{if(!flow.CanClose||openingAsh)e.Cancel=true;};
        RefreshActions();
    }
    static void StyleButton(Button b)
    {
        b.Background=B("#30323a");b.Foreground=B("#efeff5");b.Width=104;b.Height=32;b.BorderThickness=new Thickness(0);b.FontSize=12;b.Cursor=System.Windows.Input.Cursors.Hand;
        var t=new ControlTemplate(typeof(Button));var border=new FrameworkElementFactory(typeof(Border));border.Name="Surface";border.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));border.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});var cp=new FrameworkElementFactory(typeof(ContentPresenter));cp.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);cp.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);border.AppendChild(cp);t.VisualTree=border;var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Border.BackgroundProperty,B("#424550"),"Surface"));t.Triggers.Add(hover);b.Template=t;
    }
    static void StyleCheckBox(CheckBox box)
    {
        var template=new ControlTemplate(typeof(CheckBox));var row=new FrameworkElementFactory(typeof(StackPanel));row.SetValue(StackPanel.OrientationProperty,Orientation.Horizontal);
        var check=new FrameworkElementFactory(typeof(Border));check.Name="Box";check.SetValue(Border.WidthProperty,18d);check.SetValue(Border.HeightProperty,18d);check.SetValue(Border.CornerRadiusProperty,new CornerRadius(4));check.SetValue(Border.BackgroundProperty,B("#30323a"));check.SetValue(Border.BorderBrushProperty,B("#686b76"));check.SetValue(Border.BorderThicknessProperty,new Thickness(1));check.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,9,0));check.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        var tick=new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));tick.Name="Tick";tick.SetValue(System.Windows.Shapes.Path.DataProperty,Geometry.Parse("M4 9 L7.5 12.5 L14 5.5"));tick.SetValue(System.Windows.Shapes.Path.StrokeProperty,B("#202020"));tick.SetValue(System.Windows.Shapes.Path.StrokeThicknessProperty,2d);tick.SetValue(UIElement.VisibilityProperty,Visibility.Collapsed);check.AppendChild(tick);row.AppendChild(check);
        var label=new FrameworkElementFactory(typeof(ContentPresenter));label.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);label.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);row.AppendChild(label);template.VisualTree=row;
        var active=new Trigger{Property=System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,Value=true};active.Setters.Add(new Setter(Border.BackgroundProperty,B("#b0a0ff"),"Box"));active.Setters.Add(new Setter(Border.BorderBrushProperty,B("#b0a0ff"),"Box"));active.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Visible,"Tick"));template.Triggers.Add(active);
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Border.BorderBrushProperty,B("#e5dbff"),"Box"));template.Triggers.Add(hover);
        var focus=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};focus.Setters.Add(new Setter(Border.BorderBrushProperty,B("#f5f5f5"),"Box"));template.Triggers.Add(focus);box.Template=template;
    }
    void RefreshActions()
    {
        primary.Content=flow.PrimaryLabel;primary.Visibility=flow.Busy?Visibility.Collapsed:Visibility.Visible;
        close.IsEnabled=flow.CanClose;close.Opacity=flow.CanClose?1:.38;
        openAsh.Visibility=flow.ShowOpenAsh?Visibility.Visible:Visibility.Collapsed;
        removeLocalData.Visibility=flow.ShowRemoveLocalData?Visibility.Visible:Visibility.Collapsed;
    }
    async void Begin()
    {
        if(!flow.TryBegin(removeLocalData.IsChecked==true))return;
        fill.Background=B("#b0a0ff");fill.Width=0;bool success=false;RefreshActions();
        status.Text=removing?"Uninstalling Ash…":"Installing Ash…";detail.Text=removing?(flow.RemoveLocalData?"Deleting your local Ash data.":"Keeping your browsing data."):"Installing to "+installDirectory;
        var progress=new Progress<(double Value,string Text)>(p=>{if(flow.Busy){fill.Width=Math.Max(0,track.ActualWidth*p.Value/100);status.Text=p.Text;}});
        try{await Task.Run(()=>operation(progress,flow.RemoveLocalData));success=true;status.Text=removing?"Ash has been uninstalled.":"Ash is installed.";detail.Text=removing?(flow.RemoveLocalData?"Your local Ash profile has also been removed.":"Your browsing data is unchanged."):"Installation completed successfully.";fill.Width=track.ActualWidth;}
        catch(Exception ex){status.Text=removing?"Uninstall could not finish.":"Setup could not finish.";detail.Text=ex.Message;fill.Background=B("#e58b8b");}
        finally{flow.Finish(success);RefreshActions();}
    }
}

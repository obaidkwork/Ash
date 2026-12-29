using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace Ash;

internal sealed class BrowserSession
{
    public string Directory {get;}
    public StateStore Store {get;}
    public BrowserState State {get;}
    public DownloadTracker Downloads {get;}
    readonly List<MainWindow> windows=[];
    readonly Dictionary<Guid,PinAttempts> pinAttempts=[];
    readonly SessionSavePolicy savePolicy=new();
    readonly DispatcherTimer saveTimer=new(DispatcherPriority.Background);
    Window? saveOwner;
    bool saveFailed;
    public BrowserSession(string directory)
    {
        Directory=directory;Store=new StateStore(directory);State=Store.Load();Downloads=new DownloadTracker(State);
        saveTimer.Tick+=(_,_)=>SaveNow(saveOwner);
        AshTheme.Apply(State.Appearance);
        CleanupClosedPrivateFolders();
    }
    public MainWindow Start()=>Open(State.ActiveWorkspace,false);
    public MainWindow NewWindow(bool privateMode)
    {
        if(privateMode)return Open(Guid.Empty,true);
        int n=2;string name;
        do{name="Window "+n++;}while(State.Workspaces.Any(w=>w.Name==name));
        var w=new Workspace{Name=name};w.ActiveTab=w.Tabs[0].Id;State.Workspaces.Add(w);
        return Open(w.Id,false);
    }
    MainWindow Open(Guid workspace,bool privateMode)
    {
        var win=new MainWindow(this,workspace,privateMode);
        windows.Add(win);win.Closed+=(_,_)=>windows.Remove(win);win.Show();return win;
    }
    public void OpenSpace(Guid id)
    {
        if(!State.Workspaces.Any(w=>w.Id==id))return;
        var existing=windows.FirstOrDefault(w=>!w.IsPrivate&&w.SpaceId==id);
        if(existing!=null){if(existing.WindowState==WindowState.Minimized)existing.WindowState=WindowState.Normal;existing.Activate();return;}
        Open(id,false);
    }
    public void QueueSave(Window owner)
    {
        saveOwner=owner;
        long delay=savePolicy.Request(Environment.TickCount64);
        // If a busy page continues producing callbacks past the deadline, flush
        // right here rather than rescheduling a dispatcher timer indefinitely.
        if(delay==0){SaveNow(owner);return;}
        saveTimer.Stop();
        saveTimer.Interval=TimeSpan.FromMilliseconds(delay);
        saveTimer.Start();
    }
    public void SaveNow(Window? owner)
    {
        saveTimer.Stop();savePolicy.Complete();saveOwner=null;
        try{Store.Save(State);saveFailed=false;}
        catch(Exception ex)
        {
            if(saveFailed)return;
            saveFailed=true;
            var message="Ash couldn't save your session.\n"+ex.Message;
            if(owner?.IsVisible==true)MessageBox.Show(owner,message,"Ash");
            else MessageBox.Show(message,"Ash");
        }
    }
    public void SaveAppearance(Window owner)=>SaveNow(owner);
    void CleanupClosedPrivateFolders()
    {
        var root=Path.Combine(Directory,"PrivateSessions");
        try{
            if(!System.IO.Directory.Exists(root)||File.GetAttributes(root).HasFlag(FileAttributes.ReparsePoint))return;
            foreach(var folder in System.IO.Directory.EnumerateDirectories(root))DeletePrivateFolder(folder);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public void DeletePrivateFolder(string folder)
    {
        // Only directories created by Ash with a generated GUID in the isolated private root.
        var root=Path.Combine(Directory,"PrivateSessions");
        if(Path.GetDirectoryName(folder)!=root||!Guid.TryParseExact(Path.GetFileName(folder),"N",out _))return;
        try{
            if(!System.IO.Directory.Exists(root)||File.GetAttributes(root).HasFlag(FileAttributes.ReparsePoint))return;
            if(System.IO.Directory.Exists(folder)&&!File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint))
                System.IO.Directory.Delete(folder,true);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public MainWindow? OwnerOf(Guid id,MainWindow caller)=>windows.FirstOrDefault(w=>w!=caller&&!w.IsPrivate&&w.SpaceId==id);
    public PinAttempts Attempts(Guid id)
    {
        if(!pinAttempts.TryGetValue(id,out var attempts))pinAttempts[id]=attempts=new();
        return attempts;
    }
    public void RefreshAppearance()
    {
        AshTheme.Apply(State.Appearance);
        foreach(var win in windows.ToArray())win.RefreshAppearanceFromSession();
    }
    public void RefreshPerformance()
    {
        foreach(var window in windows.ToArray())window.RefreshPerformanceFromSession();
    }
    public void CloseAllForUpdate()
    {
        foreach(var win in windows.ToArray())win.Close();
        Application.Current.Shutdown();
    }
}

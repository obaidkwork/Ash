using System.IO;
using System.Windows;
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
    public BrowserSession(string directory)
    {
        Directory=directory;Store=new StateStore(directory);State=Store.Load();Downloads=new DownloadTracker(State);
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
    public void SaveAppearance(Window owner)
    {try{Store.Save(State);}catch(Exception ex){MessageBox.Show(owner,"Ash could not save your appearance preferences.\n"+ex.Message,"Ash");}}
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
    public void CloseAllForUpdate()
    {
        foreach(var win in windows.ToArray())win.Close();
        Application.Current.Shutdown();
    }
}

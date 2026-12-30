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
    public SessionRecoveryNotice RecoveryNotice {get;}
    readonly List<MainWindow> windows=[];
    readonly Dictionary<Guid,PinAttempts> pinAttempts=[];
    readonly SessionSavePolicy savePolicy=new();
    readonly DispatcherTimer saveTimer=new(DispatcherPriority.Background);
    Window? saveOwner;
    bool saveFailed;
    bool onboarding;
    readonly List<string> onboardingLinks=[];
    public BrowserSession(string directory)
    {
        Directory=directory;Store=new StateStore(directory);State=Store.Load();RecoveryNotice=new(Store.RecoveredFromInterruptedSave,Store.RecoveredFromBackup,Store.LoadFailed);Downloads=new DownloadTracker(State);
        saveTimer.Tick+=(_,_)=>SaveNow(saveOwner);
        AshTheme.Apply(State.Appearance);
        CleanupClosedPrivateFolders();
    }
    public void StartWithOnboarding(string? url)
    {
        if(!OnboardingFlow.ShouldOffer(State,url)){Start(url);return;}
        onboarding=true;
        try
        {
            StartupSplash.Play();
            var tour=new OnboardingWindow(this);
            tour.ContentRendered+=(_,_)=>{if(!tour.IsActive)tour.Activate();};
            try{tour.ShowDialog();}
            finally{AshTheme.Apply(State.Appearance);}
            // Closing an unfinished first launch exits unless an external link arrived.
            // Both splash transitions keep incoming links queued until the browser opens.
            if(State.OnboardingVersion==0&&onboardingLinks.Count==0)return;
            if(State.OnboardingVersion!=0)StartupSplash.Play();
        }
        finally{onboarding=false;}
        Start(onboardingLinks.FirstOrDefault());
        foreach(var link in onboardingLinks.Skip(1))OpenExternalUrl(link);
        onboardingLinks.Clear();
    }
    public MainWindow Start(string? url=null)
    {
        if(url==null)return Open(State.ActiveWorkspace,false);
        var chosen=State.Workspaces.First(w=>w.Id==State.ActiveWorkspace);
        if(chosen.Pin!=null)return NewWindow(false,url);
        AddExternalTab(chosen,url);return Open(chosen.Id,false);
    }
    static void AddExternalTab(Workspace space,string url)
    {
        var tab=new BrowserTab{Url=url,Title="Loading…"};
        space.Tabs.Add(tab);space.ActiveTab=tab.Id;
    }
    public bool OpenExternalUrl(string url)
    {
        if(DefaultBrowserContract.NormalizeUrl(url) is not string link)return false;
        if(onboarding){if(onboardingLinks.Count>=16)return false;onboardingLinks.Add(link);return true;}
        var window=windows.Where(w=>w.CanAcceptExternalUrl).OrderByDescending(w=>w.IsActive)
            .ThenByDescending(w=>w.SpaceId==State.ActiveWorkspace).FirstOrDefault();
        if(window!=null)window.OpenExternalUrl(link);
        else NewWindow(false,link);
        return true;
    }
    public MainWindow NewWindow(bool privateMode,string? url=null)
    {
        if(privateMode)return Open(Guid.Empty,true);
        int n=2;string name;
        do{name="Window "+n++;}while(State.Workspaces.Any(w=>w.Name==name));
        var w=new Workspace{Name=name};w.ActiveTab=w.Tabs[0].Id;if(url!=null)AddExternalTab(w,url);State.Workspaces.Add(w);
        return Open(w.Id,false);
    }
    MainWindow Open(Guid workspace,bool privateMode)
    {
        var win=new MainWindow(this,workspace,privateMode);
        windows.Add(win);win.Closed+=(_,_)=>windows.Remove(win);win.Show();win.Activate();return win;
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
            foreach(var folder in System.IO.Directory.EnumerateDirectories(root))SchedulePrivateFolderCleanup(folder);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public void SchedulePrivateFolderCleanup(string folder)
    {
        if(TryDeletePrivateFolder(folder))return;
        // WebView2 can release file handles shortly after its window closes.
        // Retry while Ash remains running; its next startup is the final fallback.
        _=Task.Run(async()=>{
            for(var i=0;i<6;i++)
            {
                await Task.Delay(500*(i+1));
                if(TryDeletePrivateFolder(folder))return;
            }
        });
    }
    bool TryDeletePrivateFolder(string folder)
    {
        var root=Path.Combine(Directory,"PrivateSessions");
        if(Path.GetDirectoryName(folder)!=root||!Guid.TryParseExact(Path.GetFileName(folder),"N",out _))return true;
        try
        {
            if(!System.IO.Directory.Exists(root)||File.GetAttributes(root).HasFlag(FileAttributes.ReparsePoint))return true;
            if(!System.IO.Directory.Exists(folder)||File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint))return true;
            System.IO.Directory.Delete(folder,true);return true;
        }
        catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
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

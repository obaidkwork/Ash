using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Ash;

public sealed partial class MainWindow
{
    readonly BackgroundMemoryBudget memoryBudget=new();
    readonly Dictionary<Guid,bool> memoryRequests=new();
    DispatcherTimer? memoryTimer;
    bool memoryHintUnavailable;
    readonly BackgroundMemoryBudget sleepBudget=new(BackgroundMemoryBudget.SleepGraceMilliseconds);
    readonly HashSet<Guid> sleepAttempted=[];
    readonly Dictionary<Guid,CoreWebView2> sleepPending=[];
    DispatcherTimer? sleepTimer;

    bool SpaceDownloading()=>state.DownloadHistory.Any(d=>d.SpaceId==activeWorkspace&&downloads.CanCancel(d));
    bool CanSleepView(Guid id,CoreWebView2 core)
    {
        var tab=Work.Tabs.FirstOrDefault(t=>t.Id==id);
        if(closing||tab==null||errors.ContainsKey(id))return false;
        // A live opener/popup pair may still exchange authentication results.
        // Do not suspend either endpoint while the relationship is live.
        if(pendingPopups.Contains(id)||popupParents.ContainsKey(id)||popupParents.ContainsValue(id))return false;
        if(!BackgroundMemoryBudget.CanSleep(state.SleepInactiveTabs,id==Work.ActiveTab,tab.Pinned,
            navigationActivity.IsLoading(id,false),false,SpaceDownloading(),lockedSpace,isPrivate))return false;
        try{return !core.IsDocumentPlayingAudio;}
        catch(Exception ex) when(ex is NotImplementedException or InvalidOperationException or COMException){return false;}
    }

    void WakeTab(Guid id,CoreWebView2 core)
    {
        sleepBudget.Forget(id);
        if(!sleepAttempted.Remove(id)&&!sleepPending.ContainsKey(id))return;
        try{if(core.IsSuspended)core.Resume();}
        catch(Exception ex) when(ex is NotImplementedException or InvalidOperationException or COMException){System.Diagnostics.Debug.WriteLine(ex);}
    }

    async Task SleepTab(Guid id,WebView2CompositionControl view,CoreWebView2 core)
    {
        sleepPending[id]=core;
        try
        {
            bool suspended=await core.TrySuspendAsync();
            // Selection, lock, activity and disposal may change while the engine
            // completes its async request. Never leave an active tab suspended.
            if(!views.TryGetValue(id,out var current)||!ReferenceEquals(current,view)||closing)return;
            if(suspended&&(!sleepAttempted.Contains(id)||!CanSleepView(id,core)))
            {
                try{if(core.IsSuspended)core.Resume();}
                catch(Exception ex) when(ex is NotImplementedException or InvalidOperationException or COMException){System.Diagnostics.Debug.WriteLine(ex);}
                sleepBudget.Forget(id);sleepAttempted.Remove(id);
            }
        }
        catch(Exception ex) when(ex is NotImplementedException or InvalidOperationException or COMException){System.Diagnostics.Debug.WriteLine(ex);}
        finally{if(sleepPending.TryGetValue(id,out var pending)&&ReferenceEquals(pending,core))sleepPending.Remove(id);}
    }

    void RefreshTabSleeping()
    {
        sleepTimer?.Stop();
        if(closing||views.Count==0)return;
        if(!state.SleepInactiveTabs&&sleepAttempted.Count==0&&sleepPending.Count==0){sleepBudget.Clear();return;}
        long now=Environment.TickCount64;
        long? next=null;
        foreach(var (id,view) in views.ToArray())
        {
            if(view.CoreWebView2 is not CoreWebView2 core)continue;
            if(!CanSleepView(id,core)){WakeTab(id,core);continue;}
            var decision=sleepBudget.Evaluate(id,true,now);
            if(decision.RecheckInMilliseconds is long delay)
                next=next is long current?Math.Min(current,delay):delay;
            if(decision.Low&&!sleepPending.ContainsKey(id)&&sleepAttempted.Add(id))
                _=SleepTab(id,view,core);
        }
        if(next is not long recheck)return;
        if(sleepTimer==null)
        {
            sleepTimer=new DispatcherTimer(DispatcherPriority.Background,Dispatcher);
            sleepTimer.Tick+=(_,_)=>RefreshTabSleeping();
        }
        sleepTimer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,recheck));sleepTimer.Start();
    }

    // Event-driven and one-shot: there is no permanent polling timer. A hidden
    // tab gets a normal warm grace period so rapidly switched tabs don't churn.
    void RefreshMemoryTargets()
    {
        memoryTimer?.Stop();
        RefreshTabSleeping();
        if(closing||memoryHintUnavailable||views.Count==0)return;
        var now=Environment.TickCount64;
        long? next=null;
        // Conservatively protect every active view in a Space while any download
        // is running there. Download tracking remains independent of renderer state.
        bool downloading=SpaceDownloading();
        foreach(var (id,view) in views)
        {
            if(pendingPopups.Contains(id)||view.CoreWebView2 is not CoreWebView2 core||errors.ContainsKey(id))continue;
            var selected=id==Work.ActiveTab;
            var navigating=navigationActivity.IsLoading(id,false);
            bool playingAudio=false;
            if(!selected&&!navigating&&!downloading)
                try{playingAudio=core.IsDocumentPlayingAudio;}
                catch(Exception ex) when(ex is NotImplementedException or InvalidOperationException or COMException)
                {
                    // If the engine can't report media activity, don't lower memory.
                    playingAudio=true;
                }
            // Keep the selected page warm even when a Space is locked, preserving
            // instant unlock and live forms/media. Pinned pages continue to execute.
            var eligible=BackgroundMemoryBudget.CanTrim(selected,navigating,playingAudio,downloading);
            var decision=memoryBudget.Evaluate(id,eligible,now);
            if(decision.RecheckInMilliseconds is long delay)
                next=next is long current?Math.Min(current,delay):delay;
            // An initialized WebView defaults to Normal. Only call on a change.
            if(!memoryRequests.TryGetValue(id,out bool previous))memoryRequests[id]=previous=false;
            if(previous==decision.Low)continue;
            try
            {
                core.MemoryUsageTargetLevel=decision.Low?CoreWebView2MemoryUsageTargetLevel.Low:CoreWebView2MemoryUsageTargetLevel.Normal;
                memoryRequests[id]=decision.Low;
            }
            // Older runtime versions may not implement the optional property.
            catch(NotImplementedException){memoryHintUnavailable=true;break;}
            catch(COMException ex) when(unchecked((uint)ex.HResult) is 0x80004001 or 0x80004002)
            {memoryHintUnavailable=true;break;}
            catch(Exception ex) when(ex is InvalidOperationException or COMException)
            {
                // Remember an unsuccessful Low attempt as requested so repeated
                // navigation/title events don't hammer an unavailable renderer.
                // A later Normal transition is still requested.
                memoryRequests[id]=decision.Low;
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }
        if(memoryHintUnavailable)
        {
            // Ensure a previously lowered view isn't stranded on Low if another
            // view reports an unsupported interface.
            foreach(var (id,view) in views)
                if(memoryRequests.GetValueOrDefault(id)&&view.CoreWebView2 is CoreWebView2 core)
                    try{core.MemoryUsageTargetLevel=CoreWebView2MemoryUsageTargetLevel.Normal;}
                    catch(Exception ex) when(ex is NotImplementedException or InvalidOperationException or COMException){}
            memoryRequests.Clear();memoryBudget.Clear();return;
        }
        if(next is not long recheck)return;
        if(memoryTimer==null)
        {
            memoryTimer=new DispatcherTimer(DispatcherPriority.Background,Dispatcher);
            memoryTimer.Tick+=(_,_)=>RefreshMemoryTargets();
        }
        memoryTimer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,recheck));
        memoryTimer.Start();
    }

    void MonitorMemoryActivity(CoreWebView2 core,Func<bool> current)
    {
        core.NavigationStarting+=(_,_)=>{if(current())RefreshMemoryTargets();};
        core.NavigationCompleted+=(_,_)=>{if(current())RefreshMemoryTargets();};
        try{core.IsDocumentPlayingAudioChanged+=(_,_)=>{if(current())RefreshMemoryTargets();};}
        catch(Exception ex) when(ex is NotImplementedException or InvalidOperationException or COMException)
        {
            // Failed media monitoring: err on the side of keeping pages normal.
            memoryHintUnavailable=true;
            foreach(var (id,view) in views)
                if(memoryRequests.GetValueOrDefault(id)&&view.CoreWebView2 is CoreWebView2 existing)
                    try{existing.MemoryUsageTargetLevel=CoreWebView2MemoryUsageTargetLevel.Normal;}
                    catch(Exception e) when(e is NotImplementedException or InvalidOperationException or COMException){}
            memoryTimer?.Stop();memoryBudget.Clear();memoryRequests.Clear();
        }
        RefreshMemoryTargets();
    }

    void ForgetMemoryTarget(Guid id)
    {
        memoryBudget.Forget(id);
        memoryRequests.Remove(id);
        sleepBudget.Forget(id);sleepAttempted.Remove(id);sleepPending.Remove(id);
    }
    void ResetMemoryTargets()
    {
        memoryTimer?.Stop();sleepTimer?.Stop();
        memoryBudget.Clear();memoryRequests.Clear();sleepBudget.Clear();sleepAttempted.Clear();sleepPending.Clear();
    }
}

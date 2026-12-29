using Ash;

internal static class BackgroundMemoryBudgetTests
{
    public static void Run(Action<bool,string> check)
    {
        check(BackgroundMemoryBudget.CanTrim(false,false,false,false),"quiet background view can receive low memory hint");
        check(!BackgroundMemoryBudget.CanTrim(true,false,false,false),"selected view always normal");
        check(!BackgroundMemoryBudget.CanTrim(false,true,false,false),"loading view always normal");
        check(!BackgroundMemoryBudget.CanTrim(false,false,true,false),"audio-playing view always normal");
        check(!BackgroundMemoryBudget.CanTrim(false,false,false,true),"running download protects Space views");
        check(BackgroundMemoryBudget.CanSleep(true,false,false,false,false,false,false,false),"opt-in quiet unpinned tab may sleep");
        check(!BackgroundMemoryBudget.CanSleep(false,false,false,false,false,false,false,false),"tab sleeping off by default");
        check(!BackgroundMemoryBudget.CanSleep(true,true,false,false,false,false,false,false),"selected tab never sleeps");
        check(!BackgroundMemoryBudget.CanSleep(true,false,true,false,false,false,false,false),"pinned tab never sleeps");
        check(!BackgroundMemoryBudget.CanSleep(true,false,false,true,false,false,false,false),"navigating tab never sleeps");
        check(!BackgroundMemoryBudget.CanSleep(true,false,false,false,true,false,false,false),"audible tab never sleeps");
        check(!BackgroundMemoryBudget.CanSleep(true,false,false,false,false,true,false,false),"downloads keep Space awake");
        check(!BackgroundMemoryBudget.CanSleep(true,false,false,false,false,false,true,false),"locked Space tabs stay live");
        check(!BackgroundMemoryBudget.CanSleep(true,false,false,false,false,false,false,true),"private tabs never auto-sleep");
        var sleep=new BackgroundMemoryBudget(BackgroundMemoryBudget.SleepGraceMilliseconds);
        var quiet=Guid.NewGuid();
        check(sleep.Evaluate(quiet,true,100)==(false,300_000L),"sleep waits five full idle minutes");
        check(sleep.Evaluate(quiet,true,300_099)==(false,1L),"sleep does not start early");
        check(sleep.Evaluate(quiet,true,300_100)==(true,(long?)null),"sleep becomes eligible at five minutes");
        check(sleep.Evaluate(quiet,false,300_101)==(false,(long?)null)&&sleep.Evaluate(quiet,true,300_102)==(false,300_000L),"activity resets sleep grace");
        var policy=new BackgroundMemoryBudget();
        var first=Guid.NewGuid();var other=Guid.NewGuid();
        check(policy.Evaluate(first,true,100)==(false,10_000L),"memory hint starts after ten-second grace");
        check(policy.Evaluate(first,true,9_100)==(false,1_000L),"repeated events preserve initial grace start");
        check(policy.Evaluate(first,true,10_100)==(true,(long?)null),"inactive view reaches low target and stops polling");
        check(policy.Evaluate(other,true,10_100)==(false,10_000L),"tabs have independent grace periods");
        check(policy.Evaluate(first,false,10_101)==(false,(long?)null),"selection or activity restores normal immediately");
        check(policy.Evaluate(first,true,10_102)==(false,10_000L),"background grace restarts after activity");
        policy.Forget(other);
        check(policy.Evaluate(other,true,25_000)==(false,10_000L),"closed/retried tab cannot inherit old timer");
        policy.Clear();
        check(policy.Evaluate(first,true,99_000)==(false,10_000L),"Space close/switch clears pending memory budget");
    }
}

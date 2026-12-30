using Ash;

internal static class StabilityChecks
{
    public static void Run(Action<bool,string> check)
    {
        var recovered=new SessionRecoveryNotice(true,true,true);
        check(recovered.Take(true)==null,"private window cannot consume or display recovery notice");
        check(recovered.Take(false)?.Detail.Contains("interrupted save")==true,"completed orphan recovery takes precedence over backup and unreadable flags");
        check(recovered.Take(false)==null,"recovery notice is shown only once per browser session");
        check(new SessionRecoveryNotice(false,true,true).Take(false)?.Detail.Contains("local backup")==true,"backup recovery takes precedence over unreadable primary");
        check(new SessionRecoveryNotice(false,false,true).Take(false)?.Detail.Contains("preserve the damaged session file")==true,"unreadable recovery warns about preserving damaged session");
        check(new SessionRecoveryNotice(false,false,false).Take(false)==null,"healthy startup has no recovery notice");
        var saves=new SessionSavePolicy();
        check(!saves.Pending&&saves.Request(1000)==350&&saves.Pending,"session autosave starts with a short quiet period");
        check(saves.Request(1200)==350&&saves.Request(2880)==120,"continuous browser events cannot defer saving past two seconds");
        check(saves.Request(3000)==0&&saves.Request(3100)==0,"overdue save is dispatched promptly, not restarted");
        saves.Complete();
        check(!saves.Pending&&saves.Request(5000)==350,"saving resets the shared burst deadline");
        saves.Complete();
        saves.Request(10000);
        check(saves.Request(9999)==350,"a backwards clock sample does not create an overdue save");

        var path=Path.Combine(Path.GetTempPath(),"ash-stability-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new StateStore(path);
            var state=store.Load();
            var tab=state.Workspaces[0].Tabs[0];
            check(store.Save(state)&&File.Exists(store.PathName),"write initial durable session snapshot");
            check(!store.Save(state)&&!File.Exists(store.BackupPath),"identical autosaves do not flush or rotate backups");
            tab.Url="https://example.org/";tab.Title="First page";
            check(store.Save(state)&&File.Exists(store.BackupPath),"real session changes still create a durable backup");
            var originalBackup=File.ReadAllBytes(store.BackupPath);
            check(!store.Save(state)&&File.ReadAllBytes(store.BackupPath).SequenceEqual(originalBackup),"no-op saves preserve the previous good state");
            var reopened=new StateStore(path).Load();
            check(reopened.Workspaces[0].Tabs[0].Url==tab.Url,"latest changed navigation survives restart");
            // A changed/missing primary must be rewritten, even if the in-memory state is unchanged.
            File.WriteAllText(store.PathName,"external change");
            check(store.Save(state)&&new StateStore(path).Load().Workspaces[0].Tabs[0].Url==tab.Url,"externally modified primary is rewritten");
            File.Delete(store.PathName);
            check(store.Save(state)&&File.Exists(store.PathName),"missing primary is recreated despite matching digest");
            File.WriteAllText(store.PathName,"{ damaged json");
            var recovery=new StateStore(path);var restored=recovery.Load();
            check(recovery.LoadFailed,"corrupt snapshot is detected");
            check(recovery.Save(restored)&&Directory.GetFiles(path,"session.json.corrupt-*").Length==1,"recovery always writes and preserves corrupt evidence");
        }
        finally{if(Directory.Exists(path))Directory.Delete(path,true);}

        var selected=Guid.NewGuid();var background=Guid.NewGuid();
        check(SpaceLaunch.CanInteract(selected,selected,false,false),"active unlocked view may show native site prompts");
        check(!SpaceLaunch.CanInteract(selected,background,false,false),"hidden tab cannot summon native site prompts");
        check(!SpaceLaunch.CanInteract(selected,selected,true,false),"locked Space cannot show native site prompts");
        check(!SpaceLaunch.CanInteract(selected,selected,false,true),"closing view cannot show native site prompts");
    }
}

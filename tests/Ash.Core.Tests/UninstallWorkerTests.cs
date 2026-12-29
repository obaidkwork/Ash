using Ash.Setup;

internal static class UninstallWorkerTests
{
    public static void Run(Action<bool,string> Check)
    {
        // Shared self-contained uninstaller: only declared, verified components
        // are copied, and mapped-runtime cleanup queues files before parent directories.
        var workerRoot=Path.Combine(Path.GetTempPath(),"ash-worker-tests-"+Guid.NewGuid().ToString("N"));
        var workerInstall=Path.Combine(workerRoot,"Ash");
        Directory.CreateDirectory(workerInstall);
        try
        {
            File.WriteAllText(Path.Combine(workerInstall,InstallerFiles.Marker),InstallerFiles.MarkerValue);
            string[] workerNames=["Ash-Uninstall.exe","Ash-Uninstall.dll","Ash-Uninstall.deps.json","Ash-Uninstall.runtimeconfig.json",
                "hostfxr.dll","hostpolicy.dll","coreclr.dll","PresentationFramework.dll","fr/PresentationFramework.resources.dll"];
            var records=new List<string>();
            foreach(var name in workerNames)
            {
                string path=Path.Combine(workerInstall,name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path,"fixture "+name);
                records.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)))+"  "+name);
            }
            string manifestPath=Path.Combine(workerInstall,UninstallWorkerFiles.ManifestName);
            File.WriteAllLines(manifestPath,records);
            File.WriteAllText(Path.Combine(workerInstall,"Ash.dll"),"browser-only file");
            UninstallWorkerFiles.ValidateInstall(workerInstall);
            string worker=Path.Combine(workerRoot,UninstallWorkerFiles.Prefix+Guid.NewGuid().ToString("N"));
            UninstallWorkerFiles.Stage(workerInstall,worker,workerRoot);
            Check(UninstallWorkerFiles.OwnsWorker(worker,workerRoot)&&workerNames.All(n=>File.ReadAllText(Path.Combine(worker,n))=="fixture "+n),"uninstaller stages exact recognized runtime files");
            Check(!File.Exists(Path.Combine(worker,"Ash.dll"))&&!File.Exists(Path.Combine(worker,InstallerFiles.Marker)),"uninstall worker excludes browser binaries and installation marker");
            var scheduled=new List<string>();
            bool queued=UninstallWorkerFiles.Cleanup(worker,workerRoot,path=>{scheduled.Add(path);return true;},(path,dir)=>throw new IOException("mapped file"));
            Check(queued&&scheduled[^1]==worker&&scheduled[^2]==Path.Combine(worker,UninstallWorkerFiles.Marker)&&scheduled.IndexOf(Path.Combine(worker,"fr","PresentationFramework.resources.dll"))<scheduled.IndexOf(Path.Combine(worker,"fr")),"locked worker cleanup schedules every file before child directory, marker and root");
            Check(!UninstallWorkerFiles.Cleanup(workerInstall,workerRoot,_=>throw new Exception("must not remove install directory")),"cleanup refuses actual installation");
            Check(UninstallWorkerFiles.Cleanup(worker,workerRoot,_=>false)&&!Directory.Exists(worker),"unlocked worker removed immediately");
            bool RejectWorker()
            {
                var dest=Path.Combine(workerRoot,UninstallWorkerFiles.Prefix+Guid.NewGuid().ToString("N"));
                try{UninstallWorkerFiles.Stage(workerInstall,dest,workerRoot);return false;}
                catch(IOException){return !Directory.Exists(dest);}
            }
            File.AppendAllText(Path.Combine(workerInstall,"coreclr.dll"),"tampered");
            Check(RejectWorker(),"tampered runtime prevents staging and leaves no worker");
            File.WriteAllText(Path.Combine(workerInstall,"coreclr.dll"),"fixture coreclr.dll");
            File.AppendAllLines(manifestPath,[records[0]]);
            Check(RejectWorker(),"duplicate manifest entry prevents staging");
            File.WriteAllLines(manifestPath,records.Append(new string('0',64)+"  ../other.dll"));
            Check(RejectWorker(),"worker traversal manifest rejected");
            File.WriteAllLines(manifestPath,records.Append(new string('0',64)+"  runtime/CON.dll"));
            Check(RejectWorker(),"worker Windows device paths rejected");
            File.WriteAllLines(manifestPath,records.Skip(1));
            Check(RejectWorker(),"missing required worker component rejected");
            File.WriteAllLines(manifestPath,records);
            Check(!UninstallWorkerFiles.IsWorkerPath(Path.Combine(workerRoot,UninstallWorkerFiles.Prefix+"bad"),workerRoot)
                &&!UninstallWorkerFiles.IsWorkerPath(Path.Combine(workerRoot,"unrelated",UninstallWorkerFiles.Prefix+Guid.NewGuid().ToString("N")),workerRoot),"worker must be a direct sibling with an exact GUID");
        }
        finally{Directory.Delete(workerRoot,true);}
        ProfileCleanupTests(Check);
    }

    static void ProfileCleanupTests(Action<bool,string> Check)
    {
        var noCleanup=new SetupFlow(true);
        Check(noCleanup.ShowRemoveLocalData&&!noCleanup.RemoveLocalData&&noCleanup.TryBegin()&&!noCleanup.RemoveLocalData&&!noCleanup.ShowRemoveLocalData,"normal uninstall defaults to retaining the profile");
        noCleanup.Finish(false);
        Check(noCleanup.TryBegin(true)&&!noCleanup.RemoveLocalData,"an uninstall retry cannot introduce a new deletion choice");
        var cleanup=new SetupFlow(true);
        Check(cleanup.TryBegin(true)&&cleanup.RemoveLocalData,"explicit Delete all Ash files choice captured only at start");
        cleanup.Finish(false);Check(cleanup.TryBegin(false)&&cleanup.RemoveLocalData,"profile cleanup retry retains original deliberate choice");
        var setup=new SetupFlow(false);
        Check(!setup.ShowRemoveLocalData&&setup.TryBegin(true)&&!setup.RemoveLocalData,"installer never accepts user profile removal");
        var root=Path.Combine(Path.GetTempPath(),"ash-profile-tests-"+Guid.NewGuid().ToString("N"));
        var local=Path.Combine(root,"Local");
        var profile=Path.Combine(local,"AshBrowser");
        var otherApp=Path.Combine(local,"OtherApp");
        var downloads=Path.Combine(root,"Downloads");
        Directory.CreateDirectory(Path.Combine(profile,"WebView2","Profile"));
        Directory.CreateDirectory(otherApp);Directory.CreateDirectory(downloads);
        var otherData=Path.Combine(otherApp,"keep.txt");
        var downloaded=Path.Combine(downloads,"keep.txt");
        File.WriteAllText(otherData,"unrelated");File.WriteAllText(downloaded,"user download");
        File.WriteAllText(Path.Combine(profile,"session.json"),"browsing data");
        File.WriteAllText(Path.Combine(profile,"WebView2","Profile","Cookies"),"cookies");
        try
        {
            LocalProfileCleanup.Remove(local);
            Check(!Directory.Exists(profile)&&File.Exists(otherData)&&File.Exists(downloaded)&&Directory.Exists(local),"explicit cleanup removes only AshBrowser from the selected user's LocalAppData");
            LocalProfileCleanup.Remove(local);
            Check(!Directory.Exists(profile)&&File.Exists(otherData),"absent Ash profile cleanup is idempotent");
            if(!OperatingSystem.IsWindows())
            {
                bool Reject(Action action){try{action();return false;}catch(IOException){return true;}}
                Directory.CreateSymbolicLink(profile,otherApp);
                Check(Reject(()=>LocalProfileCleanup.Remove(local))&&File.Exists(otherData),"profile path reparse point refused");
                Directory.Delete(profile);Directory.CreateDirectory(profile);
                var keep=Path.Combine(profile,"session.json");File.WriteAllText(keep,"keep until safe");
                var childLink=Path.Combine(profile,"link");Directory.CreateSymbolicLink(childLink,otherApp);
                Check(Reject(()=>LocalProfileCleanup.Remove(local))&&File.Exists(keep)&&File.Exists(otherData),"child reparse point refused before deleting any profile files");
                var alias=Path.Combine(root,"Alias");Directory.CreateSymbolicLink(alias,local);
                Check(Reject(()=>LocalProfileCleanup.Remove(alias))&&File.Exists(keep),"redirected ancestor refused");
                Directory.Delete(alias);Directory.Delete(childLink);
            }
        }
        finally{Directory.Delete(root,true);}
    }
}

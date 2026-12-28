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
    }
}

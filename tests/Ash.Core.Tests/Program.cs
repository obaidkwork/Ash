using Ash;
int count=0;
void Check(bool value,string test){if(!value)throw new Exception("FAIL "+test);Console.WriteLine("PASS "+test);count++;}
Check(Address.Interpret("example.org")=="https://example.org/","bare domain");
Check(Address.Interpret("https://example.org/a?q=abc")=="https://example.org/a?q=abc","HTTPS URL");
Check(Address.Interpret("http://localhost:8000/")=="http://localhost:8000/","local web URL");
Check(Address.Interpret("hello world")=="https://www.google.com/search?q=hello%20world","search encoding");
Check(Address.Interpret("javascript:alert(1)")==null,"JavaScript scheme blocked");
Check(Address.Interpret("file:///C:/Windows/test.txt")==null,"File URL blocked");
Check(Address.Interpret("data:text/html,hello")==null,"Data URL blocked");
Check(Address.Interpret("https://username:pass@example.org")==null,"Credentials in URL blocked");
Check(Address.Interpret("https://example.org\nfoo")==null,"control characters blocked");
Check(Address.Interpret("custom://test")==null,"custom scheme blocked");
Check(Address.Interpret(" ")==null,"blank input");
Check(Address.Interpret("https://example.org/\n")==null,"trailing control character blocked");
Check(Address.Interpret("\texample.org")==null,"leading control character blocked");
Check(!Address.IsWeb("https://example.org/\n"),"session URL rejects control character");
Check(MaximizePlacement.FromWorkArea(new(0,0,1920,1080),new(0,0,1920,1040))==new MaximizePlacement(0,0,1920,1040),"bottom taskbar excluded");
Check(MaximizePlacement.FromWorkArea(new(0,0,1920,1080),new(0,48,1920,1080))==new MaximizePlacement(0,48,1920,1032),"top taskbar excluded");
Check(MaximizePlacement.FromWorkArea(new(-2560,0,0,1440),new(-2512,0,0,1440))==new MaximizePlacement(48,0,2512,1440),"negative origin secondary monitor and left taskbar");
Check(MaximizePlacement.FromWorkArea(new(1920,-200,4480,1240),new(1920,-200,4432,1240))==new MaximizePlacement(0,0,2512,1440),"right taskbar secondary monitor");
Check(ShortcutDockLayout.Calculate(0,706)==new ShortcutDockLayout(0,false,112),"empty dock fits only add tile");
Check(ShortcutDockLayout.Calculate(4,706)==new ShortcutDockLayout(4,false,384),"four shortcuts match responsive V9 tile spacing");
Check(ShortcutDockLayout.Calculate(8,706)==new ShortcutDockLayout(8,false,656),"full V9 dock exactly 656 pixels");
Check(ShortcutDockLayout.Calculate(9,706)==new ShortcutDockLayout(7,true,656),"overflow reserves add and final ellipsis");
Check(ShortcutDockLayout.Calculate(100,440)==new ShortcutDockLayout(3,true,384),"narrow sidebar layout maintains all actions");
Check(ShortcutDockLayout.Calculate(8,706).Width<=706,"dock never wider than toolbar");
for(int width=180;width<=780;width++)for(int n=0;n<=30;n++){
 var layout=ShortcutDockLayout.Calculate(n,width);
 if(layout.Width>width||layout.VisibleCount>n||layout.Overflow!=(layout.VisibleCount<n))throw new Exception("Dock layout invariant failed");
}
Check(true,"18,631 dock size/count combinations preserve width and overflow access");
var dir=Path.Combine(Path.GetTempPath(),"ash-state-test-"+Guid.NewGuid().ToString("N"));
try{
 var storage=new StateStore(dir);var state=storage.Load();Check(state.Workspaces.Count==1&&state.Workspaces[0].Tabs.Count==1,"new session");
 var work=state.Workspaces[0]; var tab=work.Tabs[0]; tab.Url="https://example.org/";tab.Title="Example";
 var group=new TabGroup{Name="Research",Collapsed=true};work.Groups.Add(group);tab.GroupId=group.Id;
 var second=new Workspace{Name="Work"};state.Workspaces.Add(second);state.Normalize();state.ActiveWorkspace=second.Id;state.SidebarOpen=true;
 state.Shortcuts.Add(new(){Title="My folder",Children=[new(){Title="Example",Url="https://example.org/"}]});state.Bookmarks.Add(new(){Title="Example",Url="https://example.org/"});
 storage.Save(state);var loaded=storage.Load();Check(loaded.ActiveWorkspace==second.Id&&loaded.SidebarOpen,"workspace and sidebar restored");
 Check(loaded.Workspaces[0].Tabs[0].Url==tab.Url&&loaded.Workspaces[0].Tabs[0].GroupId==group.Id&&loaded.Workspaces[0].Groups[0].Collapsed,"tab, group and collapse restored");
 Check(loaded.Shortcuts.Last().Children!.Count==1&&loaded.Bookmarks.Count==1,"shortcuts, folders and bookmarks restored");
 loaded.Workspaces[0].Tabs[0].Url="javascript:alert(1)";loaded.Workspaces[0].Groups.Clear();loaded.Normalize();Check(loaded.Workspaces[0].Tabs[0].Url==""&&loaded.Workspaces[0].Tabs[0].GroupId==null,"invalid session values normalized");
 File.WriteAllText(storage.PathName,"broken JSON");var fallback=storage.Load();Check(storage.LoadFailed&&fallback.Workspaces.Count==1,"corrupt session handled");storage.Save(fallback);Check(Directory.GetFiles(dir,"session.json.corrupt-*").Length==1,"corrupt original preserved");
 // Two successful saves preserve the preceding good snapshot.
 var durableDir=Path.Combine(dir,"durability");var durable=new StateStore(durableDir);
 var original=durable.Load();original.Workspaces[0].Name="Recovered workspace";original.Workspaces[0].Tabs[0].Url="https://example.org/";
 durable.Save(original);original.Workspaces[0].Name="Newest";durable.Save(original);
 Check(File.Exists(durable.BackupPath),"previous session backup created");
 Check(durable.Load().Workspaces[0].Name=="Newest","primary preferred over backup");
 File.WriteAllText(durable.PathName,"{invalid");
 var recovered=durable.Load();
 Check(durable.LoadFailed&&durable.RecoveredFromBackup&&recovered.Workspaces[0].Name=="Recovered workspace","recover last known good session");
 Check(File.ReadAllText(durable.PathName)=="{invalid","damaged primary untouched until successful save");
 var backupBefore=File.ReadAllText(durable.BackupPath);
 durable.Save(recovered);
 Check(File.ReadAllText(durable.BackupPath)==backupBefore,"recovery save preserves last good backup");
 Check(Directory.GetFiles(durableDir,"session.json.corrupt-*").Single() is string archived&&File.ReadAllText(archived)=="{invalid","damaged session archived byte for byte");
 Check(durable.Load().Workspaces[0].Name=="Recovered workspace"&&!durable.RecoveredFromBackup,"recovered primary restored");
 File.Delete(durable.PathName);
 Check(durable.Load().Workspaces[0].Name=="Recovered workspace"&&durable.RecoveredFromBackup,"missing primary recovered from backup");
 durable.Save(recovered);Check(!Directory.GetFiles(durableDir,"session.json.tmp-*").Any(),"temporary save files cleaned");
 File.WriteAllText(durable.PathName,"null");File.WriteAllText(durable.BackupPath,"broken");
 Check(durable.Load().Workspaces.Count==1&&durable.LoadFailed&&!durable.RecoveredFromBackup,"both unreadable sessions handled");
 durable.Save(recovered);
 Check(File.ReadAllText(durable.BackupPath)=="broken","unreadable backup preserved during recovery");
 // Repair malformed values without discarding other valid tabs and shortcuts.
 var dupe=Guid.NewGuid();var groupId=Guid.NewGuid();var malformed=new BrowserState {
   Workspaces=[null!,new(){Id=Guid.Empty,Name=null!,Tabs=[null!,new(){Id=dupe,Url="https://example.org/",Title=null!,GroupId=groupId},new(){Id=dupe,Url="https://example.com/",Title="Valid"}],Groups=[null!,new(){Id=groupId,Name=null!},new(){Id=groupId,Name="Other"}]},new(){Id=Guid.Empty,Tabs=[new(){Id=dupe,Url="https://example.net/"}]}],
   Shortcuts=[null!,new(){Title=null!,Url="https://example.org/"},new(){Title=null!,Children=[null!,new(){Title=null!,Url="https://example.net/"},new(){Url="file:///bad"},new(){Children=[]}]}],
   Bookmarks=[null!,new(){Title=null!,Url="https://example.org/"}]
 };
 malformed.Normalize();
 Check(malformed.Workspaces.Count==2&&malformed.Workspaces.Select(w=>w.Id).Distinct().Count()==2&&malformed.Workspaces.All(w=>w.Id!=Guid.Empty),"repair invalid workspace IDs and null workspace entries");
 Check(malformed.Workspaces.SelectMany(w=>w.Tabs).Select(t=>t.Id).Distinct().Count()==3,"unique tab IDs across all workspaces");
 Check(malformed.Workspaces[0].Tabs[0].Title=="https://example.org/"&&malformed.Workspaces[0].Tabs[1].Title=="Valid","repair missing titles without losing valid tabs");
 Check(malformed.Workspaces[0].Groups.Select(g=>g.Id).Distinct().Count()==2&&malformed.Workspaces[0].Tabs[0].GroupId==groupId,"repair groups while preserving original association");
 Check(malformed.Shortcuts.Count==2&&malformed.Shortcuts[1].Children!.Count==1&&malformed.Shortcuts[1].Title=="Folder","repair malformed shortcut folders");
 Check(malformed.Bookmarks.Count==1&&malformed.Bookmarks[0].Title=="https://example.org/","repair bookmark titles");
 Check(malformed.Workspaces.All(w=>w.Tabs.Any(t=>t.Id==w.ActiveTab))&&malformed.Workspaces.Any(w=>w.Id==malformed.ActiveWorkspace),"repair active selections");
 var ids=malformed.Workspaces.SelectMany(w=>w.Tabs).Select(t=>t.Id).ToArray();malformed.Normalize();
 Check(ids.SequenceEqual(malformed.Workspaces.SelectMany(w=>w.Tabs).Select(t=>t.Id)),"normalization idempotent");
 }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
Console.WriteLine($"{count} tests passed.");

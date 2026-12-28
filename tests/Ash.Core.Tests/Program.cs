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
}finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
Console.WriteLine($"{count} tests passed.");

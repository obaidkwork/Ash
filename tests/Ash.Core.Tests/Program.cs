using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Ash.Setup;
using Ash;
int count=0;
void Check(bool value,string test){if(!value)throw new Exception("FAIL "+test);Console.WriteLine("PASS "+test);count++;}
UninstallWorkerTests.Run(Check);
BackgroundMemoryBudgetTests.Run(Check);
StabilityChecks.Run(Check);
Check(OnboardingFlow.ShouldOffer(new BrowserState{OnboardingVersion=0},null),"new profile offers first launch");
Check(!OnboardingFlow.ShouldOffer(new BrowserState(),null),"legacy profile skips onboarding");
Check(!OnboardingFlow.ShouldOffer(new BrowserState{OnboardingVersion=1},null),"completed first launch never repeats");
Check(!OnboardingFlow.ShouldOffer(new BrowserState{OnboardingVersion=0},"https://example.org/"),"external link starts browser without blocking onboarding");
Check(OnboardingFlow.PreviousStep(0)==0&&OnboardingFlow.NextStep(5)==5&&OnboardingFlow.NextStep(1)==2&&OnboardingFlow.PreviousStep(4)==3,"six-step flow clamps navigation");
var firstRun=new BrowserState{OnboardingVersion=0};firstRun.Normalize();var initialId=firstRun.Workspaces[0].Id;
var appearance=new BrowserAppearance{Theme="Light",GlassEnabled=true,Tint="#d495a0"};
OnboardingFlow.Complete(firstRun,appearance,[new Workspace{Name="Work",Icon="briefcase",Color="#d495a0"},new Workspace{Name=" work "},new Workspace{Name="Personal"},new Workspace{Name=" Study ",Icon="folder",Color="#8eafd2"},new Workspace{Name="Bad\nName"}]);
Check(firstRun.OnboardingVersion==1&&firstRun.Appearance.Theme=="Light"&&firstRun.Appearance.GlassEnabled&&firstRun.Appearance.Tint=="#d495a0","completion applies independent appearance settings");
Check(firstRun.Workspaces.Count==3&&firstRun.Workspaces[0].Id==initialId&&firstRun.ActiveWorkspace==initialId,"first launch adds uniquely named spaces without changing existing selection");
Check(firstRun.Workspaces[1].Name=="Work"&&firstRun.Workspaces[2].Name=="Study"&&firstRun.Workspaces[2].Tabs.Count==1&&firstRun.Workspaces[2].ActiveTab==firstRun.Workspaces[2].Tabs[0].Id,"new spaces have valid empty tabs and trimmed names");
Check(firstRun.Workspaces[1].Color=="#d495a0"&&firstRun.Workspaces[1].Icon=="briefcase"&&firstRun.Workspaces[2].Color=="#8eafd2"&&firstRun.Workspaces[2].Icon=="folder","onboarding preserves chosen Space badges");
Check(OnboardingFlow.ValidSpaceName("  ")==null&&OnboardingFlow.ValidSpaceName(new string('x',41))==null,"invalid space name rejected");
OnboardingFlow.Complete(firstRun,new BrowserAppearance(),[new Workspace{Name="Extra"}]);
Check(firstRun.Workspaces.Count==3&&firstRun.Appearance.Theme=="Light","completion is idempotent");
var skipped=new BrowserState{OnboardingVersion=0};OnboardingFlow.Complete(skipped,null,null);
Check(skipped.OnboardingVersion==1&&skipped.Workspaces.Count==1&&skipped.Appearance.Theme=="Dark","skip keeps defaults and completes first launch");
var oldProfile=new BrowserState();OnboardingFlow.Complete(oldProfile,appearance,[new Workspace{Name="Extra"}]);
Check(oldProfile.OnboardingVersion==null&&oldProfile.Workspaces.Count==1,"onboarding cannot mutate upgraded profile");
OnboardingFlow.Complete(oldProfile,appearance,[new Workspace{Name="Personal"},new Workspace{Name="Work"}],replay:true);
Check(oldProfile.OnboardingVersion==1&&oldProfile.Workspaces.Count==2&&oldProfile.Appearance.Theme=="Light","explicit setup tour can apply choices without duplicating existing spaces");
var onboardingTestFolder=Path.Combine(Path.GetTempPath(),"ash-onboarding-test-"+Guid.NewGuid().ToString("N"));
try{
 var onboardingStore=new StateStore(onboardingTestFolder);var fresh=onboardingStore.Load();
 Check(fresh.OnboardingVersion==0&&OnboardingFlow.ShouldOffer(fresh,null),"empty store marks a new first launch");
 OnboardingFlow.Complete(fresh,appearance,[new Workspace{Name="Work"}]);onboardingStore.Save(fresh);
 var loaded=new StateStore(onboardingTestFolder).Load();
 Check(loaded.OnboardingVersion==1&&loaded.Appearance.Theme=="Light"&&loaded.Workspaces.Count==2&&!OnboardingFlow.ShouldOffer(loaded,null),"completed marker survives atomic save and restart");
 onboardingStore.Save(new BrowserState());
 Check(new StateStore(onboardingTestFolder).Load().OnboardingVersion==null,"existing session with no marker is not treated as first launch");
}finally{if(Directory.Exists(onboardingTestFolder))Directory.Delete(onboardingTestFolder,true);}
Check(DefaultBrowserContract.Parse(["--open-url","https://example.org/a?x=1&y=2#top"])=="https://example.org/a?x=1&y=2#top","Windows link preserves query and fragment");
Check(DefaultBrowserContract.Parse(["--open-url","http://example.org"])=="http://example.org/","Windows HTTP link normalized");
Check(DefaultBrowserContract.Parse(["--open-url","file:///C:/secret.html"])==null&&DefaultBrowserContract.Parse(["--open-url","javascript:alert(1)"])==null,"Windows external handler rejects non-web links");
Check(DefaultBrowserContract.Parse(["--open-url","https://user:pass@example.org"])==null,"Windows handler rejects credential URLs");
Check(DefaultBrowserContract.Parse(["--open-url","https://example.org/\nhi"])==null,"Windows handler rejects control characters");
Check(DefaultBrowserContract.Parse(["--open-url","example.org"])==null,"Windows handler never interprets bare input as a search");
Check(DefaultBrowserContract.Parse(["--open-url","https://example.org/","--other"])==null&&DefaultBrowserContract.Parse([])==null,"external invocation requires exact flag and one URI");
Check(DefaultBrowserContract.Parse(["--open-url","https://example.org/"+new string('a',8192)])==null,"external URI bound");
Check(DefaultBrowserContract.Command(@"C:\Program Files\Ash\Ash.exe")=="\"C:\\Program Files\\Ash\\Ash.exe\" --open-url \"%1\"","Windows handler quotes exe and URI");
Check(DefaultBrowserContract.SettingsUri=="ms-settings:defaultapps?registeredAppMachine=Ash%20Browser","default settings link leaves Windows user in control");
Check(ShortcutInput.Create("  Example  "," example.org ") is {Title:"Example",Url:"https://example.org/"},"shortcut accepts and trims a bare domain");
Check(ShortcutInput.Create("Docs","https://example.org/a?q=two#top")?.Url=="https://example.org/a?q=two#top","shortcut preserves complete HTTPS URL");
Check(ShortcutInput.Create("Local","http://localhost:8080/")?.Url=="http://localhost:8080/","shortcut allows explicit HTTP local address");
Check(ShortcutInput.Create("Local","localhost:8080/")?.Url=="https://localhost:8080/","shortcut accepts bare localhost and port");
Check(ShortcutInput.Create("Local","192.0.2.1")?.Url=="https://192.0.2.1/","shortcut accepts a bare IP");
Check(ShortcutInput.Create("  ","example.org")==null,"shortcut rejects empty name");
Check(ShortcutInput.Create("Bad","https://")==null,"shortcut rejects incomplete address");
Check(ShortcutInput.Create("Bad","")==null,"shortcut rejects empty URL");
Check(ShortcutInput.Create("Bad","my search terms")==null,"shortcut never turns invalid address into search");
Check(ShortcutInput.Create("Bad","file:///C:/local.txt")==null&&ShortcutInput.Create("Bad","javascript:alert(1)")==null&&ShortcutInput.Create("Bad","data:text/html,hi")==null,"shortcut blocks non-web schemes");
Check(ShortcutInput.Create("Bad","https://user:pass@example.org")==null&&ShortcutInput.Create("Bad","user@example.org")==null,"shortcut rejects credentials");
Check(ShortcutInput.Create("Bad","https://example.org/\nhi")==null&&ShortcutInput.Create("Bad\nName","https://example.org")==null,"shortcut rejects control characters");
Check(ShortcutInput.Create("Bad","//example.org")==null&&ShortcutInput.Create("Bad","/example.org")==null,"shortcut rejects relative URL");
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
Check(PopupPolicy.CanOpen("https://example.org/login",true,true,true,false,false),"active user-initiated web popup allowed");
Check(PopupPolicy.CanOpen("about:blank",true,true,true,false,false)&&PopupPolicy.CanOpen("",true,true,true,false,false),"native blank popup can establish opener");
Check(!PopupPolicy.CanOpen("https://example.org",false,true,true,false,false),"unsolicited popup blocked");
Check(!PopupPolicy.CanOpen("https://example.org",true,false,true,false,false),"stale view popup blocked");
Check(!PopupPolicy.CanOpen("https://example.org",true,true,false,false,false),"background popup blocked");
Check(!PopupPolicy.CanOpen("https://example.org",true,true,true,true,false),"locked Space popup blocked");
Check(!PopupPolicy.CanOpen("https://example.org",true,true,true,false,true),"closing window popup blocked");
foreach(var invalid in new[]{"file:///C:/test.txt","javascript:alert(1)","data:text/html,hi","about:settings","about:blank#fake","https://user:pass@example.org","https://example.org/\n","ms-settings:"})
    Check(!PopupPolicy.CanOpen(invalid,true,true,true,false,false)&&!PopupPolicy.CanNavigate(invalid,true),"unsafe popup URL blocked: "+invalid);
Check(PopupPolicy.Route("https://example.org/",true,true,true,false,false,true)==PopupRoute.Native,"warm web popup assigns fresh engine child");
Check(PopupPolicy.Route("https://example.org/",true,true,true,false,false,false)==PopupRoute.OrdinaryTab,"cold web popup falls back without waiting for renderer");
Check(PopupPolicy.Route("http://localhost:8765/popup.html",true,true,true,false,false,false)==PopupRoute.OrdinaryTab,"cold local target link remains usable");
Check(PopupPolicy.Route("about:blank",true,true,true,false,false,true)==PopupRoute.Native,"warm exact blank preserves native opener");
Check(PopupPolicy.Route("about:blank",true,true,true,false,false,false)==PopupRoute.Block,"cold blank does not create disconnected fake popup");
Check(PopupPolicy.Route("",true,true,true,false,false,false)==PopupRoute.Block,"cold empty target does not create ghost tab");
Check(PopupPolicy.Route("https://example.org/",false,true,true,false,false,true)==PopupRoute.Block,"warm spare not available to unsolicited popup");
Check(PopupPolicy.Route("https://example.org/",true,false,true,false,false,false)==PopupRoute.Block,"stale opener cannot use fallback");
Check(PopupPolicy.Route("https://example.org/",true,true,false,false,false,true)==PopupRoute.Block,"background opener cannot consume warm spare");
Check(PopupPolicy.Route("https://example.org/",true,true,true,true,false,false)==PopupRoute.Block,"locked Space cannot open fallback");
Check(PopupPolicy.Route("https://example.org/",true,true,true,false,true,true)==PopupRoute.Block,"closing Space cannot consume spare");
Check(PopupPolicy.Route("data:text/html,hello",true,true,true,false,false,true)==PopupRoute.Block,"unsafe request cannot consume spare");
Check(PopupPolicy.Route("https://user:pass@example.org",true,true,true,false,false,false)==PopupRoute.Block,"credential URL cannot use fallback");
Check(PopupPolicy.CanNavigate("about:blank",true)&&!PopupPolicy.CanNavigate("about:blank",false)&&!Address.IsWeb("about:blank"),"blank initialization does not extend ordinary address allowlist");
Check(PopupPolicy.CanNavigate("https://example.org/callback",false),"web callback navigation remains allowed");
Check(PopupPolicy.CanClose(true,false,false,true),"live unlocked native popup may close its own tab");
Check(!PopupPolicy.CanClose(true,false,false,false),"ordinary or restored tabs cannot close the host");
Check(!PopupPolicy.CanClose(false,false,false,true),"stale popup callback cannot close a replacement");
Check(!PopupPolicy.CanClose(true,true,false,true)&&!PopupPolicy.CanClose(true,false,true,true),"locked or closing Space rejects popup close");
Check(PopupPolicy.IsEngineCloseFrame("Microsoft.Web.WebView2.Wpf","CoreWebView2_WindowCloseRequested"),"WPF SDK host close is intercepted");
Check(PopupPolicy.IsEngineCloseFrame("Microsoft.Web.WebView2.Core","OnWindowCloseRequested"),"native callback frame protects inlined SDK handler");
Check(!PopupPolicy.IsEngineCloseFrame("Ash","CoreWebView2_WindowCloseRequested")&&!PopupPolicy.IsEngineCloseFrame("PresentationFramework","Close")&&!PopupPolicy.IsEngineHostClose(),"normal app and Windows closes are not intercepted");

Check(PopupPolicy.InitialUrl("")=="about:blank"&&PopupPolicy.InitialUrl("https://example.org/")=="https://example.org/","popup address display matches initial target");
var restoredPopup=new BrowserState();restoredPopup.Workspaces[0].Tabs[0].Url="about:blank";restoredPopup.Normalize();
Check(restoredPopup.Workspaces[0].Tabs[0].Url==""&&restoredPopup.Workspaces[0].Tabs[0].Title=="New tab","blank popup restores as ordinary new tab, not live opener");

Check(MaximizePlacement.FromWorkArea(new(0,0,1920,1080),new(0,0,1920,1040))==new MaximizePlacement(0,0,1920,1040),"bottom taskbar excluded");
Check(MaximizePlacement.FromWorkArea(new(0,0,1920,1080),new(0,48,1920,1080))==new MaximizePlacement(0,48,1920,1032),"top taskbar excluded");
Check(MaximizePlacement.FromWorkArea(new(-2560,0,0,1440),new(-2512,0,0,1440))==new MaximizePlacement(48,0,2512,1440),"negative origin secondary monitor and left taskbar");
Check(MaximizePlacement.FromWorkArea(new(1920,-200,4480,1240),new(1920,-200,4432,1240))==new MaximizePlacement(0,0,2512,1440),"right taskbar secondary monitor");
Check(RestoredWindowPlacement.Fit(new(-21,-74,1387,794),new(0,0,1366,720),16)==new PixelRect(16,16,1350,704),"1366x720 regression: restored title bar and controls remain onscreen");
Check(RestoredWindowPlacement.Fit(new(200,100,1100,700),new(0,0,1920,1040),16)==new PixelRect(200,100,1100,700),"already fitting user window unchanged");
Check(RestoredWindowPlacement.Fit(new(-40,-20,860,580),new(0,48,1920,1080),16)==new PixelRect(0,48,900,648),"clipped title bar and top taskbar corrected without resize");
Check(RestoredWindowPlacement.Fit(new(300,200,1708,1068),new(0,0,1366,720),16)==new PixelRect(16,16,1350,704),"oversized restored window recentered");
Check(RestoredWindowPlacement.Fit(new(-2100,-200,-600,900),new(-1920,0,0,1040),24)==new PixelRect(-1920,24,-420,1016),"secondary monitor negative origin and scaled margin respected");
Check(RestoredWindowPlacement.Fit(new(0,0,900,600),new(0,0,0,0),16)==new PixelRect(0,0,900,600),"invalid work area leaves window unchanged");
Check(RestoredWindowPlacement.Fit(new(-12,-20,988,580),new(0,0,640,400),16)==new PixelRect(16,16,624,384),"very small work area remains fully reachable");
Check(RestoredWindowPlacement.Fit(new(120,90,1020,690),new(0,0,1920,1040),16)==new PixelRect(120,90,1020,690),"restoring normal fit preserves size");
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
var shortcutsTree=new List<Shortcut>{new(){Title="First",Url="https://first.example/"},new(){Title="Folder",Children=[]},new(){Title="Last",Url="https://last.example/"}};
var firstShortcut=shortcutsTree[0];var shortcutFolder=shortcutsTree[1];var lastShortcut=shortcutsTree[2];
Check(ShortcutTree.Move(shortcutsTree,lastShortcut,firstShortcut,ShortcutDrop.Before)&&shortcutsTree.SequenceEqual(new[]{lastShortcut,firstShortcut,shortcutFolder}),"drag shortcut before another reorders without replacing it");
Check(ShortcutTree.Move(shortcutsTree,firstShortcut,shortcutFolder,ShortcutDrop.Inside)&&shortcutFolder.Children!.Single()==firstShortcut&&shortcutsTree.Count==2,"drag shortcut onto folder preserves item");
Check(!ShortcutTree.Move(shortcutsTree,shortcutFolder,firstShortcut,ShortcutDrop.Before)&&!ShortcutTree.Move(shortcutsTree,shortcutFolder,shortcutFolder,ShortcutDrop.Inside),"reject nested or self-containing folders");
Check(!ShortcutTree.Move(shortcutsTree,new Shortcut(),shortcutFolder,ShortcutDrop.Inside),"reject external drag payloads");
Check(ShortcutTree.Move(shortcutsTree,lastShortcut,firstShortcut,ShortcutDrop.After)&&shortcutFolder.Children!.SequenceEqual(new[]{firstShortcut,lastShortcut}),"reorder folder contents");
Check(ShortcutTree.Move(shortcutsTree,firstShortcut,null,ShortcutDrop.End)&&shortcutsTree.Last()==firstShortcut,"drag child back to root");
Check(ShortcutTree.Sites(shortcutsTree).SequenceEqual(new[]{lastShortcut,firstShortcut}),"find bookmark URLs inside folders too");
var treeState=new BrowserState{Bookmarks=shortcutsTree};treeState.Normalize();
var treeRestored=JsonSerializer.Deserialize<BrowserState>(JsonSerializer.Serialize(treeState))!;treeRestored.Normalize();
Check(treeRestored.Bookmarks[0].Children!.Single().Url=="https://last.example/"&&treeRestored.Bookmarks[1].Url=="https://first.example/","bookmark folders and drag order persist through session round trip");
var v=new Version(0,1,4);
string Hash=new string('a',64);
object Asset(Version ver,string? url=null,string? hash=null,string? name=null,long size=123)=>new {name=name??UpdateCatalog.AssetName(ver),state="uploaded",browser_download_url=url??UpdateCatalog.DownloadUrl(ver),size,digest=hash??"sha256:"+Hash};
object Release(Version ver,bool draft=false,object? asset=null)=>new {tag_name="v"+ver.ToString(3),draft,prerelease=true,body="Release notes",assets=new[]{asset??Asset(ver)}};
string Releases(params object[] releases)=>JsonSerializer.Serialize(releases);
var newest=new Version(0,1,6);
Check(UpdateCatalog.Select(Releases(Release(v),Release(newest),Release(new Version(0,1,5))),v)?.Version==newest,"choose newest compatible release");
Check(UpdateCatalog.Select(Releases(Release(v),Release(new Version(0,1,3))),v)==null,"no reinstall or downgrade");
Check(UpdateCatalog.Select(Releases(Release(newest,true)),v)==null,"reject drafts");
Check(UpdateCatalog.Select(Releases(Release(newest,asset:Asset(newest,url:"https://evil.example/setup.exe"))),v)==null,"reject foreign asset URL");
Check(UpdateCatalog.Select(Releases(Release(newest,asset:Asset(newest,hash:"sha256:bad"))),v)==null,"reject missing or invalid digest");
Check(UpdateCatalog.Select(Releases(Release(newest,asset:Asset(newest,name:"Ash.zip"))),v)==null,"reject portable archive as updater");
Check(UpdateCatalog.Select(Releases(Release(newest,asset:Asset(newest,size:600L*1024*1024))),v)==null,"reject oversized asset");
Check(UpdateCatalog.IsAssetRedirect(new Uri("https://release-assets.githubusercontent.com/a"))&&!UpdateCatalog.IsAssetRedirect(new Uri("https://github.com.evil.example/a"))&&!UpdateCatalog.IsAssetRedirect(new Uri("http://release-assets.githubusercontent.com/a")),"allow only HTTPS GitHub asset redirect");
var sandbox=Path.Combine(Path.GetTempPath(),"ash-setup-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(sandbox);
try {
  var body=System.Text.Encoding.UTF8.GetBytes("test installer contents");
  var file=Path.Combine(sandbox,"test.exe");File.WriteAllBytes(file,body);
  var candidate=new UpdateRelease(newest,UpdateCatalog.AssetName(newest),new Uri(UpdateCatalog.DownloadUrl(newest)),body.Length,Convert.ToHexString(SHA256.HashData(body)),"");
  Check(await UpdateCatalog.VerifyFile(file,candidate),"verify exact digest and length");
  body[0]^=1;File.WriteAllBytes(file,body);Check(!await UpdateCatalog.VerifyFile(file,candidate),"reject same-size tampered update");
  MemoryStream Zip(params string[] names){var ms=new MemoryStream();using(var z=new ZipArchive(ms,ZipArchiveMode.Create,true)){foreach(var name in names){using var stream=z.CreateEntry(name).Open();stream.WriteByte(1);}}ms.Position=0;return ms;}
  var stage=Path.Combine(sandbox,"stage");Directory.CreateDirectory(stage);
  using(var z=Zip("Ash.exe","Ash.dll","Ash-Uninstall.exe","WebView2Loader.dll","runtime/data.txt"))InstallerFiles.Extract(z,stage);
  Check(InstallerFiles.OwnsDirectory(stage)&&File.Exists(Path.Combine(stage,"runtime","data.txt")),"extract full package and create install ownership marker");
  Check(!InstallerFiles.OwnsDirectory(sandbox),"unrecognized folder never owned");
  bool Reject(string label,params string[] entries){var sub=Path.Combine(sandbox,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(sub);try{using var z=Zip(entries);InstallerFiles.Extract(z,sub);return false;}catch(IOException){return !InstallerFiles.OwnsDirectory(sub);}}
  Check(Reject("traversal","../escaped.txt")&&!File.Exists(Path.Combine(sandbox,"escaped.txt")),"reject path traversal");
  Check(Reject("absolute","/absolute.txt"),"reject absolute archive path");
  Check(Reject("alternate stream","Ash.exe:other"),"reject alternate data stream");
  Check(Reject("duplicate","Ash.exe","ash.exe"),"reject case-colliding filename");
  Check(Reject("missing","Ash.exe"),"reject incomplete package");
  Check(Reject("marker",InstallerFiles.Marker),"reject embedded ownership marker");
}finally{Directory.Delete(sandbox,true);}
Check(AppearanceCatalog.GroupColor("",0)=="#b0a0ff"&&AppearanceCatalog.GroupColor("",1)=="#6ab8a3"&&AppearanceCatalog.GroupColor("",2)=="#a77942","legacy V9 group palette");
Check(AppearanceCatalog.WorkspaceColor(null)=="#61538b"&&AppearanceCatalog.NormalizeIcon(null,true)=="briefcase","legacy workspace icon and color");
Check(AppearanceCatalog.NormalizeColor("#D495A0",false)=="#d495a0"&&AppearanceCatalog.NormalizeIcon("palette",false)=="palette","custom palette and icon normalized");
Check(AppearanceCatalog.NormalizeColor("bad",false)==""&&AppearanceCatalog.NormalizeIcon("bad",false)=="dot","invalid group appearance safely reset");
Check(MenuPointerGeometry.TipX(110,224)==110&&MenuPointerGeometry.TipX(-10,224)==18&&MenuPointerGeometry.TipX(250,224)==206,"pointer tracks anchor and avoids rounded corners");
Check(MenuPointerGeometry.IsAbove(160,100)&&!MenuPointerGeometry.IsAbove(-10,100),"pointer flips when popup moves around target");
TabPreviewPlacementChecks.Run(Check);
int moveAttempts=0, waits=0;
InstallMoveRetry.Run(()=>{moveAttempts++;if(moveAttempts<4)throw new IOException("sharing violation",unchecked((int)0x80070020));},()=>true,_=>waits++,maxAttempts:5,delay:()=>{});
Check(moveAttempts==4&&waits==3,"retry temporary Windows sharing violations");
int deniedAttempts=0;
InstallMoveRetry.Run(()=>{if(++deniedAttempts==1)throw new UnauthorizedAccessException("temporarily denied");},()=>true,maxAttempts:2,delay:()=>{});
Check(deniedAttempts==2,"retry temporary directory access denial");
int permanentAttempts=0;bool permanentFailed=false;
try{InstallMoveRetry.Run(()=>{permanentAttempts++;throw new IOException("path not found",unchecked((int)0x80070003));},()=>true,maxAttempts:5,delay:()=>{});}catch(IOException){permanentFailed=true;}
Check(permanentFailed&&permanentAttempts==1,"do not retry non-lock errors");
int exhaustedAttempts=0;bool exhausted=false;
try{InstallMoveRetry.Run(()=>{exhaustedAttempts++;throw new IOException("locked",unchecked((int)0x80070021));},()=>true,maxAttempts:3,delay:()=>{});}catch(IOException e){exhausted=e.Message.Contains("retry setup");}
Check(exhausted&&exhaustedAttempts==3,"bounded lock wait with actionable error");
int alteredAttempts=0;bool altered=false;
try{InstallMoveRetry.Run(()=>{alteredAttempts++;throw new IOException("shared",unchecked((int)0x80070020));},()=>false,maxAttempts:5,delay:()=>{});}catch(IOException){altered=true;}
Check(altered&&alteredAttempts==1,"never retry if source/destination changed");
var moveRoot=Path.Combine(Path.GetTempPath(),"ash-move-test-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(moveRoot);try{var source=Path.Combine(moveRoot,"old");var destination=Path.Combine(moveRoot,"backup");Directory.CreateDirectory(source);File.WriteAllText(Path.Combine(source,"test.txt"),"old");InstallMoveRetry.DirectoryMove(source,destination);Check(!Directory.Exists(source)&&File.ReadAllText(Path.Combine(destination,"test.txt"))=="old","directory move preserves file contents");}finally{Directory.Delete(moveRoot,true);}
var dir=Path.Combine(Path.GetTempPath(),"ash-state-test-"+Guid.NewGuid().ToString("N"));
try{
 var storage=new StateStore(dir);var state=storage.Load();Check(state.Workspaces.Count==1&&state.Workspaces[0].Tabs.Count==1,"new session");
 var work=state.Workspaces[0]; var tab=work.Tabs[0]; tab.Url="https://example.org/";tab.Title="Example";
 var group=new TabGroup{Name="Research",Collapsed=true,Color="#6ab8a3",Icon="search"};work.Groups.Add(group);tab.GroupId=group.Id;
 var second=new Workspace{Name="Work",Color="#d495a0",Icon="palette"};state.Workspaces.Add(second);state.Normalize();state.ActiveWorkspace=second.Id;state.SidebarOpen=true;
 state.Shortcuts.Add(new(){Title="My folder",Children=[new(){Title="Example",Url="https://example.org/"}]});state.Bookmarks.Add(new(){Title="Example",Url="https://example.org/"});
 storage.Save(state);var loaded=storage.Load();Check(loaded.ActiveWorkspace==second.Id&&loaded.SidebarOpen,"workspace and sidebar restored");
 Check(loaded.Workspaces[0].Tabs[0].Url==tab.Url&&loaded.Workspaces[0].Tabs[0].GroupId==group.Id&&loaded.Workspaces[0].Groups[0].Collapsed,"tab, group and collapse restored");
 Check(loaded.Workspaces[0].Groups[0].Color=="#6ab8a3"&&loaded.Workspaces[0].Groups[0].Icon=="search"&&loaded.Workspaces[1].Color=="#d495a0"&&loaded.Workspaces[1].Icon=="palette","group and workspace appearance persists");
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
 // An interrupted flushed snapshot can be recovered if the primary is unavailable.
 var crashDir=Path.Combine(dir,"crash-journal");Directory.CreateDirectory(crashDir);
 var crash=new StateStore(crashDir);var prior=crash.Load();prior.Workspaces[0].Name="Before crash";crash.Save(prior);
 prior.Workspaces[0].Name="Last committed";crash.Save(prior);
 var older=Path.Combine(crashDir,"session.json.tmp-"+Guid.NewGuid().ToString("N"));
 var freshTemp=Path.Combine(crashDir,"session.json.tmp-"+Guid.NewGuid().ToString("N"));
 var broken=Path.Combine(crashDir,"session.json.tmp-"+Guid.NewGuid().ToString("N"));
 var ignored=Path.Combine(crashDir,"session.json.tmp-not-ash");
 prior.Workspaces[0].Name="Old orphan";File.WriteAllText(older,JsonSerializer.Serialize(prior));File.SetLastWriteTimeUtc(older,DateTime.UtcNow.AddDays(-3));
 prior.Workspaces[0].Name="Flushed snapshot";prior.SleepInactiveTabs=true;File.WriteAllText(freshTemp,JsonSerializer.Serialize(prior));File.SetLastWriteTimeUtc(freshTemp,DateTime.UtcNow.AddSeconds(1));
 File.WriteAllText(broken,"{truncated");File.SetLastWriteTimeUtc(broken,DateTime.UtcNow.AddSeconds(2));
 File.WriteAllText(ignored,JsonSerializer.Serialize(prior));File.SetLastWriteTimeUtc(ignored,DateTime.UtcNow.AddSeconds(3));
 Check(crash.Load().Workspaces[0].Name=="Last committed"&&!crash.RecoveredFromInterruptedSave,"valid primary always wins over unfinished save");
 File.WriteAllText(crash.PathName,"{broken");
 var afterCrash=crash.Load();
 Check(afterCrash.Workspaces[0].Name=="Flushed snapshot"&&afterCrash.SleepInactiveTabs&&crash.RecoveredFromInterruptedSave,"recover freshTemp complete Ash snapshot and sleeping preference");
 Check(File.Exists(freshTemp)&&File.ReadAllText(crash.PathName)=="{broken","preserve orphan and damaged primary until successful save");
 var crashBackup=File.ReadAllText(crash.BackupPath);crash.Save(afterCrash);
 Check(!File.Exists(freshTemp)&&File.Exists(broken)&&File.Exists(ignored)&&File.Exists(older),"retire only recovered snapshot after durable commit");
 Check(File.ReadAllText(crash.BackupPath)==crashBackup&&crash.Load().SleepInactiveTabs,"recovery keeps backup and persisted performance preference");
 File.Delete(crash.PathName);
 Check(crash.Load().Workspaces[0].Name=="Before crash"&&crash.RecoveredFromBackup,"stale orphan and truncated temp do not supersede valid backup");
 Check(!new BrowserState().SleepInactiveTabs,"existing and fresh profiles default to live tabs");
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
// Browser appearance is separate from Spaces' existing customization and JSON keys.
var legacy=System.Text.Json.JsonSerializer.Deserialize<BrowserState>("{}")!;legacy.Normalize();
Check(legacy.Appearance.Theme=="Dark"&&!legacy.Appearance.GlassEnabled&&legacy.Appearance.Tint=="#b0a0ff"&&legacy.Appearance.Wallpaper=="","legacy session gets approved V9 dark defaults");
var custom=new BrowserAppearance{Theme="Glass",Tint="#AABBCC",Wallpaper=Guid.NewGuid().ToString("N")+".png"};custom.Normalize();
Check(custom.Theme=="Dark"&&custom.GlassEnabled&&custom.Tint=="#aabbcc"&&BrowserAppearance.ValidWallpaper(custom.Wallpaper),"valid appearance normalized");
var draft=custom.Copy();draft.Theme="Light";Check(custom.Theme=="Dark"&&custom.GlassEnabled&&draft.Theme=="Light"&&draft.GlassEnabled,"Cancel can discard detached appearance changes");
foreach(var invalid in new[]{"../../profile.png","https://example.com/p.png","C:/secret.png","wallpaper.png","../"+Guid.NewGuid().ToString("N")+".png"})Check(!BrowserAppearance.ValidWallpaper(invalid),"reject non-managed wallpaper name "+invalid);
var bad=new BrowserAppearance{Theme="Sepia",Tint="red",Wallpaper="../test.png"};bad.Normalize();
Check(bad.Theme=="Dark"&&bad.Tint=="#b0a0ff"&&bad.Wallpaper=="","invalid appearance resets safely");
Check(!BrowserAppearance.ValidTint("#ABC")&&!BrowserAppearance.ValidTint("#ff0000ff")&&!BrowserAppearance.ValidTint("#abgh00")&&BrowserAppearance.ValidTint("#123ABC"),"hex tint validation");
var appearanceDir=Path.Combine(Path.GetTempPath(),"ash-appearance-"+Guid.NewGuid().ToString("N"));
try{
 var appearanceStore=new StateStore(appearanceDir);var browser=appearanceStore.Load();browser.Appearance=custom;browser.Workspaces[0].Name="Studio";appearanceStore.Save(browser);var loadedAppearance=appearanceStore.Load();
 Check(loadedAppearance.Appearance.Theme=="Dark"&&loadedAppearance.Appearance.GlassEnabled&&loadedAppearance.Appearance.Tint=="#aabbcc"&&loadedAppearance.Appearance.Wallpaper==custom.Wallpaper&&loadedAppearance.Workspaces[0].Name=="Studio","appearance persists with existing space data");
}finally{Directory.Delete(appearanceDir,true);}
Check(BrowserPalette.Color("#212328",new())=="#202020"&&BrowserPalette.Color("#232730",new())=="#202020","required dark base exactly #202020");
Check(BrowserPalette.Color("#212328",new(){Theme="Light"})=="#f5f5f5"&&BrowserPalette.Color("#232730",new(){Theme="Light"})=="#f5f5f5","required light base exactly #f5f5f5");
Check(BrowserPalette.Color("#212328",new(){Theme="Light",GlassEnabled=true})=="#f5f5f5"&&BrowserPalette.Color("#212328",new(){Theme="Dark",GlassEnabled=true})=="#202020","glass is independent of base color");
var lightGlass=new BrowserAppearance{Theme="Light",GlassEnabled=true};lightGlass.Normalize();Check(lightGlass.Theme=="Light"&&lightGlass.GlassEnabled,"Light + Glass stays selected");
var copied=lightGlass.Copy();copied.GlassEnabled=false;Check(lightGlass.GlassEnabled&&!copied.GlassEnabled&&copied.Theme=="Light","material switch is independent and cancel-safe");
Check(BrowserPalette.Color("#393646",new(){Tint="#ff0000"})!=BrowserPalette.Color("#393646",new(){Tint="#00ff00"}),"changing tint recolors active treatments");
foreach(var mode in new[]{"Dark","Light"})foreach(bool glass in new[]{false,true}){
 foreach(var tintHex in AppearanceCatalog.Colors.Select(c=>c.Color).Concat(new[]{"#000000","#ffffff"})){
  var pref=new BrowserAppearance{Theme=mode,GlassEnabled=glass,Tint=tintHex};var accent=BrowserPalette.Color("#b0a0ff",pref);
  if(BrowserPalette.Contrast(accent,mode=="Light"?"#f5f5f5":"#202020")<4.5)throw new Exception("Unreadable accent: "+mode+" "+tintHex);
 }
}
Check(true,"all preset and extreme custom tints preserve contrast in both materials");
// Space locking and lazy startup semantics.
Check(SpacePin.Valid("0074")&&!SpacePin.Valid("123")&&!SpacePin.Valid("12a4")&&!SpacePin.Valid("１２３４"),"PIN accepts exactly four ASCII digits, preserves leading zero");
var pin=SpacePin.Create("0074");var secondPin=SpacePin.Create("0074");
Check(pin.Verify("0074")&&!pin.Verify("0075")&&!pin.Verify(null),"salted PIN correct/wrong verification");
Check(pin.Salt!=secondPin.Salt&&pin.Hash!=secondPin.Hash&&!JsonSerializer.Serialize(pin).Contains("\"0074\""),"unique salts, no raw PIN stored");
Check(!new SpacePin{Salt="broken",Hash="broken"}.Verify("0074"),"malformed PIN fails closed");
var attempts=new PinAttempts();var now=DateTimeOffset.UtcNow;
Check(!attempts.Try(pin,"1111",now)&&!attempts.Try(pin,"2222",now)&&!attempts.Try(pin,"3333",now),"failed PIN attempts rate limited");
Check(attempts.Remaining(now).TotalSeconds==30&&!attempts.Try(pin,"0074",now),"correct PIN cannot bypass cooldown");
Check(attempts.Try(pin,"0074",now.AddSeconds(31))&&attempts.Remaining(now.AddSeconds(31))==TimeSpan.Zero,"unlock succeeds after cooldown");
var features=new BrowserState();features.Normalize();var personal=features.Workspaces[0];
var protectedSpace=new Workspace{Name="Protected",Pin=pin,Tabs=[new(){Url="https://example.net/",Pinned=true,AutoStart=true},new(){Url="https://example.com/",Pinned=false,AutoStart=true},new(){Url="https://example.org/",Pinned=true,AutoStart=false}]};features.Workspaces.Add(protectedSpace);features.Normalize();
Check(!protectedSpace.Tabs[1].AutoStart,"unpinned tabs cannot auto-start");
Check(!SpaceLaunch.AutoTabs(protectedSpace,false).Any()&&SpaceLaunch.AutoTabs(protectedSpace,true).Single()==protectedSpace.Tabs[0],"only auto-start pins of opened unlocked Space are eligible");
Check(!SpaceLaunch.AutoTabs(personal,true).Any(),"inactive Space pins cannot join another Space's launch plan");
BrowsingHistory.Record(features.History,personal.Id,"https://example.org/","Public",now,false);
BrowsingHistory.Record(features.History,personal.Id,"https://example.org/","Updated",now.AddSeconds(1),false);
BrowsingHistory.Record(features.History,protectedSpace.Id,"https://example.net/","Protected tab",now.AddSeconds(2),false);
BrowsingHistory.Record(features.History,personal.Id,"https://private.example/","Private",now.AddSeconds(3),true);
BrowsingHistory.Record(features.History,personal.Id,"file:///secret","Bad",now.AddSeconds(3),false);
Check(features.History.Count==2&&features.History[1].Title=="Updated","normal history deduplicates immediate repeats and excludes private and nonweb");
Check(BrowsingHistory.Visible(features,personal.Id,true).Single().SpaceId==personal.Id,"locked Space visits hidden from other spaces");
Check(BrowsingHistory.Visible(features,protectedSpace.Id,false).Single().SpaceId==personal.Id,"locked active Space does not reveal visits before PIN");
Check(BrowsingHistory.Visible(features,protectedSpace.Id,true).Count()==2,"unlock makes protected history available");
BrowsingHistory.UpdateTitle(features.History,protectedSpace.Id,"https://example.net/","Actual page title");
Check(features.History[0].Title=="Actual page title","history follows final title");
var historyLimit=new List<Visit>();for(int i=0;i<BrowsingHistory.Limit+5;i++)BrowsingHistory.Record(historyLimit,personal.Id,$"https://example.org/{i}","Visit",now.AddSeconds(i),false);
Check(historyLimit.Count==BrowsingHistory.Limit&&historyLimit[0].Url.EndsWith((BrowsingHistory.Limit+4).ToString()),"history is bounded, newest first");
var featureDir=Path.Combine(Path.GetTempPath(),"ash-features-"+Guid.NewGuid().ToString("N"));
try{
 var featureStore=new StateStore(featureDir);features.PasswordSavingEnabled=false;features.ActiveWorkspace=personal.Id;featureStore.Save(features);
 var back=featureStore.Load();var locked=back.Workspaces.Single(w=>w.Name=="Protected");
 Check(locked.Pin!=null&&locked.Pin.Verify("0074")&&locked.Tabs[0].Pinned&&locked.Tabs[0].AutoStart&&back.History.Count==2&&!back.PasswordSavingEnabled,"PIN, pins, visits and password preference round trip");
 Check(!File.ReadAllText(featureStore.PathName).Contains("private.example"),"private visit never persisted");
}finally{Directory.Delete(featureDir,true);}
// Dedicated pinned-tile art should never trade a sharp regular favicon for smaller art.
Check(SiteIconDiscovery.PinnedDisplaySize(16,16,36,1)==16,"pin does not magnify 16px favicon");
Check(SiteIconDiscovery.PinnedDisplaySize(16,16,36,2)==8,"pin does not magnify bitmap at 200 percent scaling");
Check(SiteIconDiscovery.PinnedDisplaySize(48,48,36,1.5)==32,"pin caps physical pixels at fractional DPI");
Check(SiteIconDiscovery.PinnedDisplaySize(96,96,36,2)==36,"sharp pin retains designed large size");
Check(SiteIconDiscovery.PinnedDisplaySize(128,128,24,2)==24,"small pin keeps designed icon size");
Check(SiteIconDiscovery.NeedsPinnedUpgrade(64,64)&&!SiteIconDiscovery.NeedsPinnedUpgrade(96,96),"dedicated pin resolution target");
Check(SiteIconDiscovery.PinnedRasterScore(256)<SiteIconDiscovery.PinnedRasterScore(64),"large ICO frame beats 64px for pins");
Check(SiteIconDiscovery.PinnedRasterScore(128)<SiteIconDiscovery.PinnedRasterScore(192),"prefer 128px among high-resolution frames");
Check(SiteIconDiscovery.PreferPinned(128,128,16,16)&&!SiteIconDiscovery.PreferPinned(16,16,64,64)&&!SiteIconDiscovery.PreferPinned(64,64,64,64),"prefer dedicated pinned artwork only if sharper");
var pinPage=new Uri("https://example.test/");
const string pinHtml="<link rel='icon' sizes='16x16' href='/small.ico'><link rel='apple-touch-icon' sizes='180x180' href='/touch.png'><link rel='icon' sizes='64x64' href='/tab.png'>";
Check(SiteIconDiscovery.Candidates(pinHtml,pinPage,true,true).First().AbsolutePath=="/touch.png","pinned icon discovery favors large site-provided touch art");
Check(SiteIconDiscovery.Candidates(pinHtml,pinPage,true).First().AbsolutePath=="/tab.png","ordinary tab favicon ranking stays unchanged");
Check(SiteIconDiscovery.Candidates("<link rel='apple-touch-icon' sizes='180x180' href='/touch.png'><link rel='icon' sizes='128x128' media='(prefers-color-scheme:dark)' href='/dark.png'>",pinPage,true,true).First().AbsolutePath=="/dark.png","pinned theme-specific sharp asset wins");
Check(SiteIconDiscovery.Candidates("<link rel='icon' sizes='64x64' href='/standard.png'><link rel='icon' sizes='256x256' href='/large.png'>",pinPage,true,true).First().AbsolutePath=="/large.png","pinned large raster beats smaller tab bitmap");
Check(SiteIconDiscovery.SameLandingHost(pinPage,new Uri("https://www.example.test/"))&&!SiteIconDiscovery.SameLandingHost(pinPage,new Uri("https://login.example.net/")),"pin discovery avoids unrelated redirected landing artwork");
// Site-declared themed favicon selection, rejecting inert/invalid and unsupported SVG links.
var baseSite=new Uri("https://example.test/sub/page");
var iconsHtml="""<head><link rel="icon" href="/generic.ico"><link rel="icon" media="(prefers-color-scheme: dark)" href="/dark.png"><link rel="icon" media="(prefers-color-scheme: light)" href="/light.png"></head>""";
Check(SiteIconDiscovery.Candidates(iconsHtml,baseSite,true).First().AbsolutePath=="/dark.png","dark favicon variant preferred");
Check(SiteIconDiscovery.Candidates(iconsHtml,baseSite,false).First().AbsolutePath=="/light.png","light favicon variant preferred");
Check(SiteIconDiscovery.Candidates("<link rel=icon href=/icon.ico>",baseSite,false).Single().AbsolutePath=="/icon.ico","generic unquoted icon parsed");
Check(SiteIconDiscovery.Candidates("<head><base href='/assets/'><link rel='icon' href='a.png?x=1&amp;y=2#tag'></head>",baseSite,true).Single().AbsoluteUri=="https://example.test/assets/a.png?x=1&y=2","relative escaped URL and fragment handling");
Check(SiteIconDiscovery.Candidates("<head><!-- <link rel='icon' href='/comment.ico'> --><script>let s='<link rel=icon href=/script.ico>';</script><link rel=icon href=/real.ico></head>",baseSite,true).Single().AbsolutePath=="/real.ico","ignore script/comment masquerading as icon");
Check(!SiteIconDiscovery.Candidates("<link rel=icon href='file:///secrets'><link rel=icon href='https://user:pass@example.test/a.ico'><link rel=icon type='image/svg+xml' href='/vector.svg'>",baseSite,false).Any(),"unsafe scheme, credentials and unsupported SVG rejected by anonymous fetcher");
Check(SiteIconDiscovery.Candidates("<link rel=icon href=/a.ico><link rel='shortcut icon' href=/a.ico>",baseSite,true).Count==1,"duplicate icon candidates coalesced");
FaviconQualityChecks.Run(Check);
// Compact UI refinements: natural menu height and subtle default new-tab tint.
Check(MenuPointerGeometry.FitHeight(806,18)==782,"normal-height anchored menu is no longer capped at 440");
Check(MenuPointerGeometry.FitHeight(360,18)==336,"short viewport caps menu so responsive scrolling can engage");
Check(MenuPointerGeometry.PreferAbove(true,806,12,18)&&!MenuPointerGeometry.PreferAbove(false,22,600,12),"menu stays on preferred side when space permits");
Check(!MenuPointerGeometry.PreferAbove(true,32,400,12)&&MenuPointerGeometry.PreferAbove(false,400,32,12),"menu uses other side if preferred side has no usable room");
var darkGradient=BrowserPalette.NewTabGradient(new BrowserAppearance{Theme="Dark",Tint="#b0a0ff"});
var lightGradient=BrowserPalette.NewTabGradient(new BrowserAppearance{Theme="Light",Tint="#b0a0ff"});
Check(darkGradient.Start=="#202020"&&darkGradient.End==BrowserPalette.Mix("#202020","#b0a0ff",.18),"dark default new-tab gradient shows a restrained tint");
Check(lightGradient.Start=="#f5f5f5"&&lightGradient.End==BrowserPalette.Mix("#f5f5f5","#b0a0ff",.13),"light default new-tab gradient shows a restrained tint");
Check(darkGradient.Middle==BrowserPalette.Mix("#202020","#b0a0ff",.065)&&lightGradient.Middle==BrowserPalette.Mix("#f5f5f5","#b0a0ff",.065),"gradient tint is visible across the middle, not only at the far corner");
Check(new[]{"#ffffff","#000000","#ff0000","#00ffff","#b0a0ff"}.All(t=>{
    var d=BrowserPalette.NewTabGradient(new BrowserAppearance{Theme="Dark",Tint=t});
    var l=BrowserPalette.NewTabGradient(new BrowserAppearance{Theme="Light",Tint=t});
    return BrowserPalette.Contrast(d.End,"#efefef")>=4.5&&BrowserPalette.Contrast(l.End,"#202020")>=4.5;
}),"default gradient maintains greeting contrast even for strong user tints");
Check(BrowserPalette.NewTabGradient(new BrowserAppearance{Tint="#ff0000"}).End!=darkGradient.End&&BrowserPalette.NewTabGradient(new BrowserAppearance{GlassEnabled=true}).End==darkGradient.End,"gradient follows tint independently of glass");
Check(new[]{"","0","00","007"}.All(x=>!SpacePin.Valid(x))&&SpacePin.Valid("0074"),"PIN completion only on fourth valid digit");
// Bento uses exact four-by-four occupancy with overflow sheets, preserving every pinned tab.
var pins=new[]{new BrowserTab{Pinned=true},new BrowserTab{Pinned=true,PinWidth=1,PinHeight=1},new BrowserTab{Pinned=true,PinWidth=1,PinHeight=2},new BrowserTab{Pinned=true,PinWidth=2,PinHeight=3},new BrowserTab{Pinned=true,PinWidth=2,PinHeight=3},new BrowserTab{Pinned=false}};
var packed=PinnedTabLayout.Pack(pins);
Check(packed.Count==5&&packed[0] is {Page:0,Column:0,Row:0,Width:2,Height:2},"legacy and new pinned tabs default to 2x2");
Check(packed[1] is {Page:0,Column:2,Row:0,Width:1,Height:1}&&packed[2] is {Page:0,Column:3,Row:0,Width:1,Height:2},"mixed bento dimensions occupy available cells");
var occupied=new HashSet<(int Page,int Col,int Row)>();
foreach(var tile in packed)for(int col=tile.Column;col<tile.Column+tile.Width;col++)for(int row=tile.Row;row<tile.Row+tile.Height;row++)
 if(col>=4||row>=4||!occupied.Add((tile.Page,col,row)))throw new Exception("Pinned bento overlap or overflow");
Check(packed.Any(p=>p.Page>0),"4x4 grid overflow creates another accessible sheet without overlap");
Check(PinnedTabLayout.Normalize(3,4)==(2,2)&&PinnedTabLayout.Normalize(2,3)==(2,3),"invalid serialized pin sizes normalize");
var organized=new Workspace{Tabs=[..pins],Groups=[new TabGroup{Collapsed=true}]};organized.ActiveTab=pins[0].Id;
Check(TabOrganization.Move(organized,pins[0],true,null,pins[2],true)&&organized.Tabs.IndexOf(pins[0])==organized.Tabs.IndexOf(pins[2])+1&&organized.ActiveTab==pins[0].Id,"pinned drag reorders without changing active identity");
var g1=organized.Groups[0];Check(TabOrganization.Move(organized,pins[0],false,g1.Id)&&!pins[0].Pinned&&!pins[0].AutoStart&&pins[0].GroupId==g1.Id&&!g1.Collapsed,"drop pinned tab into collapsed group opens group and removes auto-start");
Check(TabOrganization.Move(organized,pins[0],false,null,pins[5])&&pins[0].GroupId==null&&organized.Tabs.IndexOf(pins[0])<organized.Tabs.IndexOf(pins[5]),"drop into ungrouped rows reorders and ungroups");
Check(TabOrganization.Move(organized,pins[0],true,null)&&pins[0].AutoStart&&pins[0].Pinned&&!TabOrganization.Move(organized,pins[0],false,Guid.NewGuid()),"pin from ungrouped and reject unknown group");
Check(!TabOrganization.Move(organized,new BrowserTab(),true,null)&&!TabOrganization.Move(organized,pins[0],true,null,pins[0]),"drag cannot move external tab or onto itself");
var layoutState=new BrowserState{Workspaces=[organized]};pins[0].PinHeight=3;pins[0].PinWidth=2;
var roundTrip=JsonSerializer.Deserialize<BrowserState>(JsonSerializer.Serialize(layoutState))!;roundTrip.Normalize();
Check(roundTrip.Workspaces[0].Tabs.Single(t=>t.Id==pins[0].Id) is {PinWidth:2,PinHeight:3},"pinned dimensions survive persisted session");
// Download history is ordered, bounded in the dropdown only, and filtered by Space access.
var ds=new BrowserState();ds.Normalize();var visibleSpace=ds.Workspaces[0];
var secretSpace=new Workspace{Name="Locked",Pin=SpacePin.Create("1234")};ds.Workspaces.Add(secretSpace);
var nowDownload=DateTimeOffset.UtcNow;
for(int i=0;i<7;i++)ds.DownloadHistory.Add(new(){SpaceId=visibleSpace.Id,Started=nowDownload.AddSeconds(i),FileName=$"{i}.txt",Phase=DownloadPhase.Completed});
ds.DownloadHistory.Add(new(){SpaceId=secretSpace.Id,Started=nowDownload.AddHours(1),FileName="secret.txt",Phase=DownloadPhase.Downloading});
var downloadVisible=DownloadHistory.Visible(ds,visibleSpace.Id,true).ToList();
Check(downloadVisible.Count==7&&DownloadHistory.Recent(downloadVisible).Select(d=>d.FileName).SequenceEqual(new[]{"6.txt","5.txt","4.txt","3.txt","2.txt"}),"download dropdown shows latest five, full history retains all");
Check(!downloadVisible.Any(d=>d.SpaceId==secretSpace.Id)&&DownloadHistory.Visible(ds,secretSpace.Id,true).Count()==8,"other locked Space downloads hidden until current Space unlock");
var privateState=new BrowserState();privateState.Normalize();Check(privateState.DownloadHistory.Count==0&&ds.DownloadHistory.Count==8,"private window starts with an isolated empty download history");
var downloadRoundTrip=JsonSerializer.Deserialize<BrowserState>(JsonSerializer.Serialize(ds))!;downloadRoundTrip.Normalize();
Check(downloadRoundTrip.DownloadHistory.Count==8&&downloadRoundTrip.DownloadHistory.Any(d=>d.SpaceId==secretSpace.Id&&d.Phase==DownloadPhase.Interrupted),"download history persists and stale native operations are not shown as running");
ExtensionManifestChecks.Run(Check);
var setupFlow=new SetupFlow(false);
Check(setupFlow.Stage==SetupStage.Ready&&setupFlow.PrimaryLabel=="Install"&&setupFlow.CanClose&&!setupFlow.ShowOpenAsh,"setup starts ready, X can close, no automatic installation");
Check(!setupFlow.ShouldOpenAsh(true)&&setupFlow.TryBegin()&&setupFlow.Busy&&!setupFlow.CanClose&&!setupFlow.TryBegin(),"explicit Install begins once; X disabled and no launch while busy");
setupFlow.Finish(false);
Check(setupFlow.PrimaryLabel=="Retry"&&setupFlow.CanClose&&!setupFlow.ShouldOpenAsh(true),"failure offers retry or X without open checkbox");
Check(setupFlow.TryBegin(),"explicit retry re-enters installation");setupFlow.Finish(true);
Check(setupFlow.PrimaryLabel=="Done"&&setupFlow.ShowOpenAsh&&setupFlow.CanClose&&!setupFlow.TryBegin(),"successful install offers Done, Open Ash and X");
Check(!setupFlow.ShouldOpenAsh(false)&&setupFlow.ShouldOpenAsh(true),"Done honors checkbox selection");
var uninstallFlow=new SetupFlow(true);
Check(uninstallFlow.PrimaryLabel=="Uninstall"&&uninstallFlow.CanClose&&uninstallFlow.TryBegin()&&!uninstallFlow.CanClose,"uninstaller still waits for explicit action");uninstallFlow.Finish(true);
Check(uninstallFlow.PrimaryLabel=="Done"&&uninstallFlow.CanClose&&!uninstallFlow.ShowOpenAsh&&!uninstallFlow.ShouldOpenAsh(true),"uninstaller never launches Ash");
Check(PinnedTabLayout.Normalize(2,1)==(2,1)&&PinnedTabLayout.Normalize(3,2)==(3,2),"horizontal bento sizes accepted");
var horizontalPins=new[]{new BrowserTab{Pinned=true,PinWidth=3,PinHeight=2},new BrowserTab{Pinned=true,PinWidth=2,PinHeight=1},new BrowserTab{Pinned=true,PinWidth=1,PinHeight=2}};
var horizontalPacked=PinnedTabLayout.Pack(horizontalPins);
Check(horizontalPacked[0] is {Width:3,Height:2,Column:0,Row:0}&&horizontalPacked[1] is {Width:2,Height:1,Row:2}&&horizontalPacked[2] is {Width:1,Height:2,Column:3,Row:0},"horizontal bento tiles pack without overlap");
var lockSpace=new Workspace();var liveTab=lockSpace.Tabs[0];lockSpace.ActiveTab=liveTab.Id;
Check(SpaceLaunch.OwnsLiveView(lockSpace,liveTab,false)&&!SpaceLaunch.CanStartView(lockSpace,liveTab,false,true)&&!SpaceLaunch.IsViewVisible(lockSpace.ActiveTab,liveTab.Id,true),"lock retains ownership but blocks new view and hides page");
Check(SpaceLaunch.CanStartView(lockSpace,liveTab,false,false)&&SpaceLaunch.IsViewVisible(lockSpace.ActiveTab,liveTab.Id,false),"unlock restores selected existing view visibility");
Check(!SpaceLaunch.OwnsLiveView(new Workspace(),liveTab,false)&&!SpaceLaunch.OwnsLiveView(lockSpace,liveTab,true),"other Space or closed window does not own retained view");
var committedDocument=new NavigationDocument();
committedDocument.Commit("https://example.org/release","Release",true);
committedDocument.Begin(1,"https://example.org/download");
committedDocument.Download(1,"https://example.org/unrelated");
Check(!committedDocument.IsAttachment(1),"unrelated download cannot label pending navigation");
committedDocument.Begin(1,"https://assets.example.org/file");
committedDocument.Download(1,"https://assets.example.org/file");
Check(committedDocument.IsAttachment(1),"redirected attachment matches the current target and navigation ID");
committedDocument.Begin(2,"https://example.org/other");
Check(!committedDocument.IsAttachment(2)&&!committedDocument.IsAttachment(1),"superseding request discards attachment marker");
Check(committedDocument.TryRetain("https://example.org/release",true,out var retainedTitle,out var retainedHttps)&&retainedTitle=="Release"&&retainedHttps,"aborted attachment preserves exact committed title and HTTPS state");
Check(!committedDocument.TryRetain("https://example.org/release",false,out _,out _),"real navigation error does not restore old HTTPS state");
Check(!committedDocument.TryRetain("https://example.org/other",true,out _,out _),"changed document URL cannot inherit old title or HTTPS");
committedDocument.SameDocument("https://example.org/release#assets","Assets");
Check(committedDocument.TryRetain("https://example.org/release#assets",true,out retainedTitle,out retainedHttps)&&retainedTitle=="Assets"&&retainedHttps,"same-document updates retain current metadata");
committedDocument.Download(2,"https://example.org/other");committedDocument.Invalidate();
Check(!committedDocument.IsAttachment(2),"new content invalidates attachment marker");
Check(!committedDocument.TryRetain("https://example.org/release#assets",true,out _,out _),"new document content or certificate failure invalidates old state");
committedDocument.Commit("http://example.org/","HTTP",true);
Check(committedDocument.TryRetain("http://example.org/",true,out _,out retainedHttps)&&!retainedHttps,"HTTP cannot inherit HTTPS");
committedDocument.SameDocument("https://another.example/","Other");
Check(!committedDocument.TryRetain("https://another.example/",true,out _,out _),"different-origin update cannot inherit previous metadata");
// Certificate callback and main-navigation completion can report different
// error statuses. Retain the actual attempted target independently of Core.Source.
var certificateDocument=new NavigationDocument();
certificateDocument.Commit("http://example.org/old","Old page",false);
certificateDocument.Begin(7,"https://untrusted.example/blocked?x=1#section");
Check(!certificateDocument.RejectCertificate(7,"https://untrusted.example/image.png"),"unrelated certificate-failed subresource cannot mark the main document");
Check(!certificateDocument.RejectCertificate(6,"https://untrusted.example/blocked?x=1"),"stale certificate callback is rejected");
Check(!certificateDocument.RejectCertificate(7,"https://untrusted.example/blocked?x=2"),"different query cannot mark the current main request");
Check(certificateDocument.RejectCertificate(7,"https://untrusted.example/blocked?x=1"),"certificate callback matches attempted URL without fragment");
Check(certificateDocument.TryCertificateFailure(7,false,out var attempted)&&attempted=="https://untrusted.example/blocked?x=1#section","canceled navigation retains the full attempted URL including fragment");
Check(!certificateDocument.TryRetain("http://example.org/old",true,out _,out _),"certificate failure cannot inherit old document metadata");
certificateDocument.Invalidate();
Check(certificateDocument.TryCertificateFailure(7,false,out _),"certificate marker survives document invalidation before completion");
certificateDocument.Begin(8,"https://other.example/new");
Check(!certificateDocument.TryCertificateFailure(7,true,out _)&&!certificateDocument.TryCertificateFailure(8,false,out _),"new navigation rejects stale completion and resets certificate marker");
Check(certificateDocument.TryCertificateFailure(8,true,out attempted)&&attempted=="https://other.example/new","certificate-specific completion status retains current target without callback");
certificateDocument.RejectCertificate(8,"https://other.example/new");
certificateDocument.Begin(8,"https://redirect.example/final");
Check(!certificateDocument.TryCertificateFailure(8,false,out _)&&certificateDocument.TryCertificateFailure(8,true,out attempted)&&attempted=="https://redirect.example/final","redirect resets old marker and keeps final attempted HTTPS URL");
certificateDocument.Begin(9,"http://example.org/plain");
Check(!certificateDocument.TryCertificateFailure(9,true,out _)&&!certificateDocument.RejectCertificate(9,"http://example.org/plain"),"certificate error presentation cannot apply to plain HTTP");
Check(FullscreenPolicy.CanEnter(true,true,false,false,true,false),"selected foreground healthy WebView owns immersive fullscreen");
Check(!FullscreenPolicy.CanEnter(false,true,false,false,true,false)&&!FullscreenPolicy.CanEnter(true,false,false,false,true,false),"stale or background WebView cannot enter fullscreen");
Check(!FullscreenPolicy.CanEnter(true,true,true,false,true,false)&&!FullscreenPolicy.CanEnter(true,true,false,true,true,false),"locked or closing window cannot enter fullscreen");
Check(!FullscreenPolicy.CanEnter(true,true,false,false,false,false)&&!FullscreenPolicy.CanEnter(true,true,false,false,true,true),"inactive window or failed view cannot enter fullscreen");
Check(FullscreenPolicy.NeedsMaximize(false)&&!FullscreenPolicy.NeedsMaximize(true),"fullscreen from maximized uses in-place resize; restored uses one maximize");
Check(FullscreenPolicy.NeedsRestore(false,true)&&!FullscreenPolicy.NeedsRestore(true,true)&&!FullscreenPolicy.NeedsRestore(false,false),"fullscreen exit avoids redundant restore/maximize cycle");
var fsMonitor=new PixelRect(-1920,-100,0,980);var fsWork=new PixelRect(-1880,-100,0,980);
Check(MaximizePlacement.Target(fsMonitor,fsWork,true)==fsMonitor,"immersive bounds span the physical monitor");
Check(MaximizePlacement.Target(fsMonitor,fsWork,false)==fsWork,"fullscreen exit returns to exact work area including left taskbar");
Check(FullscreenPolicy.CanRefresh(true,true,false,false,true),"one-shot surface refresh accepts current selected view");
Check(!FullscreenPolicy.CanRefresh(false,true,false,false,true)&&!FullscreenPolicy.CanRefresh(true,false,false,false,true),"surface refresh rejects disposed and inactive views");
Check(!FullscreenPolicy.CanRefresh(true,true,true,false,true)&&!FullscreenPolicy.CanRefresh(true,true,false,true,true)&&!FullscreenPolicy.CanRefresh(true,true,false,false,false),"surface refresh rejects lock, close and superseded transition");
Check(MaximizePlacement.FromWorkArea(new(-1920,0,0,1080),new(-1920,0,0,1080))==new MaximizePlacement(0,0,1920,1080),"immersive monitor bounds include taskbar and respect negative origin");
var navState=new NavigationActivity();var firstNav=Guid.NewGuid();var otherNav=Guid.NewGuid();
Check(!navState.IsLoading(firstNav,false),"blank page has no navigation trace");
navState.Start(firstNav,17);Check(navState.IsLoading(firstNav,false)&&!navState.IsLoading(firstNav,true)&&!navState.IsLoading(otherNav,false),"trace tracks selected unlocked tab only");
navState.Start(firstNav,17);navState.Start(firstNav,18);Check(!navState.Complete(firstNav,17)&&navState.IsLoading(firstNav,false),"redirect or stale completion cannot clear newer navigation");
navState.Start(otherNav,5);Check(navState.Complete(firstNav,18)&&!navState.IsLoading(firstNav,false)&&navState.IsLoading(otherNav,false),"matching completion and other tabs independent");
navState.Forget(otherNav);Check(!navState.IsLoading(otherNav,false),"close or process failure clears trace");
navState.Start(firstNav,20);navState.Clear();Check(!navState.IsLoading(firstNav,false),"Space change clears old load state");
Check(Math.Abs(ToolbarTraceGeometry.Perimeter(700,40,10)-(2*(700+40-40)+20*Math.PI))<.001&&ToolbarTraceGeometry.Perimeter(0,42,12)==0,"rounded perimeter is responsive and safe");
var progressNav=new NavigationActivity();var progressTab=Guid.NewGuid();
progressNav.Start(progressTab,42);
Check(progressNav.Progress(progressTab,false) is {Milestone:NavigationMilestone.Starting,Target:.28},"initial progress is below full rim");
Check(progressNav.Advance(progressTab,42,NavigationMilestone.Content)&&progressNav.Progress(progressTab,false) is {Target:.68},"content loading advances the estimated rim");
Check(progressNav.Start(progressTab,42,true),"current redirect accepted");
Check(progressNav.Progress(progressTab,false) is {Target:.68},"redirect does not reset progress");
Check(!progressNav.Advance(progressTab,41,NavigationMilestone.Document)&&!progressNav.Advance(progressTab,42,NavigationMilestone.Starting),"stale and regressive milestones ignored");
Check(progressNav.Advance(progressTab,42,NavigationMilestone.Document)&&progressNav.Progress(progressTab,false) is {Target:.94},"document parsed approaches but cannot reach 100 percent");
Check(progressNav.Progress(progressTab,true)==null&&progressNav.Progress(progressTab,false) is {Target:.94},"lock conceals but retains in-flight progress");
progressNav.Start(progressTab,43);
Check(!progressNav.Start(progressTab,42,true),"stale redirect cannot replace current navigation");
Check(!progressNav.Complete(progressTab,42)&&progressNav.Progress(progressTab,false) is {Id:43,Target:.28},"new navigation resets progress and ignores superseded completion");
Check(progressNav.Complete(progressTab,43)&&progressNav.Progress(progressTab,false)==null,"matching completion ends progress tracking");
var rim=ToolbarTraceGeometry.Perimeter(700,40,10);
Check(ToolbarTraceGeometry.FilledLength(700,40,10,0)==0&&ToolbarTraceGeometry.FilledLength(700,40,10,1)==rim&&ToolbarTraceGeometry.FilledLength(700,40,10,.5)==rim/2,"rim fill covers zero, half and full perimeter");
Check(ToolbarTraceGeometry.FilledLength(700,40,10,-1)==0&&ToolbarTraceGeometry.FilledLength(700,40,10,double.NaN)==0&&ToolbarTraceGeometry.FilledLength(700,40,10,2)==rim,"rim fraction clamps malformed inputs");
Console.WriteLine($"{count} tests passed.");


if(args.Contains("--live-update-test"))
{
    using var updater=new UpdaterClient();using var deadline=new CancellationTokenSource(TimeSpan.FromMinutes(5));
    var release=await updater.Check(new Version(0,1,19),deadline.Token)??throw new Exception("No newer compatible public installer.");
    Console.WriteLine($"GitHub selected Ash {release.Version} / {release.AssetName} / {release.Size} bytes");
    var tmp=Path.Combine(Path.GetTempPath(),"ash-live-update-"+Guid.NewGuid().ToString("N"));
    try
    {
        var path=await updater.Download(release,tmp,new Progress<double>(_=>{}),deadline.Token);
        Check(await UpdateCatalog.VerifyFile(path,release,deadline.Token),"live GitHub release download verified; no executable launched");
    }
    finally{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}
}

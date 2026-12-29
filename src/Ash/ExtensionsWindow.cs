using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace Ash;

internal sealed class ExtensionReviewWindow:AshDialog
{
    public ExtensionReviewWindow(Window owner,ExtensionManifest manifest):base(owner,"Review extension","Install only extensions from sources you trust",540,640)
    {
        Body.Children.Add(Card(Detail($"{manifest.Name}\nVersion {manifest.Version} • Manifest V{manifest.ManifestVersion}"),12));
        Body.Children.Add(Caption("LOCAL FOLDER"));Body.Children.Add(Detail(manifest.Directory));
        Body.Children.Add(Caption("PERMISSIONS AND ACCESS"));
        Body.Children.Add(Card(Detail(manifest.PermissionSummary()),12));
        Body.Children.Add(Caption("MANIFEST DETAILS"));
        var raw=new TextBox{Text=manifest.Json,IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=140,Padding=new Thickness(8),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=B("#17191f"),Foreground=B("#efeff5"),BorderBrush=B("#42454e")};
        Body.Children.Add(raw);
        var warning=Detail("This code can run on the websites it is allowed to access, including across normal Spaces. It may read or alter pages and their text, including sensitive information. This is not a store-verified installation. Keep this folder available and unchanged. Private windows do not load extensions.");
        warning.Margin=new Thickness(0,12,0,4);Body.Children.Add(warning);
        var cancel=Button("Cancel",()=>DialogResult=false,92);cancel.IsCancel=true;cancel.IsDefault=true;
        var yes=Button("Install extension",()=>DialogResult=true,148);yes.Background=B("#393646");
        SetFooter(cancel,yes);
    }
}

internal sealed class ExtensionsWindow:AshDialog
{
    readonly CoreWebView2Profile profile;
    readonly StackPanel list=new();
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,9,0,6)};
    readonly Button install,done;
    bool busy;
    public ExtensionsWindow(Window owner,CoreWebView2Profile profile):base(owner,"Extensions","Normal browsing profile",554,585)
    {
        this.profile=profile;
        Body.Children.Add(Card(Detail("Install locally unpacked Chromium extensions. Chrome Web Store and Edge Add-ons can be browsed, but their direct one-click installation and some extension APIs are not available with Ash's WebView2 engine. Extensions run across the normal profile, not one Space; private windows are excluded."),12));
        Body.Children.Add(Caption("INSTALLED EXTENSIONS"));
        Body.Children.Add(list);status.Foreground=B("#bbbeca");Body.Children.Add(status);
        install=Button("Load unpacked",()=>_ = Choose(),143);install.Background=B("#393646");
        done=Button("Done",Close,84);SetFooter(install,done);
        Loaded+=async(_,_)=>await Run(Refresh);
        Closing+=(_,e)=>{if(busy)e.Cancel=true;};
    }
    async Task Run(Func<Task> action)
    {
        if(busy)return;
        busy=true;install.IsEnabled=false;done.IsEnabled=false;list.IsEnabled=false;
        status.Text="";
        try{await action();}
        catch(Exception ex){status.Text="Extension operation could not finish. "+ex.Message;}
        finally{busy=false;install.IsEnabled=true;done.IsEnabled=true;list.IsEnabled=true;}
    }
    async Task Refresh()
    {
        list.Children.Clear();
        var extensions=await profile.GetBrowserExtensionsAsync();
        if(extensions.Count==0){list.Children.Add(Card(Detail("No extensions installed."),12));return;}
        foreach(var extension in extensions.OrderBy(x=>x.Name,StringComparer.CurrentCultureIgnoreCase))
        {
            var row=new StackPanel();
            row.Children.Add(new TextBlock{Text=extension.Name,FontSize=13,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
            var info=Detail(extension.IsEnabled?"Enabled":"Disabled");
            info.Margin=new Thickness(0,4,0,8);row.Children.Add(info);
            var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            actions.Children.Add(Button(extension.IsEnabled?"Disable":"Enable",()=>_ = Run(async()=>{await extension.EnableAsync(!extension.IsEnabled);await Refresh();}),86));
            actions.Children.Add(Button("Remove",()=>_ = Remove(extension),86));
            row.Children.Add(actions);
            var card=Card(row,12);card.Margin=new Thickness(0,0,0,8);list.Children.Add(card);
        }
    }
    async Task Remove(CoreWebView2BrowserExtension extension)
    {
        if(busy||!ConfirmAshDialog.Ask(this,"Remove extension",$"Remove {extension.Name} from Ash's normal browsing profile? Its original local files will not be deleted.","Remove"))return;
        await Run(async()=>{await extension.RemoveAsync();await Refresh();});
    }
    async Task Choose()
    {
        if(busy)return;
        var chooser=new OpenFolderDialog{Title="Choose unpacked extension folder (contains manifest.json)",Multiselect=false};
        if(chooser.ShowDialog(this)!=true)return;
        try
        {
            var manifest=ExtensionManifest.Read(chooser.FolderName);
            if(new ExtensionReviewWindow(this,manifest).ShowDialog()!=true)return;
            // Refuse a manifest changed while the review was open. WebView2 itself
            // validates the full package and uninstalls it if its content changes.
            var reviewedAgain=ExtensionManifest.Read(chooser.FolderName);
            if(reviewedAgain.Json!=manifest.Json||reviewedAgain.Name!=manifest.Name)
                throw new IOException("The extension manifest or its localized name changed during review. Select the folder again.");
            await Run(async()=>{var extension=await profile.AddBrowserExtensionAsync(manifest.Directory);await Refresh();status.Text=$"Installed {extension.Name}. Runtime compatibility can vary by extension.";});
        }
        catch(Exception ex){status.Text="Could not review this extension. "+ex.Message;}
    }
}

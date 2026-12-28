using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Ash;

internal sealed class UpdateWindow:AshDialog
{
    readonly UpdaterClient client=new();
    readonly CancellationTokenSource cancellation=new();
    readonly TextBlock status=new(),detail=new(),notes=new();
    readonly Button action,close;
    readonly ProgressBar progress=new();
    readonly StackPanel notesPanel=new(){Visibility=Visibility.Collapsed};
    readonly Version current;
    readonly string directory;
    UpdateRelease? release;
    string? downloaded;
    bool busy,startingSetup,closeWhenReady;
    public UpdateWindow(Window owner,string directory,Version current)
        :base(owner,"Ash updates","Installed version "+current.ToString(3)+"  ·  Windows x64",490,410)
    {
        this.directory=directory;this.current=current;
        var currentCard=new StackPanel();
        status.Text="Checking for updates…";status.FontSize=17;status.FontWeight=FontWeights.SemiBold;status.TextWrapping=TextWrapping.Wrap;
        currentCard.Children.Add(status);
        detail.Text="Checking the release channel on GitHub.";detail.TextWrapping=TextWrapping.Wrap;detail.FontSize=12;detail.Foreground=B("#b6b9c7");detail.LineHeight=18;detail.Margin=new Thickness(0,7,0,0);currentCard.Children.Add(detail);
        progress.Height=3;progress.Margin=new Thickness(0,12,0,0);progress.Maximum=1;progress.Foreground=B("#b0a0ff");progress.Background=B("#393b43");progress.BorderThickness=new Thickness(0);progress.Visibility=Visibility.Collapsed;currentCard.Children.Add(progress);
        Body.Children.Add(Card(currentCard,16));

        notesPanel.Children.Add(Caption("RELEASE NOTES"));
        notes.Foreground=B("#c8cad5");notes.FontSize=12;notes.TextWrapping=TextWrapping.Wrap;notes.LineHeight=18;
        notesPanel.Children.Add(Card(notes,13));Body.Children.Add(notesPanel);
        var source=Detail("Updates are checked against the official repository. Ash verifies the downloaded installer before opening Windows setup.");
        source.FontSize=11;source.Margin=new Thickness(0,12,0,0);Body.Children.Add(source);

        close=Button("Close",Close);close.IsDefault=true;
        action=Button("Download update",()=>_ = Act(),160);action.Background=B("#393646");action.Visibility=Visibility.Collapsed;
        SetFooter(close,action);
        Loaded+=async(_,_)=>await Check();
        Closing+=(_,e)=>{if(busy&&!startingSetup){closeWhenReady=true;cancellation.Cancel();e.Cancel=true;}};
        Closed+=(_,_)=>{cancellation.Dispose();client.Dispose();};
    }
    void Finished()
    {
        busy=false;
        close.Content="Close";
        action.IsEnabled=true;
        if(closeWhenReady&&!startingSetup)
        {
            closeWhenReady=false;
            Dispatcher.BeginInvoke(new Action(Close));
        }
    }
    void Began()
    {
        busy=true;close.Content="Cancel";
        action.IsEnabled=false;progress.Visibility=Visibility.Visible;
    }
    // Render basic release-note headings and list items as plain inlines.
    // Never execute markup or navigate hidden links from a release description.
    void FormatNotes(string value)
    {
        notes.Inlines.Clear();
        value=string.IsNullOrWhiteSpace(value)?"No release notes provided.":value.Length>20000?value[..20000]:value;
        bool first=true;
        foreach(var raw in value.Replace("\r\n","\n").Split('\n'))
        {
            if(!first)notes.Inlines.Add(new LineBreak());first=false;
            var line=raw.TrimEnd();
            if(line.StartsWith("#"))
                notes.Inlines.Add(new Run(line.TrimStart('#').TrimStart()){FontWeight=FontWeights.SemiBold,Foreground=B("#efeff5")});
            else if(line.StartsWith("- ")||line.StartsWith("* "))
                notes.Inlines.Add(new Run("•  "+line[2..]));
            else
                notes.Inlines.Add(new Run(line));
        }
    }
    async Task Check()
    {
        Began();progress.IsIndeterminate=true;
        try
        {
            release=await client.Check(current,cancellation.Token);
            if(release==null){status.Text="You're up to date";detail.Text="No newer compatible Ash installer was found on GitHub.";}
            else{status.Text="Ash "+release.Version.ToString(3)+" is available";detail.Text=$"Ready to download • {release.Size/1048576d:0.0} MB";FormatNotes(release.Notes);notesPanel.Visibility=Visibility.Visible;action.Content="Download update";action.Visibility=Visibility.Visible;}
        }
        catch(OperationCanceledException){status.Text="Update check canceled";detail.Text="No update was installed.";}
        catch(Exception ex){status.Text="Unable to check for updates";detail.Text=ex.Message;}
        finally{progress.IsIndeterminate=false;progress.Visibility=Visibility.Collapsed;Finished();}
    }
    async Task Act()
    {
        if(busy||release==null)return;
        if(downloaded!=null)
        {
            Began();try
            {
                using var guard=new FileStream(downloaded,FileMode.Open,FileAccess.Read,FileShare.Read);
                if(!await UpdateCatalog.VerifyFile(downloaded,release,cancellation.Token)){downloaded=null;status.Text="Update file changed";detail.Text="The update was not installed. Check for updates again.";action.Visibility=Visibility.Collapsed;return;}
                var psi=new ProcessStartInfo(downloaded){UseShellExecute=true,Verb="runas",WorkingDirectory=Path.GetDirectoryName(downloaded)!};
                psi.ArgumentList.Add("--wait-for-ash");psi.ArgumentList.Add(Environment.ProcessId.ToString());
                using var process=Process.Start(psi)??throw new IOException("Windows did not start the installer.");
                startingSetup=true;DialogResult=true;
            }
            catch(Win32Exception ex)when(ex.NativeErrorCode==1223){detail.Text="Installation canceled. Ash is still open.";}
            catch(Exception ex){detail.Text=ex.Message;}
            finally{if(!startingSetup){progress.Visibility=Visibility.Collapsed;Finished();}}return;
        }
        Began();status.Text="Downloading update…";detail.Text="Ash will not install until you choose Install update.";progress.Value=0;
        try
        {
            var folder=Path.Combine(directory,"Updates",Guid.NewGuid().ToString("N"));
            downloaded=await client.Download(release,folder,new Progress<double>(v=>progress.Value=v),cancellation.Token);
            status.Text="Update ready";detail.Text="Verified against GitHub's SHA-256. Installing will close Ash.";action.Content="Install update";
        }
        catch(OperationCanceledException){status.Text="Download canceled";detail.Text="No update was installed.";action.Visibility=Visibility.Collapsed;}
        catch(Exception ex){status.Text="Update download failed";detail.Text=ex.Message;action.Content="Retry download";}
        finally{progress.Visibility=Visibility.Collapsed;Finished();}
    }
}

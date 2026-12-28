using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace Ash;

internal sealed class UpdateWindow:Window
{
    readonly UpdaterClient client=new();readonly CancellationTokenSource cancellation=new();readonly TextBlock status=new(),detail=new();readonly TextBox notes=new();readonly Button action=new();readonly ProgressBar progress=new();
    readonly Version current;readonly string directory;UpdateRelease? release;string? downloaded;bool busy;bool startingSetup;
    static Brush B(string value)=>(Brush)new BrushConverter().ConvertFromString(value)!;
    public UpdateWindow(Window owner,string directory,Version current)
    {
        this.directory=directory;this.current=current;Title="Ash updates";Owner=owner;WindowStartupLocation=WindowStartupLocation.CenterOwner;Width=470;Height=366;ResizeMode=ResizeMode.NoResize;WindowStyle=WindowStyle.None;ShowInTaskbar=false;
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(0),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(12),UseAeroCaptionButtons=false});
        Background=B("#212328");Foreground=B("#efeff5");FontFamily=owner.FontFamily;
        var root=new Grid{Margin=new Thickness(24)};Content=root;
        root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var heading=new StackPanel();heading.Children.Add(new Image{Source=new BitmapImage(new Uri("pack://application:,,,/assets/Ash.png")),Width=39,Height=39,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,9)});
        status.Text="Checking for updates…";status.TextAlignment=TextAlignment.Center;status.FontSize=19;status.FontWeight=FontWeights.Medium;heading.Children.Add(status);
        detail.Text="Ash "+current.ToString(3);detail.TextAlignment=TextAlignment.Center;detail.TextWrapping=TextWrapping.Wrap;detail.FontSize=12;detail.Foreground=B("#b6b9c7");detail.Margin=new Thickness(0,7,0,13);heading.Children.Add(detail);root.Children.Add(heading);
        notes.Background=B("#292c33");notes.Foreground=B("#c8cad5");notes.BorderThickness=new Thickness(0);notes.Padding=new Thickness(12);notes.FontSize=12;notes.IsReadOnly=true;notes.TextWrapping=TextWrapping.Wrap;notes.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;notes.Visibility=Visibility.Collapsed;Grid.SetRow(notes,1);root.Children.Add(notes);
        var bottom=new StackPanel{Margin=new Thickness(0,10,0,0)};Grid.SetRow(bottom,2);root.Children.Add(bottom);
        progress.Height=3;progress.Maximum=1;progress.Foreground=B("#b0a0ff");progress.Background=B("#393b43");progress.BorderThickness=new Thickness(0);progress.Visibility=Visibility.Hidden;bottom.Children.Add(progress);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,16,0,0)};
        action.Width=160;action.Height=34;action.Background=B("#393646");action.Foreground=Foreground;action.Template=AshVisuals.ButtonTemplate(8);action.Visibility=Visibility.Collapsed;action.Click+=async(_,_)=>await Act();
        var close=new Button{Content="Close",Width=106,Height=34,Margin=new Thickness(8,0,0,0),Background=B("#30323a"),Foreground=Foreground,Template=AshVisuals.ButtonTemplate(8)};close.Click+=(_,_)=>Close();buttons.Children.Add(action);buttons.Children.Add(close);bottom.Children.Add(buttons);
        Loaded+=async(_,_)=>await Check();Closing+=(_,e)=>{if(busy&&!startingSetup){cancellation.Cancel();e.Cancel=true;}};Closed+=(_,_)=>{cancellation.Dispose();client.Dispose();};
    }
    async Task Check()
    {
        busy=true;progress.Visibility=Visibility.Visible;progress.IsIndeterminate=true;
        try
        {
            release=await client.Check(current,cancellation.Token);
            if(release==null){status.Text="You're up to date";detail.Text="No newer compatible Ash installer was found on GitHub.";}
            else{status.Text="Ash "+release.Version.ToString(3)+" is available";detail.Text=$"Ready to download • {release.Size/1048576d:0.0} MB";notes.Text=release.Notes.Length>20000?release.Notes[..20000]:release.Notes;notes.Visibility=Visibility.Visible;action.Content="Download update";action.Visibility=Visibility.Visible;}
        }
        catch(OperationCanceledException){status.Text="Update check canceled";detail.Text="No update was installed.";}
        catch(Exception ex){status.Text="Unable to check for updates";detail.Text=ex.Message;}
        finally{busy=false;progress.IsIndeterminate=false;progress.Visibility=Visibility.Hidden;}
    }
    async Task Act()
    {
        if(busy||release==null)return;
        if(downloaded!=null)
        {
            busy=true;action.IsEnabled=false;try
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
            finally{busy=false;action.IsEnabled=true;}return;
        }
        busy=true;action.IsEnabled=false;status.Text="Downloading update…";detail.Text="Ash will not install until you choose Install update.";progress.Visibility=Visibility.Visible;
        try
        {
            var folder=Path.Combine(directory,"Updates",Guid.NewGuid().ToString("N"));
            downloaded=await client.Download(release,folder,new Progress<double>(v=>progress.Value=v),cancellation.Token);
            status.Text="Update ready";detail.Text="Verified against GitHub's SHA-256. Installing will close Ash.";action.Content="Install update";
        }
        catch(OperationCanceledException){status.Text="Download canceled";detail.Text="No update was installed.";action.Visibility=Visibility.Collapsed;}
        catch(Exception ex){status.Text="Update download failed";detail.Text=ex.Message;action.Content="Retry download";}
        finally{busy=false;action.IsEnabled=true;progress.Visibility=Visibility.Hidden;}
    }
}

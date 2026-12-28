using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using ShapePath=System.Windows.Shapes.Path;

namespace Ash;

public sealed partial class MainWindow
{
    // Session-only thumbnails. Never load a suspended tab just to show a preview.
    // The cache is cleared when switching/locking a Space or closing its views.
    readonly Dictionary<Guid,(string Url,BitmapSource Image)> tabPreviews=new();
    readonly HashSet<Guid> previewCaptures=new();
    Popup? tabPreviewPopup;
    DispatcherTimer? previewTimer;
    FrameworkElement? previewAnchor;

    void AttachTabPreview(FrameworkElement anchor,BrowserTab tab)
    {
        // The preview supersedes the terse URL hover hint.
        anchor.ToolTip=null;
        anchor.MouseEnter+=(_,_)=>{
            HideTabPreview();
            if(lockedSpace||closing||openMenu!=null)return;
            previewAnchor=anchor;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(430)};
            previewTimer=timer;
            timer.Tick+=(_,_)=>{timer.Stop();if(previewAnchor==anchor&&anchor.IsMouseOver&&Exists(tab)&&anchor.IsLoaded&&openMenu==null)ShowTabPreview(anchor,tab);};
            timer.Start();
        };
        anchor.MouseLeave+=(_,_)=>{if(previewAnchor==anchor)HideTabPreview();};
        anchor.Unloaded+=(_,_)=>{if(previewAnchor==anchor)HideTabPreview();};
        anchor.PreviewMouseDown+=(_,_)=>HideTabPreview();
    }

    void HideTabPreview()
    {
        previewTimer?.Stop();previewTimer=null;
        if(tabPreviewPopup!=null){tabPreviewPopup.IsOpen=false;tabPreviewPopup.Child=null;tabPreviewPopup=null;}
        previewAnchor=null;
    }

    void ShowTabPreview(FrameworkElement anchor,BrowserTab tab)
    {
        if(!Exists(tab)||!anchor.IsLoaded)return;
        var panel=new Border{Width=284,Background=B("#292b31"),BorderBrush=B("#42454e"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(10),Margin=new Thickness(8,0,2,0)};
        var contents=new StackPanel();panel.Child=contents;
        var title=Label(tab.Title,13,Text,FontWeights.SemiBold);title.TextTrimming=TextTrimming.CharacterEllipsis;contents.Children.Add(title);
        var url=Label(Address.IsWeb(tab.Url)?tab.Url:"New tab",10,Muted,FontWeights.Normal);url.TextTrimming=TextTrimming.CharacterEllipsis;url.Margin=new Thickness(0,4,0,9);contents.Children.Add(url);
        var preview=new Border{Height=152,CornerRadius=new CornerRadius(8),Background=B("#232730"),ClipToBounds=true};
        contents.Children.Add(preview);
        void UpdateImage()
        {
            if(tabPreviews.TryGetValue(tab.Id,out var cached)&&cached.Url==tab.Url)
            {
                preview.Child=new Image{Source=cached.Image,Stretch=Stretch.Uniform,Margin=new Thickness(2)};
            }
            else
            {
                var empty=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
                empty.Children.Add(Glyph(Address.IsWeb(tab.Url)?"globe":"newtab",Muted,34));
                var status=Label(Address.IsWeb(tab.Url)?"Preview appears after visiting this tab":"New tab",10,Dim,FontWeights.Normal,true);status.Margin=new Thickness(8,8,8,0);empty.Children.Add(status);preview.Child=empty;
            }
        }
        UpdateImage();
        var shell=new Grid{IsHitTestVisible=false};shell.Children.Add(panel);
        var notch=new ShapePath{Data=Geometry.Parse("M8,0 L0,8 L8,16"),Fill=panel.Background,Stroke=panel.BorderBrush,StrokeThickness=1,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,0,0)};
        shell.Children.Add(notch);
        var popup=new Popup{AllowsTransparency=true,PlacementTarget=anchor,Placement=PlacementMode.Right,HorizontalOffset=7,StaysOpen=true,Child=shell,IsHitTestVisible=false,PopupAnimation=PopupAnimation.None};
        tabPreviewPopup=popup;popup.IsOpen=true;AshVisuals.Appear(panel,0);
        if(Active.Id==tab.Id)_= Refresh();
        async Task Refresh(){await CaptureTabPreview(tab);if(tabPreviewPopup==popup&&popup.IsOpen&&Exists(tab))UpdateImage();}
    }

    async Task CaptureTabPreview(BrowserTab tab)
    {
        if(!Exists(tab)||tab.Id!=Active.Id||!Address.IsWeb(tab.Url)||!views.TryGetValue(tab.Id,out var view)||view.CoreWebView2 is not CoreWebView2 core||!previewCaptures.Add(tab.Id))return;
        var epoch=viewEpoch;var url=tab.Url;
        try
        {
            using var stream=new MemoryStream();
            await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream);
            if(epoch!=viewEpoch||!Exists(tab)||url!=tab.Url||!views.TryGetValue(tab.Id,out var current)||current!=view||stream.Length==0||stream.Length>25*1024*1024)return;
            stream.Position=0;
            var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.StreamSource=stream;bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.DecodePixelWidth=320;bitmap.EndInit();bitmap.Freeze();
            if(tabPreviews.Count>=32&&!tabPreviews.ContainsKey(tab.Id))tabPreviews.Remove(tabPreviews.Keys.First());
            tabPreviews[tab.Id]=(url,bitmap);
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
        finally{previewCaptures.Remove(tab.Id);}
    }
}

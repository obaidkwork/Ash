using System.IO;
using System.Windows;
using System.Windows.Controls;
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
    Canvas? tabPreviewOverlay;
    EventHandler? previewLayout;
    EventHandler? previewDeactivated;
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
        if(previewLayout!=null){chromeRoot.LayoutUpdated-=previewLayout;previewLayout=null;}
        if(previewDeactivated!=null){Deactivated-=previewDeactivated;previewDeactivated=null;}
        if(tabPreviewOverlay!=null){chromeRoot.Children.Remove(tabPreviewOverlay);tabPreviewOverlay.Children.Clear();tabPreviewOverlay=null;}
        previewAnchor=null;
    }

    void ShowTabPreview(FrameworkElement anchor,BrowserTab tab)
    {
        if(!Exists(tab)||!anchor.IsLoaded)return;
        var panel=new Border{Background=B("#292b31"),BorderBrush=B("#42454e"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(10)};
        var contents=new Grid();panel.Child=contents;
        contents.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});contents.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});contents.RowDefinitions.Add(new RowDefinition());
        var title=Label(tab.Title,13,Text,FontWeights.SemiBold);title.TextTrimming=TextTrimming.CharacterEllipsis;contents.Children.Add(title);
        var url=Label(Address.IsWeb(tab.Url)?tab.Url:"New tab",10,Muted,FontWeights.Normal);url.TextTrimming=TextTrimming.CharacterEllipsis;url.Margin=new Thickness(0,4,0,9);Grid.SetRow(url,1);contents.Children.Add(url);
        var preview=new Border{CornerRadius=new CornerRadius(8),Background=B("#232730"),ClipToBounds=true};Grid.SetRow(preview,2);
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
        // The composition-backed WebView2 allows chrome to be drawn above it.
        // Use a clipped window overlay instead of a native Popup, whose monitor
        // edge correction could flip its position but leave the notch pointing
        // the wrong way and could put the card outside a restored window.
        var overlay=new Canvas{IsHitTestVisible=false,ClipToBounds=true,SnapsToDevicePixels=true};
        var notchFill=new ShapePath{Fill=panel.Background,Stretch=Stretch.None};
        var notchEdge=new ShapePath{Stroke=panel.BorderBrush,StrokeThickness=1,StrokeLineJoin=PenLineJoin.Round,Stretch=Stretch.None};
        overlay.Children.Add(panel);overlay.Children.Add(notchFill);overlay.Children.Add(notchEdge);
        Grid.SetRowSpan(overlay,2);Panel.SetZIndex(overlay,90);
        tabPreviewOverlay=overlay;chromeRoot.Children.Add(overlay);
        TabPreviewPosition? previous=null;
        void Reposition()
        {
            if(tabPreviewOverlay!=overlay)return;
            if(!Exists(tab)||!anchor.IsLoaded||!anchor.IsMouseOver||openMenu!=null){HideTabPreview();return;}
            var placement=PreviewPosition(anchor);
            if(placement==null){HideTabPreview();return;}
            if(previous==placement)return;
            previous=placement;
            var position=placement.Value;var bounds=position.Panel;
            Canvas.SetLeft(panel,bounds.X);Canvas.SetTop(panel,bounds.Y);panel.Width=bounds.Width;panel.Height=bounds.Height;
            var (first,tip,last)=PreviewNotch(position);
            notchFill.Data=NotchGeometry(first,tip,last,true);
            notchEdge.Data=NotchGeometry(first,tip,last,false);
        }
        Reposition();if(tabPreviewOverlay!=overlay)return;
        previewLayout=(_,_)=>Reposition();chromeRoot.LayoutUpdated+=previewLayout;
        previewDeactivated=(_,_)=>HideTabPreview();Deactivated+=previewDeactivated;
        AshVisuals.Appear(overlay,0);
        if(Active.Id==tab.Id)_= Refresh();
        async Task Refresh(){await CaptureTabPreview(tab);if(tabPreviewOverlay==overlay&&Exists(tab))UpdateImage();}
    }

    TabPreviewPosition? PreviewPosition(FrameworkElement anchor)
    {
        try
        {
            var visible=anchor.TransformToAncestor(chromeRoot).TransformBounds(new Rect(anchor.RenderSize));
            // A partly scrolled-out tab should point at the center of the visible
            // portion, not at a row center hidden behind the scroll viewport.
            for(DependencyObject? parent=VisualTreeHelper.GetParent(anchor);parent!=null&&parent!=chromeRoot;parent=VisualTreeHelper.GetParent(parent))
            {
                if(parent is FrameworkElement f&&(f.ClipToBounds||f is ScrollContentPresenter))
                    visible.Intersect(f.TransformToAncestor(chromeRoot).TransformBounds(new Rect(f.RenderSize)));
                if(visible.IsEmpty)return null;
            }
            return TabPreviewPlacement.Fit(chromeRoot.ActualWidth,chromeRoot.ActualHeight,new(visible.X,visible.Y,visible.Width,visible.Height));
        }
        catch(InvalidOperationException){return null;}
    }

    static (Point First,Point Tip,Point Last) PreviewNotch(TabPreviewPosition placement)
    {
        var p=placement.Panel;double b=placement.BaseAlong,t=placement.TipAlong;
        const double n=TabPreviewPosition.NotchLength,h=TabPreviewPosition.NotchHalfWidth;
        // The fill overlaps the panel stroke by one pixel so no horizontal/vertical
        // seam cuts through the notch. Its apex follows the anchor independently
        // of the base clamping near the rounded corners.
        return placement.Notch switch{
            PreviewNotchEdge.Left=>(new(p.X+1,b-h),new(p.X-n,t),new(p.X+1,b+h)),
            PreviewNotchEdge.Right=>(new(p.Right-1,b-h),new(p.Right+n,t),new(p.Right-1,b+h)),
            PreviewNotchEdge.Top=>(new(b-h,p.Y+1),new(t,p.Y-n),new(b+h,p.Y+1)),
            _=>(new(b-h,p.Bottom-1),new(t,p.Bottom+n),new(b+h,p.Bottom-1))
        };
    }

    static StreamGeometry NotchGeometry(Point first,Point tip,Point last,bool close)
    {
        var shape=new StreamGeometry();
        using(var g=shape.Open()){g.BeginFigure(first,close,close);g.LineTo(tip,true,false);g.LineTo(last,true,false);}
        shape.Freeze();return shape;
    }

    async Task CaptureTabPreview(BrowserTab tab)
    {
        if(certificateBlocked.Contains(tab.Id)||!Exists(tab)||tab.Id!=Active.Id||!Address.IsWeb(tab.Url)||!views.TryGetValue(tab.Id,out var view)||view.CoreWebView2 is not CoreWebView2 core||!previewCaptures.Add(tab.Id))return;
        var epoch=viewEpoch;var url=tab.Url;
        try
        {
            using var stream=new MemoryStream();
            await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream);
            if(certificateBlocked.Contains(tab.Id)||epoch!=viewEpoch||!Exists(tab)||url!=tab.Url||!views.TryGetValue(tab.Id,out var current)||current!=view||stream.Length==0||stream.Length>25*1024*1024)return;
            stream.Position=0;
            var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.StreamSource=stream;bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.DecodePixelWidth=320;bitmap.EndInit();bitmap.Freeze();
            if(tabPreviews.Count>=32&&!tabPreviews.ContainsKey(tab.Id))tabPreviews.Remove(tabPreviews.Keys.First());
            tabPreviews[tab.Id]=(url,bitmap);
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
        finally{previewCaptures.Remove(tab.Id);}
    }
}

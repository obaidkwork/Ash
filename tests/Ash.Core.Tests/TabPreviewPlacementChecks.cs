using Ash;

static class TabPreviewPlacementChecks
{
    public static void Run(Action<bool,string> check)
    {
        var top=TabPreviewPlacement.Fit(720,480,new(10,44,226,30))!.Value;
        check(top.Notch==PreviewNotchEdge.Left&&top.TipAlong==59&&top.Panel.X==246&&top.Panel.Y==8,"tab preview near top points at tab center instead of card center");
        var bottom=TabPreviewPlacement.Fit(720,480,new(10,438,226,30))!.Value;
        check(bottom.Notch==PreviewNotchEdge.Left&&bottom.TipAlong==453&&bottom.Panel.Bottom==472,"tab preview near bottom slides inside window and points at row");
        var clipped=TabPreviewPlacement.Fit(720,480,new(10,-10,226,30))!.Value;
        check(clipped.TipAlong==10&&clipped.BaseAlong>=clipped.Panel.Y+20,"tab preview notch uses visible row center and avoids rounded corner");
        var narrow=TabPreviewPlacement.Fit(430,350,new(8,140,220,30))!.Value;
        check(narrow.Notch==PreviewNotchEdge.Left&&narrow.Panel.Width<284&&narrow.Panel.Right<=422,"narrow window shrinks tab preview instead of overflowing");
        var flip=TabPreviewPlacement.Fit(720,480,new(490,200,220,30))!.Value;
        check(flip.Notch==PreviewNotchEdge.Right&&flip.Panel.Right==480&&flip.TipAlong==215,"preview flips pointer toward anchor when left placement is needed");
        var below=TabPreviewPlacement.Fit(330,350,new(95,20,140,30))!.Value;
        check(below.Notch==PreviewNotchEdge.Top&&below.TipAlong==165&&below.Panel.Y==60,"preview moves below when neither horizontal side fits");
        var above=TabPreviewPlacement.Fit(330,350,new(95,305,140,30))!.Value;
        check(above.Notch==PreviewNotchEdge.Bottom&&above.TipAlong==165&&above.Panel.Bottom==295,"preview moves above with correct pointer orientation");
        check(TabPreviewPlacement.Fit(130,100,new(10,10,100,30)) is null&&TabPreviewPlacement.Fit(720,480,new(10,600,100,30)) is null,"preview suppresses if no safe placement or anchor is invisible");
        bool fits=true;int count=0;
        foreach(var w in new[]{180,250,330,430,720,1408})foreach(var h in new[]{150,220,350,480,868})
        for(double x=0;x<w;x+=31)for(double y=0;y<h;y+=29)
        {
            var anchor=new PreviewRect(x,y,Math.Min(100,w-x),Math.Min(32,h-y));
            if(TabPreviewPlacement.Fit(w,h,anchor) is not { } fit)continue;
            var p=fit.Panel;count++;
            fits&=p.X>=8&&p.Y>=8&&p.Right<=w-8+.001&&p.Bottom<=h-8+.001;
            fits&=fit.Notch is PreviewNotchEdge.Left or PreviewNotchEdge.Right
                ?fit.TipAlong==anchor.CenterY&&fit.BaseAlong>=p.Y+20&&fit.BaseAlong<=p.Bottom-20
                :fit.TipAlong==anchor.CenterX&&fit.BaseAlong>=p.X+20&&fit.BaseAlong<=p.Right-20;
        }
        check(fits&&count>1000,"tab preview containment and anchor alignment hold across thousands of placements");
    }
}

namespace Ash;

// Keep web navigation and new-window admission separate. Exact about:blank
// is allowed only as a newly opened WebView's initial document, so a site can
// establish an opener before navigating to an HTTP(S) callback. It is not
// a general address-bar or restored-session scheme.
public enum PopupRoute { Block, Native, OrdinaryTab }

public static class PopupPolicy
{
    public static bool IsBlank(string? uri)=>string.Equals(uri,"about:blank",StringComparison.Ordinal);
    public static bool CanOpen(string? uri,bool userInitiated,bool current,bool selected,bool locked,bool closing)
        =>userInitiated&&current&&selected&&!locked&&!closing&&(Address.IsWeb(uri)||IsBlank(uri)||uri=="");
    // No native new-window callback may wait for controller creation. A ready
    // child preserves the real WindowProxy. If it is unavailable, a validated
    // HTTP(S) link can still open an ordinary tab after the callback returns.
    // A blank target cannot be safely emulated by a disconnected tab.
    public static PopupRoute Route(string? uri,bool userInitiated,bool current,bool selected,bool locked,bool closing,bool ready)
        =>!CanOpen(uri,userInitiated,current,selected,locked,closing)?PopupRoute.Block:
            ready?PopupRoute.Native:Address.IsWeb(uri)?PopupRoute.OrdinaryTab:PopupRoute.Block;
    public static string InitialUrl(string? uri)=>Address.IsWeb(uri)?uri!:"about:blank";
    public static bool CanClose(bool current,bool locked,bool closing,bool nativePopup)
        =>current&&!locked&&!closing&&nativePopup;

    // WebView2.Wpf 1.0.4443.33 calls Window.Close synchronously in its own
    // CoreWebView2_WindowCloseRequested handler. Closing is cancellable.
    // Do not suppress normal Windows or Ash close commands, and do not
    // modify private SDK internals. Check both the WPF and core callback
    // frames (the latter also covers an inlined WPF handler).
    public static bool IsEngineCloseFrame(string? assembly,string? method)
        =>(assembly,method) is ("Microsoft.Web.WebView2.Wpf","CoreWebView2_WindowCloseRequested") or
            ("Microsoft.Web.WebView2.Core","OnWindowCloseRequested");
    public static bool IsEngineHostClose()
    {
        foreach(var frame in new System.Diagnostics.StackTrace(false).GetFrames())
        {
            var method=frame.GetMethod();
            if(IsEngineCloseFrame(method?.DeclaringType?.Assembly.GetName().Name,method?.Name))return true;
        }
        return false;
    }

    public static bool CanNavigate(string? uri,bool allowInitialBlank)=>Address.IsWeb(uri)||(allowInitialBlank&&IsBlank(uri));
}

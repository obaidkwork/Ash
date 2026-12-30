namespace Ash;

internal static class FullscreenPolicy
{
    // In-place resize for an already maximized window. Restored windows
    // perform just one maximize, then restore once on exit.
    public static bool NeedsMaximize(bool isMaximized)=>!isMaximized;
    public static bool NeedsRestore(bool wasMaximized,bool isMaximized)=>!wasMaximized&&isMaximized;
    public static bool CanRefresh(bool live,bool selected,bool locked,bool closing,bool sameGeneration)
        =>live&&selected&&!locked&&!closing&&sameGeneration;
    public static bool CanEnter(bool live,bool selected,bool locked,bool closing,bool foreground,bool failed)
        =>live&&selected&&!locked&&!closing&&foreground&&!failed;
}

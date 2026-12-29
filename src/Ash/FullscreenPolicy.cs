namespace Ash;

internal static class FullscreenPolicy
{
    public static bool CanEnter(bool live,bool selected,bool locked,bool closing,bool foreground,bool failed)
        =>live&&selected&&!locked&&!closing&&foreground&&!failed;
}

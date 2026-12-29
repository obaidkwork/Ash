namespace Ash;

// The nullable version distinguishes existing profiles (no first-run marker)
// from a genuinely new profile. A completed or skipped wizard never interrupts upgrades.
public static class OnboardingFlow
{
    public const int CurrentVersion = 1;
    public const int StepCount = 6;
    public static bool ShouldOffer(BrowserState state, string? externalUrl)
        => state.OnboardingVersion == 0 && externalUrl == null;
    public static int NextStep(int step) => Math.Clamp(step + 1, 0, StepCount - 1);
    public static int PreviousStep(int step) => Math.Clamp(step - 1, 0, StepCount - 1);
    public static string? ValidSpaceName(string? input)
    {
        var name = input?.Trim();
        return !string.IsNullOrEmpty(name) && name.Length <= 40 && !name.Any(char.IsControl) ? name : null;
    }
    public static bool HasSpace(BrowserState state, string name)
        => state.Workspaces.Any(s=>string.Equals(s.Name,name,StringComparison.OrdinalIgnoreCase));
    public static void Complete(BrowserState state, BrowserAppearance? appearance, IEnumerable<Workspace>? additions, bool replay = false)
    {
        if(state.OnboardingVersion != 0 && !replay)return;
        if(appearance!=null){var next=appearance.Copy();next.Normalize();state.Appearance=next;}
        if(additions!=null)
        {
            foreach(var proposed in additions)
            {
                if(state.Workspaces.Count>=100)break;
                if(ValidSpaceName(proposed.Name) is not string name||HasSpace(state,name))continue;
                var space=new Workspace{Name=name,Icon=AppearanceCatalog.NormalizeIcon(proposed.Icon,true),Color=AppearanceCatalog.NormalizeColor(proposed.Color,true)};
                space.ActiveTab=space.Tabs[0].Id;
                state.Workspaces.Add(space);
            }
        }
        state.OnboardingVersion=CurrentVersion;
    }
}

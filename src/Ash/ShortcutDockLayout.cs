namespace Ash;

// V9 uses 46×42 tiles, a 22px gap, and 33px edge insets.
// Reserve an add tile and, only when required, a final overflow tile.
public readonly record struct ShortcutDockLayout(int VisibleCount, bool Overflow, double Width)
{
    public const double TileWidth = 46, Gap = 22, Inset = 33, MaximumWidth = 656;
    public static ShortcutDockLayout Calculate(int count, double toolbarWidth)
    {
        count = Math.Max(0, count);
        double limit = Math.Clamp(double.IsFinite(toolbarWidth) ? toolbarWidth : 0, 0, MaximumWidth);
        int capacity = Math.Max(0, (int)Math.Floor((limit - 2 * Inset + Gap) / (TileWidth + Gap)));
        // The normal minimum supported viewport always has room for two controls.
        if (capacity < 2)
            return new(0, count > 0, Math.Min(limit, count > 0 ? 2 * TileWidth + Gap + 2 * Inset : TileWidth + 2 * Inset));
        bool overflow = count >= capacity;
        int visible = Math.Min(count, capacity - (overflow ? 2 : 1));
        int slots = visible + 1 + (overflow ? 1 : 0);
        return new(visible, overflow, 2 * Inset + slots * TileWidth + (slots - 1) * Gap);
    }
}

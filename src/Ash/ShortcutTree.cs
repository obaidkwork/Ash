namespace Ash;

// Shortcuts and bookmarks are independent, ordered collections. Folders are one level
// deep; preserve the existing format and avoid recursive/self-containing moves.
public enum ShortcutDrop { Before, After, Inside, End }

public static class ShortcutTree
{
    public static void Normalize(List<Shortcut> root)
    {
        root.RemoveAll(s => s is null || (s.Children == null && !Address.IsWeb(s.Url)));
        foreach (var s in root)
        {
            s.Title = string.IsNullOrWhiteSpace(s.Title) ? s.Children == null ? s.Url : "Folder" : s.Title;
            if (s.Children == null) continue;
            s.Url = "";
            s.Children.RemoveAll(c => c is null || c.Children != null || !Address.IsWeb(c.Url));
            foreach (var c in s.Children) c.Title = string.IsNullOrWhiteSpace(c.Title) ? c.Url : c.Title;
        }
    }

    public static IEnumerable<Shortcut> Sites(List<Shortcut> root) =>
        root.SelectMany(s => s.Children ?? [s]);

    public static List<Shortcut>? Parent(List<Shortcut> root, Shortcut item)
    {
        if (root.Contains(item)) return root;
        foreach (var folder in root)
            if (folder.Children?.Contains(item) == true) return folder.Children;
        return null;
    }

    public static bool Remove(List<Shortcut> root, Shortcut item) =>
        Parent(root, item)?.Remove(item) == true;

    static List<Shortcut>? Destination(List<Shortcut> root, Shortcut item, Shortcut? target, ShortcutDrop placement)
    {
        if (Parent(root, item) == null || ReferenceEquals(item, target)) return null;
        if (placement == ShortcutDrop.End) return target == null ? root : null;
        if (target == null) return null;
        var targetParent = Parent(root, target);
        if (targetParent == null) return null;
        var destination = placement == ShortcutDrop.Inside ? target.Children : targetParent;
        if (destination == null || (item.Children != null && !ReferenceEquals(destination, root))) return null;
        return destination;
    }

    public static bool CanMove(List<Shortcut> root, Shortcut item, Shortcut? target, ShortcutDrop placement) =>
        Destination(root, item, target, placement) != null;

    public static bool Move(List<Shortcut> root, Shortcut item, Shortcut? target, ShortcutDrop placement)
    {
        var destination = Destination(root, item, target, placement);
        if (destination == null) return false;
        var source = Parent(root, item)!;
        source.Remove(item);
        int index = placement switch
        {
            ShortcutDrop.Before => destination.IndexOf(target!),
            ShortcutDrop.After => destination.IndexOf(target!) + 1,
            _ => destination.Count
        };
        destination.Insert(index, item);
        return true;
    }
}

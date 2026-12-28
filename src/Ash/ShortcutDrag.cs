using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace Ash;

// Use an in-process, single-drag token instead of parsing foreign clipboard/file data.
// Dragging the middle of a folder drops into it; its edges still reorder the folder.
internal sealed class ShortcutDrag
{
    const string Format = "Ash.Internal.ShortcutDrag";
    string? token;
    Shortcut? source;
    List<Shortcut>? collection;

    public void Bind(FrameworkElement element, List<Shortcut> items, Shortcut? target,
        bool horizontal, Action changed, bool draggable = true)
    {
        Point start = default;
        bool armed = false;
        if (draggable && target != null)
        {
            element.PreviewMouseLeftButtonDown += (_, e) => { start = e.GetPosition(element); armed = true; };
            element.PreviewMouseLeftButtonUp += (_, _) => armed = false;
            element.PreviewMouseMove += (_, e) =>
            {
                if (!armed || source != null || e.LeftButton != MouseButtonState.Pressed) { armed = false; return; }
                var point = e.GetPosition(element);
                if (Math.Abs(point.X - start.X) < SystemParameters.MinimumHorizontalDragDistance &&
                    Math.Abs(point.Y - start.Y) < SystemParameters.MinimumVerticalDragDistance) return;
                armed = false;
                if (ShortcutTree.Parent(items, target) == null) return;
                source = target; collection = items; token = Guid.NewGuid().ToString("N");
                var data = new DataObject(Format, token);
                e.Handled = true;
                var initialOpacity = element.Opacity;
                try
                {
                    if (element.IsMouseCaptured) element.ReleaseMouseCapture();
                    element.Opacity = .62;
                    DragDrop.DoDragDrop(element, data, DragDropEffects.Move);
                }
                finally { element.Opacity = initialOpacity; source = null; collection = null; token = null; }
            };
        }
        bool IsLocal(DragEventArgs e) => source != null && token != null &&
            ReferenceEquals(collection, items) && e.Data.GetDataPresent(Format, false) &&
            e.Data.GetData(Format, false) is string key && key == token;
        ShortcutDrop Placement(DragEventArgs e)
        {
            if (target == null) return ShortcutDrop.End;
            var p = e.GetPosition(element);
            var fraction = horizontal ? p.X / Math.Max(1, element.ActualWidth) : p.Y / Math.Max(1, element.ActualHeight);
            if (target.Children != null && source?.Children == null && fraction >= .2 && fraction <= .8) return ShortcutDrop.Inside;
            return fraction < .5 ? ShortcutDrop.Before : ShortcutDrop.After;
        }
        element.AllowDrop = true;
        double? originalOpacity = null;
        void Reset()
        {
            if (originalOpacity.HasValue) { element.Opacity = originalOpacity.Value; originalOpacity = null; }
        }
        void DragOver(object sender, DragEventArgs e)
        {
            if (!IsLocal(e)) { e.Effects = DragDropEffects.None; Reset(); return; }
            bool move = ShortcutTree.CanMove(items, source!, target, Placement(e));
            e.Effects = move ? DragDropEffects.Move : DragDropEffects.None;
            if (move) { originalOpacity ??= element.Opacity; element.Opacity = .76; }
            else Reset();
            e.Handled = true;
        }
        element.PreviewDragEnter += DragOver;
        element.PreviewDragOver += DragOver;
        element.DragLeave += (_, _) => Reset();
        element.PreviewDrop += (_, e) =>
        {
            Reset();
            if (!IsLocal(e)) return;
            e.Handled = true;
            e.Effects = ShortcutTree.Move(items, source!, target, Placement(e)) ? DragDropEffects.Move : DragDropEffects.None;
            if (e.Effects == DragDropEffects.Move) element.Dispatcher.BeginInvoke(DispatcherPriority.Background, changed);
        };
        element.Unloaded += (_, _) => Reset();
    }
}

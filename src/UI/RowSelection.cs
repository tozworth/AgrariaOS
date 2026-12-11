namespace AgrariaOS.UI;

// Row identity distinguishes separate stacks of the same item and survives row shifts.
internal sealed class RowSelection<TRow> where TRow : class
{
    private readonly HashSet<TRow> selected = new(ReferenceEqualityComparer.Instance);
    private TRow? anchor;

    internal int Count => selected.Count;
    internal bool Contains(TRow item) => selected.Contains(item);
    internal TRow[] InSourceOrder(IReadOnlyList<TRow> items) => items.Where(selected.Contains).ToArray();

    internal TRow[] ContextTargets(TRow item, IReadOnlyList<TRow> items)
    {
        Refresh(items);
        if (!Contains(item))
            SelectOnly(item);
        return InSourceOrder(items);
    }

    internal void Clear()
    {
        selected.Clear();
        anchor = null;
    }

    internal void SelectAll(IReadOnlyList<TRow> items)
    {
        selected.Clear();
        foreach (TRow item in items)
            selected.Add(item);
        anchor = items.Count > 0 ? items[0] : null;
    }

    internal void Refresh(IReadOnlyList<TRow> items)
    {
        selected.RemoveWhere(item => !items.Any(current => ReferenceEquals(current, item)));
        if (anchor != null && !items.Any(item => ReferenceEquals(item, anchor)))
            anchor = null;
    }

    internal void Click(TRow item, IReadOnlyList<TRow> items, bool control, bool shift)
    {
        Refresh(items);
        int end = IndexOf(items, item);
        if (end < 0)
            return;
        int start = anchor == null ? -1 : IndexOf(items, anchor);
        if (shift && start >= 0)
        {
            if (!control)
                selected.Clear();
            for (int i = Math.Min(start, end); i <= Math.Max(start, end); i++)
                selected.Add(items[i]);
            return;
        }

        anchor = item;
        if (control)
        {
            if (!selected.Remove(item))
                selected.Add(item);
        }
        else if (!selected.Contains(item))
            SelectOnly(item);
        // A plain press on a selected row keeps the group available for dragging.
        // The caller collapses it on release if the pointer never started a drag.
    }

    internal void SelectOnly(TRow item)
    {
        selected.Clear();
        selected.Add(item);
        anchor = item;
    }

    private static int IndexOf(IReadOnlyList<TRow> items, TRow target)
    {
        for (int i = 0; i < items.Count; i++)
            if (ReferenceEquals(items[i], target))
                return i;
        return -1;
    }
}

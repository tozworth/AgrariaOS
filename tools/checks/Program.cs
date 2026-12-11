using AgrariaOS.Configuration;
using AgrariaOS.UI;
using Microsoft.Xna.Framework;

CheckSavedSettings();
CheckSelection();
CheckScrolling();
Console.WriteLine("Saved settings, row selection and scrollbar checks passed.");

static void CheckSavedSettings()
{
    var config = new ModConfig();
    config.PelicomOrder[42] = new() { "wallet", "", "mining", "wallet" };
    config.PelicomOrder[77] = new();
    config.PelicomEndEntries[42] = new();
    config.WindowTabGroups[42] = new() { new() { WindowIds = new() { "Mail", "Notes", "Mail" }, ActiveId = "Removed" } };
    config.WindowHiddenColumns[42] = new() { ["Inventory"] = new[] { "", "value", "value" } };
    config.Normalize();
    config.Normalize();

    Check(config.PelicomOrder[42].SequenceEqual(new[] { "wallet", "mining" }), "Saved rail order");
    Check(!config.PelicomOrder.ContainsKey(77) && config.PelicomEndEntries[42].Count == 0, "Empty end group");
    var group = config.WindowTabGroups[42].Single();
    Check(group.ActiveId == "Mail" && group.WindowIds.SequenceEqual(new[] { "Mail", "Notes" }), "Legacy tab group");
    Check(config.WindowHiddenColumns[42]["Inventory"].SequenceEqual(new[] { "value" }), "Hidden column IDs");
}

static void CheckSelection()
{
    // Equal-looking stacks must remain distinct, including after the grid is sorted.
    var a = new StackRow("Wood");
    var b = new StackRow("Wood");
    var c = new StackRow("Stone");
    var slots = new[] { a, b, c };
    var displayed = new[] { c, a, b };
    var selection = new RowSelection<StackRow>();
    selection.Click(c, displayed, control: false, shift: false);
    selection.Click(a, displayed, control: false, shift: true);
    var targets = selection.ContextTargets(a, slots);
    Check(targets.Length == 2 && ReferenceEquals(targets[0], a) && ReferenceEquals(targets[1], c), "Sorted range in slot order");
    selection.Click(b, displayed, control: true, shift: false);
    selection.Refresh(new[] { b, c });
    Check(selection.Count == 2 && selection.Contains(b) && !selection.Contains(a), "Removed stack identity");
}

static void CheckScrolling()
{
    var track = new Rectangle(12, 20, 6, 100);
    var top = ScrollBar.GetThumb(track, 0, 5, 500);
    var bottom = ScrollBar.GetThumb(track, 495, 5, 500);
    Check(top.Top == track.Top && top.Height == 16 && bottom.Bottom == track.Bottom, "Thumb height and endpoints");
    Check(ScrollBar.GrabOffset(top, top.Center) == 8, "Thumb grab position");
    Check(ScrollBar.RowAt(track, top, track.Y - 20, 495) == 0, "Drag above the track");
    Check(ScrollBar.RowAt(track, bottom, bottom.Y + 20, 495) == 495, "Drag below the track");
    Check(ScrollBar.GetThumb(track, 0, 5, 5) == track, "All rows fit");
}

static void Check(bool passed, string description)
{
    if (!passed)
        throw new InvalidOperationException(description);
}

internal sealed record StackRow(string Name);

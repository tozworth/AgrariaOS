using AgrariaOS.Configuration;
using StardewModdingAPI;
using StardewValley;

namespace AgrariaOS.Desktop;

partial class WindowManager
{
    private void RestoreWindowSettings(OsWindow window)
    {
        // Resolve ownership on first open, after the save's farmer is available.
        long farmerId = Game1.player.UniqueMultiplayerID;
        if (layouts == null)
        {
            if (!config.WindowLayouts.TryGetValue(farmerId, out layouts))
                config.WindowLayouts[farmerId] = layouts = new();
        }
        if (layouts.TryGetValue(window.Id, out WindowPlacement? placement))
            window.RestorePlacement(placement);
        if (window.Columns is not { } grid)
            return;
        if (!config.WindowHiddenColumns.TryGetValue(farmerId, out Dictionary<string, string[]>? columnLayouts))
            config.WindowHiddenColumns[farmerId] = columnLayouts = new();
        grid.ConfigureColumnVisibility(columnLayouts.GetValueOrDefault(window.Id) ?? Array.Empty<string>(), hiddenColumns =>
        {
            columnLayouts[window.Id] = hiddenColumns;
            saveConfig();
        });
        if (!config.WindowColumnWidths.TryGetValue(farmerId, out Dictionary<string, Dictionary<string, int>>? columnWidths))
            config.WindowColumnWidths[farmerId] = columnWidths = new();
        grid.ConfigureColumnWidths(columnWidths.GetValueOrDefault(window.Id) ?? new Dictionary<string, int>(), widths =>
        {
            columnWidths[window.Id] = widths;
            saveConfig();
        });
    }

    internal void RestoreSavedWindows()
    {
        if (!Context.IsWorldReady)
            return;
        long farmerId;
        try { farmerId = Game1.player.UniqueMultiplayerID; }
        catch { return; }
        if (!config.OpenWindows.TryGetValue(farmerId, out List<WindowOpenState>? saved) || saved == null || saved.Count == 0)
            return;
        suppressOpenSave = true;
        try
        {
            foreach (WindowOpenState state in saved.ToArray())
            {
                if (state == null || string.IsNullOrWhiteSpace(state.Id) || !persistentApps.TryGetValue(state.Id, out var app))
                    continue;
                try
                {
                    app.Open();
                    if (state.IsMinimized && windows.FirstOrDefault(window => window.Id == state.Id) is { } opened)
                        opened.IsMinimized = true;
                }
                catch { }
            }
            RestoreTabGroups(farmerId);
            FocusWorld();
        }
        finally
        {
            suppressOpenSave = false;
        }
        RememberOpenWindows();
        RememberTabGroups();
    }

    private void RememberOpenWindows()
    {
        if (suppressOpenSave || !Context.IsWorldReady)
            return;
        try
        {
            long farmerId = Game1.player.UniqueMultiplayerID;
            List<WindowOpenState> current = windows
                .Where(window => window.IsValid && persistentApps.ContainsKey(window.Id))
                .Select(window => new WindowOpenState { Id = window.Id, IsMinimized = window.IsMinimized })
                .ToList();
            if (config.OpenWindows.TryGetValue(farmerId, out List<WindowOpenState>? saved) && saved != null
                && saved.Count == current.Count && saved.Zip(current).All(pair =>
                    pair.First.Id == pair.Second.Id && pair.First.IsMinimized == pair.Second.IsMinimized))
                return;
            config.OpenWindows[farmerId] = current;
            saveConfig();
        }
        catch { }
    }

    private void RememberTabGroups()
    {
        if (suppressOpenSave || !Context.IsWorldReady)
            return;
        try
        {
            long farmerId = Game1.player.UniqueMultiplayerID;
            var current = new List<TabGroupState>();
            foreach (WindowTabGroup group in tabGroups)
            {
                if (group.Tabs.Count < 2)
                    continue;
                if (group.Tabs.Any(member => !member.IsValid || !windows.Contains(member)))
                    continue;
                current.Add(new TabGroupState
                {
                    WindowIds = group.Tabs.Select(member => member.Id).ToList(),
                    ActiveId = group.Active.Id
                });
            }
            if (config.WindowTabGroups.TryGetValue(farmerId, out List<TabGroupState>? saved) && saved != null
                && saved.Count == current.Count && saved.Zip(current).All(pair =>
                    string.Equals(pair.First.ActiveId, pair.Second.ActiveId, StringComparison.Ordinal)
                    && pair.First.WindowIds.Count == pair.Second.WindowIds.Count
                    && pair.First.WindowIds.Zip(pair.Second.WindowIds).All(ids => string.Equals(ids.First, ids.Second, StringComparison.Ordinal))))
                return;
            config.WindowTabGroups[farmerId] = current;
            saveConfig();
        }
        catch { }
    }

    private void RestoreTabGroups(long farmerId)
    {
        if (!config.WindowTabGroups.TryGetValue(farmerId, out List<TabGroupState>? saved) || saved == null)
            return;
        tabGroups.Clear();
        foreach (TabGroupState state in saved.ToArray())
        {
            try
            {
                if (state?.WindowIds == null || state.WindowIds.Count < 2)
                    continue;
                var members = new List<OsWindow>();
                foreach (string id in state.WindowIds)
                {
                    if (string.IsNullOrWhiteSpace(id))
                        continue;
                    OsWindow? window = windows.FirstOrDefault(candidate => candidate.Id == id && !members.Contains(candidate)
                        && FindGroup(candidate) == null && candidate.IsValid);
                    if (window != null)
                        members.Add(window);
                }
                if (members.Count < 2)
                    continue;
                OsWindow active = members.FirstOrDefault(member => string.Equals(member.Id, state.ActiveId, StringComparison.Ordinal)) ?? members[0];
                // Restore runs before the first layout, so member bounds (and GetPlacement) are still empty.
                WindowPlacement? placement = members.Select(member => layouts?.GetValueOrDefault(member.Id))
                    .FirstOrDefault(placement => placement != null);
                var group = new WindowTabGroup(members, active, placement ?? new WindowPlacement { X = 0, Y = 0, Width = 420, Height = 260 });
                // The next draw applies the saved shared placement and syncs member bounds.
                tabGroups.Add(group);
                group.SetActive(active);
                bool minimized = members.All(member => member.IsMinimized);
                if (!minimized && members.Any(member => member.IsMinimized))
                {
                    // A partially minimized restore (e.g. from an older config) heals to visible.
                    foreach (OsWindow member in members)
                        member.IsMinimized = false;
                }
            }
            catch { }
        }
    }

    private void RememberPlacement(OsWindow window)
    {
        WindowPlacement? placement = window.GetPlacement();
        if (layouts == null || placement == null
            || (layouts.TryGetValue(window.Id, out WindowPlacement? previous) && previous == placement))
            return;

        layouts[window.Id] = placement;
        saveConfig();
    }

    private void RememberGroupPlacement(WindowTabGroup group)
    {
        foreach (OsWindow member in group.Tabs)
            RememberPlacement(member);
    }

    private void DissolveGroupIfSingle(WindowTabGroup group)
    {
        if (group.Tabs.Count < 2)
            tabGroups.Remove(group);
    }
}

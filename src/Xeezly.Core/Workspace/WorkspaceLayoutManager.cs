namespace Xeezly.Core.Workspace;

public static class WorkspaceLayoutManager
{
    public const double CompactWidth = 1_200.0;
    public const double ExpandedWidth = 1_600.0;

    public static WorkspaceState ApplyResponsivePolicy(
        WorkspaceState state,
        double windowWidth,
        PanelSide lastActivePanel)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(windowWidth);

        if (windowWidth < CompactWidth)
        {
            return state with
            {
                BrowseMode = ToOverlay(state.BrowseMode),
                RightPanelMode = ToOverlay(state.RightPanelMode),
            };
        }

        if (windowWidth < ExpandedWidth &&
            state.BrowseMode is PanelMode.Docked &&
            state.RightPanelMode is PanelMode.Docked)
        {
            return lastActivePanel switch
            {
                PanelSide.Browse => state with { RightPanelMode = PanelMode.Overlay },
                PanelSide.Right => state with { BrowseMode = PanelMode.Overlay },
                _ => throw new ArgumentOutOfRangeException(nameof(lastActivePanel), lastActivePanel, null),
            };
        }

        return state;
    }

    private static PanelMode ToOverlay(PanelMode mode)
    {
        return mode is PanelMode.Docked ? PanelMode.Overlay : mode;
    }
}

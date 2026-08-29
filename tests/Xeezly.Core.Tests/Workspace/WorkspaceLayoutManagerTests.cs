using Xeezly.Core.Workspace;

namespace Xeezly.Core.Tests.Workspace;

public sealed class WorkspaceLayoutManagerTests
{
    [Fact]
    public void CompactWindowConvertsDockedPanelsToOverlays()
    {
        WorkspaceState state = WorkspaceState.Default
            .ShowBrowse(PanelMode.Docked)
            .ShowRightPanel(RightPanelContent.Inspector, PanelMode.Docked);

        WorkspaceState updated = WorkspaceLayoutManager.ApplyResponsivePolicy(
            state,
            1_100.0,
            PanelSide.Right);

        Assert.Equal(PanelMode.Overlay, updated.BrowseMode);
        Assert.Equal(PanelMode.Overlay, updated.RightPanelMode);
    }

    [Fact]
    public void MediumWindowKeepsOnlyLastActivePanelDocked()
    {
        WorkspaceState state = WorkspaceState.Default
            .ShowBrowse(PanelMode.Docked)
            .ShowRightPanel(RightPanelContent.Inspector, PanelMode.Docked);

        WorkspaceState updated = WorkspaceLayoutManager.ApplyResponsivePolicy(
            state,
            1_400.0,
            PanelSide.Browse);

        Assert.Equal(PanelMode.Docked, updated.BrowseMode);
        Assert.Equal(PanelMode.Overlay, updated.RightPanelMode);
    }

    [Fact]
    public void ExpandedWindowPreservesTwoDockedPanels()
    {
        WorkspaceState state = WorkspaceState.Default
            .ShowBrowse(PanelMode.Docked)
            .ShowRightPanel(RightPanelContent.Inspector, PanelMode.Docked);

        WorkspaceState updated = WorkspaceLayoutManager.ApplyResponsivePolicy(
            state,
            1_800.0,
            PanelSide.Right);

        Assert.Equal(state, updated);
    }
}

using Xeezly.Core.Workspace;

namespace Xeezly.Core.Tests.Workspace;

public sealed class WorkspaceStateTests
{
    [Fact]
    public void ShowingOverlayDoesNotChangeViewport()
    {
        ImageViewportState viewport = ImageViewportState.Default.WithManualZoom(3.0, 80.0, 40.0);
        WorkspaceState state = WorkspaceState.Default with { Viewport = viewport };

        WorkspaceState updated = state
            .ShowBrowse(PanelMode.Overlay)
            .ShowRightPanel(RightPanelContent.Inspector, PanelMode.Overlay);

        Assert.Same(viewport, updated.Viewport);
    }

    [Fact]
    public void SwitchingRightPanelContentPreservesModeAndWidth()
    {
        WorkspaceState inspector = WorkspaceState.Default
            .ResizeRightPanel(500.0)
            .ShowRightPanel(RightPanelContent.Inspector, PanelMode.Docked);

        WorkspaceState toolbox = inspector.ShowRightPanel(
            RightPanelContent.Toolbox,
            inspector.RightPanelMode);

        Assert.Equal(PanelMode.Docked, toolbox.RightPanelMode);
        Assert.Equal(500.0, toolbox.RightPanelWidth);
        Assert.Equal(RightPanelContent.Toolbox, toolbox.RightPanelContent);
    }

    [Theory]
    [InlineData(100.0, 280.0)]
    [InlineData(400.0, 400.0)]
    [InlineData(800.0, 520.0)]
    public void ResizeBrowseClampsSupportedWidth(double requested, double expected)
    {
        WorkspaceState state = WorkspaceState.Default.ResizeBrowse(requested);

        Assert.Equal(expected, state.BrowseWidth);
    }
}

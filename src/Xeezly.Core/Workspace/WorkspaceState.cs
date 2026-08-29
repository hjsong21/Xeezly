namespace Xeezly.Core.Workspace;

public sealed record WorkspaceState
{
    public const double DefaultBrowseWidth = 360.0;
    public const double DefaultRightPanelWidth = 420.0;

    public static WorkspaceState Default { get; } = new();

    public ImageViewportState Viewport { get; init; } = ImageViewportState.Default;

    public PanelMode BrowseMode { get; init; } = PanelMode.Hidden;

    public RightPanelContent RightPanelContent { get; init; } = RightPanelContent.None;

    public PanelMode RightPanelMode { get; init; } = PanelMode.Hidden;

    public double BrowseWidth { get; init; } = DefaultBrowseWidth;

    public double RightPanelWidth { get; init; } = DefaultRightPanelWidth;

    public bool IsThumbnailStripVisible { get; init; }

    public bool IsFullscreen { get; init; }

    public WorkspaceState ShowBrowse(PanelMode mode)
    {
        EnsureVisibleMode(mode);
        return this with { BrowseMode = mode };
    }

    public WorkspaceState HideBrowse()
    {
        return this with { BrowseMode = PanelMode.Hidden };
    }

    public WorkspaceState ShowRightPanel(RightPanelContent content, PanelMode mode)
    {
        if (content is RightPanelContent.None)
        {
            throw new ArgumentOutOfRangeException(nameof(content), content, "A visible right panel requires content.");
        }

        EnsureVisibleMode(mode);
        return this with
        {
            RightPanelContent = content,
            RightPanelMode = mode,
        };
    }

    public WorkspaceState HideRightPanel()
    {
        return this with
        {
            RightPanelContent = RightPanelContent.None,
            RightPanelMode = PanelMode.Hidden,
        };
    }

    public WorkspaceState ResizeBrowse(double width)
    {
        return this with { BrowseWidth = Math.Clamp(width, 280.0, 520.0) };
    }

    public WorkspaceState ResizeRightPanel(double width)
    {
        return this with { RightPanelWidth = Math.Clamp(width, 340.0, 560.0) };
    }

    private static void EnsureVisibleMode(PanelMode mode)
    {
        if (mode is PanelMode.Hidden)
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "A visible panel cannot use Hidden mode.");
        }
    }
}

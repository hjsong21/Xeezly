namespace Xeezly.Core.Workspace;

public sealed record ImageViewportState
{
    public const double MinimumZoomFactor = 0.05;
    public const double MaximumZoomFactor = 32.0;

    public static ImageViewportState Default { get; } = new();

    public ZoomMode ZoomMode { get; init; } = ZoomMode.Fit;

    public double ZoomFactor { get; init; } = 1.0;

    public double PanX { get; init; }

    public double PanY { get; init; }

    public int QuarterTurns { get; init; }

    public ImageViewportState WithManualZoom(double zoomFactor, double panX, double panY)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(zoomFactor, MinimumZoomFactor);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(zoomFactor, MaximumZoomFactor);

        return this with
        {
            ZoomMode = ZoomMode.Manual,
            ZoomFactor = zoomFactor,
            PanX = panX,
            PanY = panY,
        };
    }

    public ImageViewportState WithZoomMode(ZoomMode zoomMode)
    {
        return this with
        {
            ZoomMode = zoomMode,
            ZoomFactor = zoomMode is ZoomMode.Actual ? 1.0 : ZoomFactor,
            PanX = zoomMode is ZoomMode.Fit or ZoomMode.Fill ? 0.0 : PanX,
            PanY = zoomMode is ZoomMode.Fit or ZoomMode.Fill ? 0.0 : PanY,
        };
    }

    public ImageViewportState RotateClockwise()
    {
        return this with { QuarterTurns = (QuarterTurns + 1) % 4 };
    }
}

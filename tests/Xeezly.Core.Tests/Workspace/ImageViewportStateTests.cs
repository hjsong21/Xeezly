using Xeezly.Core.Workspace;

namespace Xeezly.Core.Tests.Workspace;

public sealed class ImageViewportStateTests
{
    [Fact]
    public void WithManualZoomPreservesRequestedAnchor()
    {
        ImageViewportState state = ImageViewportState.Default.WithManualZoom(2.5, 120.0, -45.0);

        Assert.Equal(ZoomMode.Manual, state.ZoomMode);
        Assert.Equal(2.5, state.ZoomFactor);
        Assert.Equal(120.0, state.PanX);
        Assert.Equal(-45.0, state.PanY);
    }

    [Theory]
    [InlineData(0.049)]
    [InlineData(32.001)]
    public void WithManualZoomRejectsUnsupportedScale(double zoomFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ImageViewportState.Default.WithManualZoom(zoomFactor, 0.0, 0.0));
    }

    [Fact]
    public void RotateClockwiseNormalizesFullRotation()
    {
        ImageViewportState state = ImageViewportState.Default;

        for (int turn = 0; turn < 4; turn++)
        {
            state = state.RotateClockwise();
        }

        Assert.Equal(0, state.QuarterTurns);
    }
}

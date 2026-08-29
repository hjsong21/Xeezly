using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System.Diagnostics.CodeAnalysis;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.System;
using Xeezly.Controls;
using Xeezly.Core.Navigation;
using Xeezly.Core.Workspace;
using Xeezly.Services;
using ZoomMode = Xeezly.Core.Workspace.ZoomMode;

namespace Xeezly;

public sealed partial class MainPage : Page
{
    private readonly BrowsePanel _browsePanel = new();
    private readonly FolderImageScanner _folderImageScanner = new();
    private readonly ImageLoader _imageLoader = new();
    private readonly InspectorPanel _inspectorPanel = new();
    private readonly ToolboxPanel _toolboxPanel = new();
    private WorkspaceState _state = WorkspaceState.Default;
    private PanelSide _lastActivePanel = PanelSide.Right;
    private ImageSequence? _imageSequence;
    private uint _imagePixelWidth;
    private uint _imagePixelHeight;
    private bool _isPanning;
    private Point _panStartPoint;
    private double _panStartX;
    private double _panStartY;

    public MainPage()
    {
        InitializeComponent();

        _browsePanel.PinRequested += BrowsePanel_PinRequested;
        _browsePanel.CloseRequested += BrowsePanel_CloseRequested;
        _inspectorPanel.PinRequested += RightPanel_PinRequested;
        _inspectorPanel.CloseRequested += RightPanel_CloseRequested;
        _toolboxPanel.PinRequested += RightPanel_PinRequested;
        _toolboxPanel.CloseRequested += RightPanel_CloseRequested;

        RenderWorkspace();
    }

    private async void OpenImageButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.PicturesLibrary,
            ViewMode = PickerViewMode.Thumbnail,
        };

        foreach (string fileType in SupportedImageFormats.FilePickerTypes)
        {
            picker.FileTypeFilter.Add(fileType);
        }

        App app = (App)Application.Current;
        nint windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(app.MainWindow);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, windowHandle);

        StorageFile? file = await picker.PickSingleFileAsync();
        if (file is not null)
        {
            await LoadImageAsync(file, refreshFolderContext: true);
        }
    }

    private void MainPage_DragOver(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            e.DragUIOverride.Caption = "Xeezly에서 이미지 열기";
            e.DragUIOverride.IsContentVisible = true;
        }
    }

    private async void MainPage_Drop(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return;
        }

        IReadOnlyList<IStorageItem> items = await e.DataView.GetStorageItemsAsync();
        StorageFile? file = items
            .OfType<StorageFile>()
            .FirstOrDefault(candidate => IsSupported(candidate.FileType));

        if (file is not null)
        {
            await LoadImageAsync(file, refreshFolderContext: true);
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "The UI boundary must translate decoder and provider failures into a recoverable message.")]
    private async Task LoadImageAsync(StorageFile file, bool refreshFolderContext)
    {
        try
        {
            LoadErrorInfoBar.IsOpen = false;
            ImageLoadResult? result = await _imageLoader.LoadAsync(file);
            if (result is null)
            {
                return;
            }

            ImagePresenter.Source = result.Image;
            ImagePresenter.Visibility = Visibility.Visible;
            EmptyState.Visibility = Visibility.Collapsed;
            FileNameText.Text = result.File.Name;
            DimensionsText.Text = $"{result.PixelWidth:N0} × {result.PixelHeight:N0} · {FormatFileSize(result.FileSize)}";
            _imagePixelWidth = result.PixelWidth;
            _imagePixelHeight = result.PixelHeight;
            _state = _state with { Viewport = _state.Viewport.WithZoomMode(ZoomMode.Fit) };
            ApplyImageTransform();

            if (refreshFolderContext)
            {
                ImageSequence? sequence = await _folderImageScanner.ScanAsync(result.File);
                if (sequence is not null)
                {
                    _imageSequence = sequence;
                }
            }

            UpdateNavigationState();
        }
        catch (Exception exception)
        {
            LoadErrorInfoBar.Message = exception.Message;
            LoadErrorInfoBar.IsOpen = true;
        }
    }

    private static bool IsSupported(string fileType)
    {
        return SupportedImageFormats.Contains(fileType);
    }

    private async void PreviousImageButton_Click(object sender, RoutedEventArgs e)
    {
        await NavigateToAsync(_imageSequence?.MovePrevious());
    }

    private async void NextImageButton_Click(object sender, RoutedEventArgs e)
    {
        await NavigateToAsync(_imageSequence?.MoveNext());
    }

    private async void MainPage_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        switch (e.Key)
        {
            case VirtualKey.Add:
                ZoomAtCenter(1.2);
                e.Handled = true;
                return;
            case VirtualKey.Subtract:
                ZoomAtCenter(1.0 / 1.2);
                e.Handled = true;
                return;
            case VirtualKey.Number0:
                SetFitMode();
                e.Handled = true;
                return;
            case VirtualKey.Number1:
                SetActualSizeMode();
                e.Handled = true;
                return;
            case VirtualKey.R:
                RotateClockwise();
                e.Handled = true;
                return;
        }

        string? path = e.Key switch
        {
            VirtualKey.Left or VirtualKey.PageUp => _imageSequence?.MovePrevious(),
            VirtualKey.Right or VirtualKey.PageDown => _imageSequence?.MoveNext(),
            VirtualKey.Home => _imageSequence?.MoveFirst(),
            VirtualKey.End => _imageSequence?.MoveLast(),
            _ => null,
        };

        if (path is not null)
        {
            e.Handled = true;
            await NavigateToAsync(path);
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Navigation failures must remain recoverable when files change after a folder scan.")]
    private async Task NavigateToAsync(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            StorageFile file = await StorageFile.GetFileFromPathAsync(path);
            await LoadImageAsync(file, refreshFolderContext: false);
        }
        catch (Exception exception)
        {
            LoadErrorInfoBar.Message = exception.Message;
            LoadErrorInfoBar.IsOpen = true;
            UpdateNavigationState();
        }
    }

    private void UpdateNavigationState()
    {
        int count = _imageSequence?.Count ?? 0;
        int index = _imageSequence?.CurrentIndex ?? -1;

        PreviousImageButton.IsEnabled = index > 0;
        NextImageButton.IsEnabled = index >= 0 && index < count - 1;
        PositionText.Text = index >= 0 ? $"{index + 1:N0} / {count:N0}" : "0 / 0";
    }

    private void ZoomOutButton_Click(object sender, RoutedEventArgs e)
    {
        ZoomAtCenter(1.0 / 1.2);
    }

    private void ZoomInButton_Click(object sender, RoutedEventArgs e)
    {
        ZoomAtCenter(1.2);
    }

    private void FitButton_Click(object sender, RoutedEventArgs e)
    {
        SetFitMode();
    }

    private void ActualSizeButton_Click(object sender, RoutedEventArgs e)
    {
        SetActualSizeMode();
    }

    private void RotateButton_Click(object sender, RoutedEventArgs e)
    {
        RotateClockwise();
    }

    private void ImageCanvas_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        if (ImagePresenter.Source is null)
        {
            return;
        }

        var point = e.GetCurrentPoint(ImageCanvas);
        double multiplier = point.Properties.MouseWheelDelta > 0 ? 1.1 : 1.0 / 1.1;
        SetManualZoom(GetEffectiveZoom() * multiplier, point.Position);
        e.Handled = true;
    }

    private void ImageCanvas_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(ImageCanvas);
        if (ImagePresenter.Source is null ||
            (!point.Properties.IsLeftButtonPressed && !point.Properties.IsMiddleButtonPressed))
        {
            return;
        }

        _isPanning = ImageCanvas.CapturePointer(e.Pointer);
        _panStartPoint = point.Position;
        _panStartX = _state.Viewport.PanX;
        _panStartY = _state.Viewport.PanY;
        e.Handled = _isPanning;
    }

    private void ImageCanvas_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_isPanning)
        {
            return;
        }

        Point position = e.GetCurrentPoint(ImageCanvas).Position;
        double panX = _panStartX + position.X - _panStartPoint.X;
        double panY = _panStartY + position.Y - _panStartPoint.Y;
        _state = _state with
        {
            Viewport = _state.Viewport.WithManualZoom(GetEffectiveZoom(), panX, panY),
        };
        ApplyImageTransform();
        e.Handled = true;
    }

    private void ImageCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_isPanning)
        {
            return;
        }

        _isPanning = false;
        ImageCanvas.ReleasePointerCapture(e.Pointer);
        e.Handled = true;
    }

    private void ImageCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_state.Viewport.ZoomMode is ZoomMode.Fit or ZoomMode.Fill or ZoomMode.Actual)
        {
            ApplyImageTransform();
        }
    }

    private void ZoomAtCenter(double multiplier)
    {
        var center = new Point(ImageCanvas.ActualWidth / 2.0, ImageCanvas.ActualHeight / 2.0);
        SetManualZoom(GetEffectiveZoom() * multiplier, center);
    }

    private void SetManualZoom(double requestedZoom, Point anchor)
    {
        if (ImagePresenter.Source is null)
        {
            return;
        }

        double currentZoom = GetEffectiveZoom();
        if (currentZoom <= 0.0)
        {
            return;
        }
        double zoom = Math.Clamp(
            requestedZoom,
            ImageViewportState.MinimumZoomFactor,
            ImageViewportState.MaximumZoomFactor);
        double ratio = zoom / currentZoom;
        double centerX = ImageCanvas.ActualWidth / 2.0;
        double centerY = ImageCanvas.ActualHeight / 2.0;
        double panX = anchor.X - centerX - ((anchor.X - centerX - _state.Viewport.PanX) * ratio);
        double panY = anchor.Y - centerY - ((anchor.Y - centerY - _state.Viewport.PanY) * ratio);

        _state = _state with
        {
            Viewport = _state.Viewport.WithManualZoom(zoom, panX, panY),
        };
        ApplyImageTransform();
    }

    private void SetFitMode()
    {
        _state = _state with { Viewport = _state.Viewport.WithZoomMode(ZoomMode.Fit) };
        ApplyImageTransform();
    }

    private void SetActualSizeMode()
    {
        _state = _state with
        {
            Viewport = _state.Viewport with
            {
                ZoomMode = ZoomMode.Actual,
                ZoomFactor = 1.0,
                PanX = 0.0,
                PanY = 0.0,
            },
        };
        ApplyImageTransform();
    }

    private void RotateClockwise()
    {
        _state = _state with { Viewport = _state.Viewport.RotateClockwise() };
        ApplyImageTransform();
    }

    private void ApplyImageTransform()
    {
        if (ImagePresenter.Source is null)
        {
            return;
        }

        double fitScale = GetFitScale();
        double effectiveZoom = GetEffectiveZoom();
        double renderScale = fitScale > 0.0 ? effectiveZoom / fitScale : 1.0;

        ImageTransform.ScaleX = renderScale;
        ImageTransform.ScaleY = renderScale;
        ImageTransform.TranslateX = _state.Viewport.PanX;
        ImageTransform.TranslateY = _state.Viewport.PanY;
        ImageTransform.Rotation = _state.Viewport.QuarterTurns * 90.0;
        ZoomText.Text = _state.Viewport.ZoomMode is ZoomMode.Fit
            ? $"{effectiveZoom:P0} 맞춤"
            : $"{effectiveZoom:P0}";
    }

    private double GetEffectiveZoom()
    {
        return _state.Viewport.ZoomMode switch
        {
            ZoomMode.Fit => GetFitScale(),
            ZoomMode.Fill => GetFillScale(),
            ZoomMode.Actual => 1.0,
            ZoomMode.Manual => _state.Viewport.ZoomFactor,
            _ => throw new InvalidOperationException("Unknown zoom mode."),
        };
    }

    private double GetFitScale()
    {
        (double width, double height) = GetOrientedImageSize();
        return width <= 0.0 || height <= 0.0
            ? 1.0
            : Math.Min(ImageCanvas.ActualWidth / width, ImageCanvas.ActualHeight / height);
    }

    private double GetFillScale()
    {
        (double width, double height) = GetOrientedImageSize();
        return width <= 0.0 || height <= 0.0
            ? 1.0
            : Math.Max(ImageCanvas.ActualWidth / width, ImageCanvas.ActualHeight / height);
    }

    private (double Width, double Height) GetOrientedImageSize()
    {
        return _state.Viewport.QuarterTurns % 2 == 0
            ? (_imagePixelWidth, _imagePixelHeight)
            : (_imagePixelHeight, _imagePixelWidth);
    }

    private static string FormatFileSize(ulong bytes)
    {
        const double kilobyte = 1024.0;
        const double megabyte = kilobyte * 1024.0;
        const double gigabyte = megabyte * 1024.0;

        return bytes switch
        {
            >= (ulong)gigabyte => $"{bytes / gigabyte:0.##} GB",
            >= (ulong)megabyte => $"{bytes / megabyte:0.##} MB",
            >= (ulong)kilobyte => $"{bytes / kilobyte:0.##} KB",
            _ => $"{bytes} B",
        };
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        _lastActivePanel = PanelSide.Browse;
        _state = _state.BrowseMode is PanelMode.Hidden
            ? _state.ShowBrowse(PanelMode.Overlay)
            : _state.HideBrowse();
        RenderWorkspace();
    }

    private void InspectorButton_Click(object sender, RoutedEventArgs e)
    {
        ToggleRightPanel(RightPanelContent.Inspector);
    }

    private void ToolboxButton_Click(object sender, RoutedEventArgs e)
    {
        ToggleRightPanel(RightPanelContent.Toolbox);
    }

    private void BrowsePanel_PinRequested(object? sender, EventArgs e)
    {
        _lastActivePanel = PanelSide.Browse;
        PanelMode targetMode = _state.BrowseMode is PanelMode.Docked
            ? PanelMode.Overlay
            : PanelMode.Docked;
        _state = _state.ShowBrowse(targetMode);
        ApplyResponsivePolicy();
    }

    private void BrowsePanel_CloseRequested(object? sender, EventArgs e)
    {
        _state = _state.HideBrowse();
        RenderWorkspace();
    }

    private void RightPanel_PinRequested(object? sender, EventArgs e)
    {
        _lastActivePanel = PanelSide.Right;
        PanelMode targetMode = _state.RightPanelMode is PanelMode.Docked
            ? PanelMode.Overlay
            : PanelMode.Docked;
        _state = _state.ShowRightPanel(_state.RightPanelContent, targetMode);
        ApplyResponsivePolicy();
    }

    private void RightPanel_CloseRequested(object? sender, EventArgs e)
    {
        _state = _state.HideRightPanel();
        RenderWorkspace();
    }

    private void MainPage_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        ApplyResponsivePolicy();
    }

    private void ToggleRightPanel(RightPanelContent content)
    {
        _lastActivePanel = PanelSide.Right;

        if (_state.RightPanelContent == content && _state.RightPanelMode is not PanelMode.Hidden)
        {
            _state = _state.HideRightPanel();
        }
        else
        {
            PanelMode mode = _state.RightPanelMode is PanelMode.Hidden
                ? PanelMode.Overlay
                : _state.RightPanelMode;
            _state = _state.ShowRightPanel(content, mode);
        }

        RenderWorkspace();
    }

    private void ApplyResponsivePolicy()
    {
        if (WorkspaceRoot.ActualWidth <= 0.0)
        {
            RenderWorkspace();
            return;
        }

        _state = WorkspaceLayoutManager.ApplyResponsivePolicy(
            _state,
            WorkspaceRoot.ActualWidth,
            _lastActivePanel);
        RenderWorkspace();
    }

    private void RenderWorkspace()
    {
        RenderBrowsePanel();
        RenderRightPanel();

        PanelStateText.Text = $"B:{_state.BrowseMode} · R:{_state.RightPanelContent}/{_state.RightPanelMode}";
    }

    private void RenderBrowsePanel()
    {
        Detach(_browsePanel);

        BrowseDockColumn.Width = _state.BrowseMode is PanelMode.Docked
            ? new GridLength(_state.BrowseWidth)
            : new GridLength(0.0);
        BrowseDockHost.Visibility = _state.BrowseMode is PanelMode.Docked
            ? Visibility.Visible
            : Visibility.Collapsed;
        BrowseOverlayHost.Visibility = _state.BrowseMode is PanelMode.Overlay
            ? Visibility.Visible
            : Visibility.Collapsed;
        BrowseOverlayHost.Width = _state.BrowseWidth;

        if (_state.BrowseMode is PanelMode.Docked)
        {
            BrowseDockHost.Children.Add(_browsePanel);
        }
        else if (_state.BrowseMode is PanelMode.Overlay)
        {
            BrowseOverlayHost.Children.Add(_browsePanel);
        }
    }

    private void RenderRightPanel()
    {
        Detach(_inspectorPanel);
        Detach(_toolboxPanel);

        RightDockColumn.Width = _state.RightPanelMode is PanelMode.Docked
            ? new GridLength(_state.RightPanelWidth)
            : new GridLength(0.0);
        RightDockHost.Visibility = _state.RightPanelMode is PanelMode.Docked
            ? Visibility.Visible
            : Visibility.Collapsed;
        RightOverlayHost.Visibility = _state.RightPanelMode is PanelMode.Overlay
            ? Visibility.Visible
            : Visibility.Collapsed;
        RightOverlayHost.Width = _state.RightPanelWidth;

        FrameworkElement? content = _state.RightPanelContent switch
        {
            RightPanelContent.Inspector => _inspectorPanel,
            RightPanelContent.Toolbox => _toolboxPanel,
            _ => null,
        };

        if (content is null)
        {
            return;
        }

        if (_state.RightPanelMode is PanelMode.Docked)
        {
            RightDockHost.Children.Add(content);
        }
        else if (_state.RightPanelMode is PanelMode.Overlay)
        {
            RightOverlayHost.Children.Add(content);
        }
    }

    private static void Detach(FrameworkElement element)
    {
        if (element.Parent is Panel parent)
        {
            parent.Children.Remove(element);
        }
    }
}

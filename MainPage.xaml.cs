using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Diagnostics.CodeAnalysis;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;
using Xeezly.Controls;
using Xeezly.Core.Workspace;
using Xeezly.Services;

namespace Xeezly;

public sealed partial class MainPage : Page
{
    private static readonly string[] SupportedFileTypes =
    [
        ".jpg",
        ".jpeg",
        ".png",
        ".bmp",
        ".gif",
        ".tif",
        ".tiff",
        ".ico",
        ".jxr",
    ];

    private readonly BrowsePanel _browsePanel = new();
    private readonly ImageLoader _imageLoader = new();
    private readonly InspectorPanel _inspectorPanel = new();
    private readonly ToolboxPanel _toolboxPanel = new();
    private WorkspaceState _state = WorkspaceState.Default;
    private PanelSide _lastActivePanel = PanelSide.Right;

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

        foreach (string fileType in SupportedFileTypes)
        {
            picker.FileTypeFilter.Add(fileType);
        }

        App app = (App)Application.Current;
        nint windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(app.MainWindow);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, windowHandle);

        StorageFile? file = await picker.PickSingleFileAsync();
        if (file is not null)
        {
            await LoadImageAsync(file);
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
            await LoadImageAsync(file);
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "The UI boundary must translate decoder and provider failures into a recoverable message.")]
    private async Task LoadImageAsync(StorageFile file)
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
        }
        catch (Exception exception)
        {
            LoadErrorInfoBar.Message = exception.Message;
            LoadErrorInfoBar.IsOpen = true;
        }
    }

    private static bool IsSupported(string fileType)
    {
        return SupportedFileTypes.Contains(fileType, StringComparer.OrdinalIgnoreCase);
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

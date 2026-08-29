using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xeezly.Controls;
using Xeezly.Core.Workspace;

namespace Xeezly;

public sealed partial class MainPage : Page
{
    private readonly BrowsePanel _browsePanel = new();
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

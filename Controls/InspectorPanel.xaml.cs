using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Xeezly.Controls;

public sealed partial class InspectorPanel : UserControl
{
    public InspectorPanel()
    {
        InitializeComponent();
    }

    public event EventHandler? PinRequested;

    public event EventHandler? CloseRequested;

    private void PinButton_Click(object sender, RoutedEventArgs e)
    {
        PinRequested?.Invoke(this, EventArgs.Empty);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}

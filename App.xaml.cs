using Microsoft.UI.Xaml;

namespace Xeezly;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    internal MainWindow MainWindow { get; private set; } = null!;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        MainWindow = new MainWindow();
        MainWindow.Activate();
    }
}

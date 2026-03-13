using System.IO;
using System.Windows;
using ModernVpn.Core.Services;
using ModernVpn.Desktop.ViewModels;
using ModernVpn.Infrastructure.Configuration;
using ModernVpn.Infrastructure.Proxy;
using ModernVpn.Infrastructure.Tunnel;

namespace ModernVpn.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        var appDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ModernVpnClient");

        var configurationStore = new JsonConfigurationStore(Path.Combine(appDirectory, "config.json"));
        var tunnelEngine = new CoreProcessTunnelEngine(Path.Combine(appDirectory, "runtime"));
        var systemProxyManager = new WindowsSystemProxyManager();
        var transparentProxyManager = new WindowsTransparentProxyManager();
        var routingEngine = new RoutingEngine();
        var orchestrator = new VpnOrchestrator(tunnelEngine, systemProxyManager, transparentProxyManager);

        _viewModel = new MainWindowViewModel(configurationStore, orchestrator, routingEngine);
        DataContext = _viewModel;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
    }
}

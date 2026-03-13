using ModernVpn.Core.Abstractions;
using ModernVpn.Core.Models;

namespace ModernVpn.Core.Services;

public sealed class VpnOrchestrator
{
    private readonly ITunnelEngine _tunnelEngine;
    private readonly ISystemProxyManager _systemProxyManager;
    private readonly ITransparentProxyManager _transparentProxyManager;

    public VpnOrchestrator(
        ITunnelEngine tunnelEngine,
        ISystemProxyManager systemProxyManager,
        ITransparentProxyManager transparentProxyManager)
    {
        _tunnelEngine = tunnelEngine;
        _systemProxyManager = systemProxyManager;
        _transparentProxyManager = transparentProxyManager;
    }

    public bool IsRunning => _tunnelEngine.IsRunning;
    public string LastGeneratedConfigPath => _tunnelEngine.LastGeneratedConfigPath;

    public async Task StartAsync(ClientConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var profile = configuration.GetActiveProfile();
        if (profile is null)
        {
            throw new InvalidOperationException("Active VLESS profile is not selected.");
        }

        await _tunnelEngine.StartAsync(profile, configuration.Routing, configuration.Dns, configuration.Runtime, cancellationToken);

        if (!configuration.Runtime.StartCoreProcess)
        {
            await _systemProxyManager.DisableAsync(cancellationToken);
            await _transparentProxyManager.DisableAsync(cancellationToken);
            return;
        }

        if (configuration.Routing.EnableSystemProxyMode)
        {
            await _systemProxyManager.EnableAsync(configuration.Routing.LocalSystemProxyEndpoint, cancellationToken);
        }
        else
        {
            await _systemProxyManager.DisableAsync(cancellationToken);
        }

        if (configuration.Routing.EnableTransparentProxyForApps)
        {
            await _transparentProxyManager.EnableAsync(configuration.Routing.ApplicationRules, cancellationToken);
        }
        else
        {
            await _transparentProxyManager.DisableAsync(cancellationToken);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await _transparentProxyManager.DisableAsync(cancellationToken);
        await _systemProxyManager.DisableAsync(cancellationToken);
        await _tunnelEngine.StopAsync(cancellationToken);
    }
}

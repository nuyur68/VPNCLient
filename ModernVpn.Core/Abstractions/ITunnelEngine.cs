using ModernVpn.Core.Models;

namespace ModernVpn.Core.Abstractions;

public interface ITunnelEngine
{
    string Name { get; }
    bool IsRunning { get; }
    string LastGeneratedConfigPath { get; }
    Task StartAsync(
        VlessProfile profile,
        RoutingSettings routingSettings,
        DnsSettings dnsSettings,
        TunnelRuntimeSettings runtimeSettings,
        CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
}

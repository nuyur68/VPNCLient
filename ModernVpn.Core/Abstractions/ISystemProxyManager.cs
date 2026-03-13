namespace ModernVpn.Core.Abstractions;

public interface ISystemProxyManager
{
    bool IsEnabled { get; }
    string? CurrentEndpoint { get; }
    Task EnableAsync(string endpoint, CancellationToken cancellationToken = default);
    Task DisableAsync(CancellationToken cancellationToken = default);
}

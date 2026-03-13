using ModernVpn.Core.Models;

namespace ModernVpn.Core.Abstractions;

public interface ITransparentProxyManager
{
    bool IsEnabled { get; }
    Task EnableAsync(IEnumerable<ApplicationRouteRule> applicationRules, CancellationToken cancellationToken = default);
    Task DisableAsync(CancellationToken cancellationToken = default);
}

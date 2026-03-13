using ModernVpn.Core.Abstractions;
using ModernVpn.Core.Models;

namespace ModernVpn.Infrastructure.Proxy;

public sealed class WindowsTransparentProxyManager : ITransparentProxyManager
{
    private readonly List<ApplicationRouteRule> _activeRules = new();

    public bool IsEnabled { get; private set; }
    public IReadOnlyList<ApplicationRouteRule> ActiveRules => _activeRules;

    public Task EnableAsync(IEnumerable<ApplicationRouteRule> applicationRules, CancellationToken cancellationToken = default)
    {
        _activeRules.Clear();
        _activeRules.AddRange(applicationRules.Where(x => x.Enabled));

        // Integration point for WinDivert/WFP driver orchestration.
        IsEnabled = true;
        return Task.CompletedTask;
    }

    public Task DisableAsync(CancellationToken cancellationToken = default)
    {
        _activeRules.Clear();
        IsEnabled = false;
        return Task.CompletedTask;
    }
}

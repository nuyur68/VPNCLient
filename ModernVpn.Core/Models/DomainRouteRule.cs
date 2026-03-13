namespace ModernVpn.Core.Models;

public sealed class DomainRouteRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Pattern { get; set; } = string.Empty;
    public DomainMatchType MatchType { get; set; } = DomainMatchType.Suffix;
    public RouteAction Action { get; set; } = RouteAction.Tunnel;
    public int Priority { get; set; } = 100;
    public bool Enabled { get; set; } = true;
    public string Note { get; set; } = string.Empty;
}

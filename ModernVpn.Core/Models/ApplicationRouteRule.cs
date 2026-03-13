namespace ModernVpn.Core.Models;

public sealed class ApplicationRouteRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Value { get; set; } = string.Empty;
    public AppMatchType MatchType { get; set; } = AppMatchType.ProcessName;
    public RouteAction Action { get; set; } = RouteAction.Tunnel;
    public int Priority { get; set; } = 100;
    public bool Enabled { get; set; } = true;
    public string Note { get; set; } = string.Empty;
}

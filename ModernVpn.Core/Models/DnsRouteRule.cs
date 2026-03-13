namespace ModernVpn.Core.Models;

public sealed class DnsRouteRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Pattern { get; set; } = string.Empty;
    public DomainMatchType MatchType { get; set; } = DomainMatchType.Suffix;
    public DnsResolutionPath ResolutionPath { get; set; } = DnsResolutionPath.TunnelResolver;
    public int Priority { get; set; } = 100;
    public bool Enabled { get; set; } = true;
    public string Note { get; set; } = string.Empty;
}

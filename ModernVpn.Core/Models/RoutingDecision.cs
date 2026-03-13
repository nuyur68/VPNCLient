namespace ModernVpn.Core.Models;

public sealed class RoutingDecision
{
    public RouteAction Action { get; set; }
    public DnsResolutionPath DnsPath { get; set; }
    public Guid? MatchedRuleId { get; set; }
    public string Reason { get; set; } = string.Empty;

    public static RoutingDecision Create(RouteAction action, DnsResolutionPath dnsPath, string reason, Guid? matchedRuleId = null)
        => new()
        {
            Action = action,
            DnsPath = dnsPath,
            Reason = reason,
            MatchedRuleId = matchedRuleId
        };
}

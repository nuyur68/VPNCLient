namespace ModernVpn.Core.Models;

public sealed class RoutingSettings
{
    public RouteAction DefaultAction { get; set; } = RouteAction.Direct;
    public DnsResolutionPath DefaultDnsPath { get; set; } = DnsResolutionPath.System;
    public bool EnableSystemProxyMode { get; set; } = true;
    public bool EnableTransparentProxyForApps { get; set; }
    public string LocalSystemProxyEndpoint { get; set; } = "127.0.0.1:10808";
    public bool PreferDirectForRussianDomains { get; set; } = true;
    public List<DomainRouteRule> DomainRules { get; set; } = new();
    public List<ApplicationRouteRule> ApplicationRules { get; set; } = new();
    public List<DnsRouteRule> DnsRules { get; set; } = new();
}

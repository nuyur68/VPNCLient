using ModernVpn.Core.Models;

namespace ModernVpn.Core.Services;

public static class RoutingPresetFactory
{
    public static ClientConfiguration CreateDefault()
    {
        var configuration = new ClientConfiguration();
        configuration.Routing = new RoutingSettings
        {
            DefaultAction = RouteAction.Direct,
            DefaultDnsPath = DnsResolutionPath.System,
            EnableSystemProxyMode = true,
            EnableTransparentProxyForApps = false,
            PreferDirectForRussianDomains = true,
            LocalSystemProxyEndpoint = "127.0.0.1:10808"
        };

        configuration.Routing.DomainRules.AddRange(new[]
        {
            new DomainRouteRule
            {
                Pattern = "instagram.com",
                MatchType = DomainMatchType.Suffix,
                Action = RouteAction.Tunnel,
                Priority = 10,
                Note = "Example blocked domain"
            },
            new DomainRouteRule
            {
                Pattern = "facebook.com",
                MatchType = DomainMatchType.Suffix,
                Action = RouteAction.Tunnel,
                Priority = 20,
                Note = "Example blocked domain"
            },
            new DomainRouteRule
            {
                Pattern = "gosuslugi.ru",
                MatchType = DomainMatchType.Suffix,
                Action = RouteAction.Direct,
                Priority = 5,
                Note = "Critical RU service"
            }
        });

        configuration.Routing.DnsRules.AddRange(new[]
        {
            new DnsRouteRule
            {
                Pattern = "instagram.com",
                MatchType = DomainMatchType.Suffix,
                ResolutionPath = DnsResolutionPath.TunnelResolver,
                Priority = 10
            },
            new DnsRouteRule
            {
                Pattern = ".ru",
                MatchType = DomainMatchType.Suffix,
                ResolutionPath = DnsResolutionPath.DirectResolver,
                Priority = 20
            }
        });

        configuration.Profiles.Add(new VlessProfile
        {
            Name = "Demo VLESS",
            Address = "example-vless-host.com",
            Port = 443,
            Uuid = "00000000-0000-0000-0000-000000000000",
            Security = "tls",
            Transport = "tcp",
            Sni = "example-vless-host.com"
        });

        configuration.ActiveProfileId = configuration.Profiles[0].Id;
        configuration.Runtime = new TunnelRuntimeSettings
        {
            BackendType = TunnelBackendType.Xray,
            StartCoreProcess = false,
            LocalSocksPort = 10808,
            LocalHttpPort = 10809
        };

        return configuration;
    }
}

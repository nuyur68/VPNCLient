using System.Text.Json;
using ModernVpn.Core.Models;

namespace ModernVpn.Infrastructure.Tunnel;

public static class XrayConfigComposer
{
    public static string Compose(VlessProfile profile, RoutingSettings routing, DnsSettings dns, TunnelRuntimeSettings runtime)
    {
        var routingRules = BuildRoutingRules(routing);

        var config = new
        {
            log = new { loglevel = "warning" },
            inbounds = new object[]
            {
                new
                {
                    tag = "socks-in",
                    port = runtime.LocalSocksPort,
                    listen = "127.0.0.1",
                    protocol = "socks",
                    settings = new { auth = "noauth", udp = true }
                },
                new
                {
                    tag = "http-in",
                    port = runtime.LocalHttpPort,
                    listen = "127.0.0.1",
                    protocol = "http"
                }
            },
            outbounds = new object[]
            {
                new
                {
                    tag = "proxy",
                    protocol = "vless",
                    settings = new
                    {
                        vnext = new object[]
                        {
                            new
                            {
                                address = profile.Address,
                                port = profile.Port,
                                users = new object[]
                                {
                                    new
                                    {
                                        id = profile.Uuid,
                                        encryption = profile.Encryption,
                                        flow = string.IsNullOrWhiteSpace(profile.Flow) ? null : profile.Flow
                                    }
                                }
                            }
                        }
                    },
                    streamSettings = new
                    {
                        network = profile.Transport,
                        security = profile.Security,
                        tlsSettings = profile.Security.Equals("tls", StringComparison.OrdinalIgnoreCase)
                            ? new
                            {
                                serverName = profile.Sni,
                                allowInsecure = profile.AllowInsecure
                            }
                            : null,
                        realitySettings = !string.IsNullOrWhiteSpace(profile.PublicKey)
                            ? new
                            {
                                publicKey = profile.PublicKey,
                                shortId = profile.ShortId,
                                serverName = profile.Sni
                            }
                            : null
                    }
                },
                new { tag = "direct", protocol = "freedom" },
                new { tag = "block", protocol = "blackhole" }
            },
            dns = new
            {
                servers = new object[]
                {
                    dns.DirectResolver,
                    dns.UseDohForTunnel ? dns.DohTemplate : dns.TunnelResolver
                }
            },
            routing = new
            {
                domainStrategy = "AsIs",
                rules = routingRules
            }
        };

        return JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });
    }

    private static List<object> BuildRoutingRules(RoutingSettings routing)
    {
        var rules = new List<object>();

        foreach (var rule in routing.DomainRules.Where(x => x.Enabled).OrderBy(x => x.Priority))
        {
            rules.Add(new
            {
                type = "field",
                domain = new[] { ToXrayDomainExpression(rule.Pattern, rule.MatchType) },
                outboundTag = rule.Action == RouteAction.Tunnel ? "proxy" : "direct"
            });
        }

        if (routing.PreferDirectForRussianDomains)
        {
            rules.Add(new
            {
                type = "field",
                domain = new[] { "geosite:category-gov-ru", "regexp:.*\\.ru$", "regexp:.*\\.xn--p1ai$" },
                outboundTag = "direct"
            });
        }

        rules.Add(new
        {
            type = "field",
            outboundTag = routing.DefaultAction == RouteAction.Tunnel ? "proxy" : "direct"
        });

        return rules;
    }

    private static string ToXrayDomainExpression(string pattern, DomainMatchType matchType)
    {
        var cleaned = pattern.Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return "regexp:^$";
        }

        return matchType switch
        {
            DomainMatchType.Exact => $"full:{cleaned.TrimStart('.')}",
            DomainMatchType.Suffix => $"domain:{cleaned.TrimStart('.')}",
            DomainMatchType.Wildcard => $"regexp:{cleaned.Replace(".", "\\.").Replace("*", ".*")}",
            _ => $"domain:{cleaned.TrimStart('.')}"
        };
    }
}

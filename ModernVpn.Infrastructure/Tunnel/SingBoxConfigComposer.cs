using System.Text.Json;
using System.Text.RegularExpressions;
using ModernVpn.Core.Models;

namespace ModernVpn.Infrastructure.Tunnel;

public static class SingBoxConfigComposer
{
    public static string Compose(VlessProfile profile, RoutingSettings routing, DnsSettings dns, TunnelRuntimeSettings runtime)
    {
        var config = new Dictionary<string, object?>
        {
            ["log"] = new Dictionary<string, object?>
            {
                ["level"] = "warn"
            },
            ["dns"] = BuildDns(dns, routing),
            ["inbounds"] = BuildInbounds(runtime),
            ["outbounds"] = BuildOutbounds(profile),
            ["route"] = BuildRoute(routing)
        };

        return JsonSerializer.Serialize(
            config,
            new JsonSerializerOptions
            {
                WriteIndented = true,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            });
    }

    private static object BuildDns(DnsSettings dns, RoutingSettings routing)
    {
        var servers = new List<Dictionary<string, object?>>
        {
            new()
            {
                ["tag"] = "system-dns",
                ["address"] = "local"
            },
            new()
            {
                ["tag"] = "direct-dns",
                ["address"] = dns.DirectResolver,
                ["detour"] = "direct"
            },
            new()
            {
                ["tag"] = "tunnel-dns",
                ["address"] = dns.UseDohForTunnel ? dns.DohTemplate : dns.TunnelResolver,
                ["detour"] = "proxy"
            }
        };

        var rules = new List<Dictionary<string, object?>>();
        foreach (var rule in routing.DnsRules.Where(x => x.Enabled).OrderBy(x => x.Priority))
        {
            var dnsRule = CreateDomainSelector(rule.Pattern, rule.MatchType);
            dnsRule["server"] = rule.ResolutionPath switch
            {
                DnsResolutionPath.System => "system-dns",
                DnsResolutionPath.DirectResolver => "direct-dns",
                _ => "tunnel-dns"
            };

            rules.Add(dnsRule);
        }

        if (routing.PreferDirectForRussianDomains)
        {
            rules.Add(new Dictionary<string, object?>
            {
                ["domain_suffix"] = new[] { "ru", "xn--p1ai", "su" },
                ["server"] = "direct-dns"
            });
        }

        return new Dictionary<string, object?>
        {
            ["servers"] = servers,
            ["rules"] = rules,
            ["final"] = "system-dns"
        };
    }

    private static object BuildInbounds(TunnelRuntimeSettings runtime)
    {
        return new object[]
        {
            new Dictionary<string, object?>
            {
                ["type"] = "socks",
                ["tag"] = "socks-in",
                ["listen"] = "127.0.0.1",
                ["listen_port"] = runtime.LocalSocksPort
            },
            new Dictionary<string, object?>
            {
                ["type"] = "http",
                ["tag"] = "http-in",
                ["listen"] = "127.0.0.1",
                ["listen_port"] = runtime.LocalHttpPort
            }
        };
    }

    private static object BuildOutbounds(VlessProfile profile)
    {
        var proxy = new Dictionary<string, object?>
        {
            ["type"] = "vless",
            ["tag"] = "proxy",
            ["server"] = profile.Address,
            ["server_port"] = profile.Port,
            ["uuid"] = profile.Uuid,
            ["packet_encoding"] = "xudp",
            ["flow"] = string.IsNullOrWhiteSpace(profile.Flow) ? null : profile.Flow
        };

        var tlsEnabled = profile.Security.Equals("tls", StringComparison.OrdinalIgnoreCase)
            || !string.IsNullOrWhiteSpace(profile.PublicKey);

        proxy["tls"] = new Dictionary<string, object?>
        {
            ["enabled"] = tlsEnabled,
            ["server_name"] = string.IsNullOrWhiteSpace(profile.Sni) ? profile.Address : profile.Sni,
            ["insecure"] = profile.AllowInsecure,
            ["reality"] = string.IsNullOrWhiteSpace(profile.PublicKey)
                ? null
                : new Dictionary<string, object?>
                {
                    ["enabled"] = true,
                    ["public_key"] = profile.PublicKey,
                    ["short_id"] = profile.ShortId
                }
        };

        if (profile.Transport.Equals("ws", StringComparison.OrdinalIgnoreCase))
        {
            proxy["transport"] = new Dictionary<string, object?>
            {
                ["type"] = "ws",
                ["path"] = string.IsNullOrWhiteSpace(profile.Path) ? "/" : profile.Path,
                ["headers"] = string.IsNullOrWhiteSpace(profile.Host)
                    ? null
                    : new Dictionary<string, object?>
                    {
                        ["Host"] = profile.Host
                    }
            };
        }

        return new object[]
        {
            proxy,
            new Dictionary<string, object?>
            {
                ["type"] = "direct",
                ["tag"] = "direct"
            },
            new Dictionary<string, object?>
            {
                ["type"] = "block",
                ["tag"] = "block"
            }
        };
    }

    private static object BuildRoute(RoutingSettings routing)
    {
        var rules = new List<Dictionary<string, object?>>();

        foreach (var rule in routing.DomainRules.Where(x => x.Enabled).OrderBy(x => x.Priority))
        {
            var routeRule = CreateDomainSelector(rule.Pattern, rule.MatchType);
            routeRule["outbound"] = rule.Action == RouteAction.Tunnel ? "proxy" : "direct";
            rules.Add(routeRule);
        }

        foreach (var appRule in routing.ApplicationRules.Where(x => x.Enabled).OrderBy(x => x.Priority))
        {
            var routeRule = new Dictionary<string, object?>
            {
                ["outbound"] = appRule.Action == RouteAction.Tunnel ? "proxy" : "direct"
            };

            if (appRule.MatchType == AppMatchType.ProcessName)
            {
                routeRule["process_name"] = new[] { appRule.Value.Trim() };
            }
            else
            {
                routeRule["process_path"] = new[] { appRule.Value.Trim() };
            }

            rules.Add(routeRule);
        }

        if (routing.PreferDirectForRussianDomains)
        {
            rules.Add(new Dictionary<string, object?>
            {
                ["domain_suffix"] = new[] { "ru", "xn--p1ai", "su" },
                ["outbound"] = "direct"
            });
        }

        return new Dictionary<string, object?>
        {
            ["auto_detect_interface"] = true,
            ["rules"] = rules,
            ["final"] = routing.DefaultAction == RouteAction.Tunnel ? "proxy" : "direct"
        };
    }

    private static Dictionary<string, object?> CreateDomainSelector(string pattern, DomainMatchType matchType)
    {
        var cleaned = pattern.Trim().TrimStart('.');
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            cleaned = "invalid.local";
        }

        return matchType switch
        {
            DomainMatchType.Exact => new Dictionary<string, object?>
            {
                ["domain"] = new[] { cleaned }
            },
            DomainMatchType.Suffix => new Dictionary<string, object?>
            {
                ["domain_suffix"] = new[] { cleaned }
            },
            DomainMatchType.Wildcard => new Dictionary<string, object?>
            {
                ["domain_regex"] = new[] { WildcardToRegex(cleaned) }
            },
            _ => new Dictionary<string, object?>
            {
                ["domain_suffix"] = new[] { cleaned }
            }
        };
    }

    private static string WildcardToRegex(string wildcard)
    {
        var expression = Regex.Escape(wildcard).Replace("\\*", ".*");
        return $"^{expression}$";
    }
}

using ModernVpn.Core.Models;

namespace ModernVpn.Core.Services;

public sealed class RoutingEngine
{
    public RoutingDecision Decide(RoutingContext context, RoutingSettings settings)
    {
        var domainDecision = MatchDomainRules(context, settings);
        if (domainDecision is not null)
        {
            return domainDecision;
        }

        var applicationDecision = MatchApplicationRules(context, settings);
        if (applicationDecision is not null)
        {
            return applicationDecision;
        }

        if (settings.PreferDirectForRussianDomains && DomainPatternMatcher.IsRussianDomain(context.DestinationHost))
        {
            var dnsPath = DecideDnsPath(context.DestinationHost, settings, DnsResolutionPath.DirectResolver);
            return RoutingDecision.Create(RouteAction.Direct, dnsPath, "Auto rule: Russian domain -> Direct");
        }

        var defaultDns = DecideDnsPath(
            context.DestinationHost,
            settings,
            settings.DefaultAction == RouteAction.Tunnel ? DnsResolutionPath.TunnelResolver : settings.DefaultDnsPath);

        return RoutingDecision.Create(settings.DefaultAction, defaultDns, "Fallback default route");
    }

    private static RoutingDecision? MatchDomainRules(RoutingContext context, RoutingSettings settings)
    {
        if (string.IsNullOrWhiteSpace(context.DestinationHost))
        {
            return null;
        }

        var matchedRule = settings.DomainRules
            .Where(x => x.Enabled)
            .OrderBy(x => x.Priority)
            .FirstOrDefault(x => DomainPatternMatcher.IsMatch(context.DestinationHost, x.Pattern, x.MatchType));

        if (matchedRule is null)
        {
            return null;
        }

        var dnsPath = DecideDnsPath(
            context.DestinationHost,
            settings,
            matchedRule.Action == RouteAction.Tunnel ? DnsResolutionPath.TunnelResolver : DnsResolutionPath.DirectResolver);

        return RoutingDecision.Create(
            matchedRule.Action,
            dnsPath,
            $"Domain rule: {matchedRule.Pattern}",
            matchedRule.Id);
    }

    private static RoutingDecision? MatchApplicationRules(RoutingContext context, RoutingSettings settings)
    {
        var matchedRule = settings.ApplicationRules
            .Where(x => x.Enabled)
            .OrderBy(x => x.Priority)
            .FirstOrDefault(x => ApplicationMatcher.IsMatch(context, x));

        if (matchedRule is null)
        {
            return null;
        }

        var dnsPath = matchedRule.Action == RouteAction.Tunnel
            ? DnsResolutionPath.TunnelResolver
            : DnsResolutionPath.DirectResolver;

        return RoutingDecision.Create(
            matchedRule.Action,
            dnsPath,
            $"Application rule: {matchedRule.Value}",
            matchedRule.Id);
    }

    private static DnsResolutionPath DecideDnsPath(string host, RoutingSettings settings, DnsResolutionPath fallback)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return fallback;
        }

        var matchedRule = settings.DnsRules
            .Where(x => x.Enabled)
            .OrderBy(x => x.Priority)
            .FirstOrDefault(x => DomainPatternMatcher.IsMatch(host, x.Pattern, x.MatchType));

        return matchedRule?.ResolutionPath ?? fallback;
    }
}

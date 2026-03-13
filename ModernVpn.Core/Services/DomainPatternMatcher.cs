using System.Globalization;
using System.Text.RegularExpressions;
using ModernVpn.Core.Models;

namespace ModernVpn.Core.Services;

public static class DomainPatternMatcher
{
    private static readonly IdnMapping Idn = new();

    public static bool IsMatch(string host, string pattern, DomainMatchType matchType)
    {
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(pattern))
        {
            return false;
        }

        var normalizedHost = Normalize(host);
        var normalizedPattern = Normalize(pattern.TrimStart('.'));

        return matchType switch
        {
            DomainMatchType.Exact => string.Equals(normalizedHost, normalizedPattern, StringComparison.OrdinalIgnoreCase),
            DomainMatchType.Suffix => normalizedHost == normalizedPattern || normalizedHost.EndsWith($".{normalizedPattern}", StringComparison.OrdinalIgnoreCase),
            DomainMatchType.Wildcard => WildcardMatch(normalizedHost, normalizedPattern),
            _ => false
        };
    }

    public static bool IsRussianDomain(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        var normalizedHost = Normalize(host);
        return normalizedHost.EndsWith(".ru", StringComparison.OrdinalIgnoreCase)
            || normalizedHost.EndsWith(".su", StringComparison.OrdinalIgnoreCase)
            || normalizedHost.EndsWith(".xn--p1ai", StringComparison.OrdinalIgnoreCase);
    }

    private static string Normalize(string value)
    {
        try
        {
            return Idn.GetAscii(value.Trim().ToLowerInvariant());
        }
        catch
        {
            return value.Trim().ToLowerInvariant();
        }
    }

    private static bool WildcardMatch(string host, string pattern)
    {
        var expression = "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$";
        return Regex.IsMatch(host, expression, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}

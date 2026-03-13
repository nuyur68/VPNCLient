using ModernVpn.Core.Models;

namespace ModernVpn.Core.Services;

public static class ApplicationMatcher
{
    public static bool IsMatch(RoutingContext context, ApplicationRouteRule rule)
    {
        if (!rule.Enabled || string.IsNullOrWhiteSpace(rule.Value))
        {
            return false;
        }

        return rule.MatchType switch
        {
            AppMatchType.ProcessName => CompareProcessName(context.ProcessName, rule.Value),
            AppMatchType.ExecutablePath => CompareExecutablePath(context.ExecutablePath, rule.Value),
            _ => false
        };
    }

    private static bool CompareProcessName(string processName, string expected)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return false;
        }

        var normalizedExpected = NormalizeProcessName(expected);
        var normalizedActual = NormalizeProcessName(processName);
        return string.Equals(normalizedActual, normalizedExpected, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeProcessName(string processName)
    {
        var value = processName.Trim();
        return value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? value[..^4]
            : value;
    }

    private static bool CompareExecutablePath(string executablePath, string expected)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return false;
        }

        var normalizedActual = executablePath.Trim().Replace('\\', '/');
        var normalizedExpected = expected.Trim().Replace('\\', '/');
        return string.Equals(normalizedActual, normalizedExpected, StringComparison.OrdinalIgnoreCase);
    }
}

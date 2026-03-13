namespace ModernVpn.Core.Models;

public sealed class RoutingContext
{
    public string DestinationHost { get; set; } = string.Empty;
    public string DestinationIp { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public string ExecutablePath { get; set; } = string.Empty;
}

namespace ModernVpn.Core.Models;

public sealed class DnsSettings
{
    public string DirectResolver { get; set; } = "1.1.1.1";
    public string TunnelResolver { get; set; } = "9.9.9.9";
    public bool UseDohForTunnel { get; set; } = true;
    public string DohTemplate { get; set; } = "https://dns.google/dns-query";
}

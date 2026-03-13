namespace ModernVpn.Core.Models;

public sealed class ClientConfiguration
{
    public List<VlessProfile> Profiles { get; set; } = new();
    public Guid? ActiveProfileId { get; set; }
    public RoutingSettings Routing { get; set; } = new();
    public DnsSettings Dns { get; set; } = new();
    public TunnelRuntimeSettings Runtime { get; set; } = new();

    public VlessProfile? GetActiveProfile() => Profiles.FirstOrDefault(x => x.Id == ActiveProfileId);
}

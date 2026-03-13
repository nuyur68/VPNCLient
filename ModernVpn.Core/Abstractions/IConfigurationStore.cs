using ModernVpn.Core.Models;

namespace ModernVpn.Core.Abstractions;

public interface IConfigurationStore
{
    Task<ClientConfiguration> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(ClientConfiguration configuration, CancellationToken cancellationToken = default);
}

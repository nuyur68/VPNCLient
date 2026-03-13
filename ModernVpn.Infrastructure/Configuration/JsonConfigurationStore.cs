using System.Text.Json;
using ModernVpn.Core.Abstractions;
using ModernVpn.Core.Models;
using ModernVpn.Core.Services;

namespace ModernVpn.Infrastructure.Configuration;

public sealed class JsonConfigurationStore : IConfigurationStore
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true
    };

    public JsonConfigurationStore(string filePath)
    {
        _filePath = filePath;
    }

    public async Task<ClientConfiguration> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            var preset = RoutingPresetFactory.CreateDefault();
            await SaveAsync(preset, cancellationToken);
            return preset;
        }

        await using var stream = File.OpenRead(_filePath);
        var config = await JsonSerializer.DeserializeAsync<ClientConfiguration>(stream, _serializerOptions, cancellationToken);
        if (config is null)
        {
            return RoutingPresetFactory.CreateDefault();
        }

        config.Routing ??= new RoutingSettings();
        config.Dns ??= new DnsSettings();
        config.Runtime ??= new TunnelRuntimeSettings();
        config.Profiles ??= new List<VlessProfile>();
        config.Routing.DomainRules ??= new List<DomainRouteRule>();
        config.Routing.ApplicationRules ??= new List<ApplicationRouteRule>();
        config.Routing.DnsRules ??= new List<DnsRouteRule>();

        return config;
    }

    public async Task SaveAsync(ClientConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, configuration, _serializerOptions, cancellationToken);
    }
}

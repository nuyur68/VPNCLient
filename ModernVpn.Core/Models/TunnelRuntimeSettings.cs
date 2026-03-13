namespace ModernVpn.Core.Models;

public sealed class TunnelRuntimeSettings
{
    public TunnelBackendType BackendType { get; set; } = TunnelBackendType.Xray;
    public string BinaryPath { get; set; } = string.Empty;
    public string WorkingDirectory { get; set; } = string.Empty;
    public bool StartCoreProcess { get; set; } = false;
    public int LocalSocksPort { get; set; } = 10808;
    public int LocalHttpPort { get; set; } = 10809;
    public string ExtraArguments { get; set; } = string.Empty;
}

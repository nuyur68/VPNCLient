namespace ModernVpn.Core.Models;

public sealed class VlessProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New VLESS Profile";
    public string Address { get; set; } = string.Empty;
    public int Port { get; set; } = 443;
    public string Uuid { get; set; } = string.Empty;
    public string Encryption { get; set; } = "none";
    public string Flow { get; set; } = string.Empty;
    public string Transport { get; set; } = "tcp";
    public string Security { get; set; } = "tls";
    public string Sni { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string ShortId { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public bool AllowInsecure { get; set; }
}

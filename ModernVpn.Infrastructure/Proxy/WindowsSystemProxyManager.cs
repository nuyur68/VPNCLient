using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;
using ModernVpn.Core.Abstractions;

namespace ModernVpn.Infrastructure.Proxy;

[SupportedOSPlatform("windows")]
public sealed class WindowsSystemProxyManager : ISystemProxyManager
{
    private const string InternetSettingsRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
    private const int InternetOptionSettingsChanged = 39;
    private const int InternetOptionRefresh = 37;

    public bool IsEnabled { get; private set; }
    public string? CurrentEndpoint { get; private set; }

    public Task EnableAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            throw new ArgumentException("Endpoint is required.", nameof(endpoint));
        }

        using var key = Registry.CurrentUser.OpenSubKey(InternetSettingsRegistryPath, writable: true)
            ?? throw new InvalidOperationException("Cannot open Internet Settings registry key.");

        key.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
        key.SetValue("ProxyServer", endpoint.Trim(), RegistryValueKind.String);
        key.SetValue("ProxyOverride", "<local>", RegistryValueKind.String);

        BroadcastProxyChange();
        CurrentEndpoint = endpoint.Trim();
        IsEnabled = true;
        return Task.CompletedTask;
    }

    public Task DisableAsync(CancellationToken cancellationToken = default)
    {
        using var key = Registry.CurrentUser.OpenSubKey(InternetSettingsRegistryPath, writable: true)
            ?? throw new InvalidOperationException("Cannot open Internet Settings registry key.");

        key.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
        key.DeleteValue("ProxyServer", throwOnMissingValue: false);

        BroadcastProxyChange();
        CurrentEndpoint = null;
        IsEnabled = false;
        return Task.CompletedTask;
    }

    private static void BroadcastProxyChange()
    {
        InternetSetOption(IntPtr.Zero, InternetOptionSettingsChanged, IntPtr.Zero, 0);
        InternetSetOption(IntPtr.Zero, InternetOptionRefresh, IntPtr.Zero, 0);
    }

    [DllImport("wininet.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool InternetSetOption(
        IntPtr hInternet,
        int dwOption,
        IntPtr lpBuffer,
        int dwBufferLength);
}

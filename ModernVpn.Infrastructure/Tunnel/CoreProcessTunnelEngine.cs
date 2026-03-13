using System.Diagnostics;
using System.Text;
using ModernVpn.Core.Abstractions;
using ModernVpn.Core.Models;

namespace ModernVpn.Infrastructure.Tunnel;

public sealed class CoreProcessTunnelEngine : ITunnelEngine, IDisposable
{
    private readonly string _defaultRuntimeDirectory;
    private readonly object _syncRoot = new();
    private Process? _process;
    private StreamWriter? _logWriter;

    public CoreProcessTunnelEngine(string defaultRuntimeDirectory)
    {
        _defaultRuntimeDirectory = defaultRuntimeDirectory;
    }

    public string Name => "Core process runner (Xray/Sing-box)";
    public bool IsRunning { get; private set; }
    public string LastGeneratedConfigPath { get; private set; } = string.Empty;
    public string LastLogPath { get; private set; } = string.Empty;

    public async Task StartAsync(
        VlessProfile profile,
        RoutingSettings routingSettings,
        DnsSettings dnsSettings,
        TunnelRuntimeSettings runtimeSettings,
        CancellationToken cancellationToken = default)
    {
        await StopAsync(cancellationToken);

        var workingDirectory = ResolveWorkingDirectory(runtimeSettings);
        Directory.CreateDirectory(workingDirectory);

        var configJson = runtimeSettings.BackendType switch
        {
            TunnelBackendType.Xray => XrayConfigComposer.Compose(profile, routingSettings, dnsSettings, runtimeSettings),
            TunnelBackendType.SingBox => SingBoxConfigComposer.Compose(profile, routingSettings, dnsSettings, runtimeSettings),
            _ => throw new InvalidOperationException($"Unsupported backend: {runtimeSettings.BackendType}")
        };

        var configFileName = runtimeSettings.BackendType == TunnelBackendType.Xray
            ? "xray.generated.json"
            : "singbox.generated.json";

        var configPath = Path.Combine(workingDirectory, configFileName);
        await File.WriteAllTextAsync(configPath, configJson, cancellationToken);
        LastGeneratedConfigPath = configPath;

        if (!runtimeSettings.StartCoreProcess)
        {
            IsRunning = true;
            return;
        }

        var binaryPath = ResolveBinaryPath(runtimeSettings);
        if (!File.Exists(binaryPath))
        {
            throw new FileNotFoundException(
                $"Core binary not found. Set full path to {runtimeSettings.BackendType} executable in Runtime settings.",
                binaryPath);
        }

        var arguments = BuildArguments(runtimeSettings.BackendType, configPath, runtimeSettings.ExtraArguments);
        var logPath = Path.Combine(workingDirectory, $"{runtimeSettings.BackendType.ToString().ToLowerInvariant()}.runtime.log");

        var processStartInfo = new ProcessStartInfo
        {
            FileName = binaryPath,
            Arguments = arguments,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        var process = Process.Start(processStartInfo)
            ?? throw new InvalidOperationException("Failed to start core process.");

        _logWriter = new StreamWriter(File.Open(logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
        {
            AutoFlush = true
        };

        process.OutputDataReceived += OnProcessOutputDataReceived;
        process.ErrorDataReceived += OnProcessOutputDataReceived;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        _process = process;
        LastLogPath = logPath;

        await Task.Delay(300, cancellationToken);
        if (process.HasExited)
        {
            var exitCode = process.ExitCode;
            var logPreview = ReadLastLogLines(logPath, 20);
            throw new InvalidOperationException(
                $"Core exited immediately (code {exitCode}). Last log lines:{Environment.NewLine}{logPreview}");
        }

        IsRunning = true;
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        Process? process;
        StreamWriter? logWriter;

        lock (_syncRoot)
        {
            process = _process;
            _process = null;
            logWriter = _logWriter;
            _logWriter = null;
        }

        if (process is not null)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync(cancellationToken);
                }
            }
            catch
            {
                // Ignore stop errors to keep shutdown path resilient.
            }
            finally
            {
                process.Dispose();
            }
        }

        if (logWriter is not null)
        {
            await logWriter.DisposeAsync();
        }

        IsRunning = false;
    }

    public void Dispose()
    {
        if (IsRunning)
        {
            StopAsync().GetAwaiter().GetResult();
        }

        _logWriter?.Dispose();
        _process?.Dispose();
    }

    private string ResolveWorkingDirectory(TunnelRuntimeSettings runtimeSettings)
    {
        if (!string.IsNullOrWhiteSpace(runtimeSettings.WorkingDirectory))
        {
            return runtimeSettings.WorkingDirectory.Trim();
        }

        return _defaultRuntimeDirectory;
    }

    private static string ResolveBinaryPath(TunnelRuntimeSettings runtimeSettings)
    {
        var configured = runtimeSettings.BinaryPath.Trim();
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        return runtimeSettings.BackendType == TunnelBackendType.Xray ? "xray.exe" : "sing-box.exe";
    }

    private static string BuildArguments(TunnelBackendType backendType, string configPath, string extraArguments)
    {
        var baseArguments = backendType == TunnelBackendType.Xray
            ? $"run -config \"{configPath}\""
            : $"run -c \"{configPath}\"";

        if (!string.IsNullOrWhiteSpace(extraArguments))
        {
            return $"{baseArguments} {extraArguments.Trim()}";
        }

        return baseArguments;
    }

    private void OnProcessOutputDataReceived(object sender, DataReceivedEventArgs eventArgs)
    {
        if (string.IsNullOrWhiteSpace(eventArgs.Data))
        {
            return;
        }

        lock (_syncRoot)
        {
            _logWriter?.WriteLine($"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] {eventArgs.Data}");
        }
    }

    private static string ReadLastLogLines(string logPath, int maxLines)
    {
        if (!File.Exists(logPath))
        {
            return "(no log file)";
        }

        var lines = File.ReadAllLines(logPath);
        var selected = lines.Skip(Math.Max(0, lines.Length - maxLines));
        var builder = new StringBuilder();
        foreach (var line in selected)
        {
            builder.AppendLine(line);
        }

        return builder.ToString();
    }
}

using System.Collections.ObjectModel;
using ModernVpn.Core.Abstractions;
using ModernVpn.Core.Models;
using ModernVpn.Core.Services;

namespace ModernVpn.Desktop.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly IConfigurationStore _configurationStore;
    private readonly VpnOrchestrator _orchestrator;
    private readonly RoutingEngine _routingEngine;

    private DomainRouteRule? _selectedDomainRule;
    private ApplicationRouteRule? _selectedApplicationRule;
    private DnsRouteRule? _selectedDnsRule;
    private VlessProfile? _selectedProfile;
    private bool _isVpnRunning;
    private string _statusText = "Ready";
    private string _testHost = "instagram.com";
    private string _testProcessName = string.Empty;
    private string _testExecutablePath = string.Empty;
    private string _decisionPreview = "Use route tester to preview decision";
    private RouteAction _defaultAction = RouteAction.Direct;
    private DnsResolutionPath _defaultDnsPath = DnsResolutionPath.System;
    private bool _enableSystemProxyMode = true;
    private bool _enableTransparentProxyForApps;
    private bool _preferDirectForRussianDomains = true;
    private string _localSystemProxyEndpoint = "127.0.0.1:10808";
    private string _directResolver = "1.1.1.1";
    private string _tunnelResolver = "9.9.9.9";
    private bool _useDohForTunnel = true;
    private string _dohTemplate = "https://dns.google/dns-query";
    private TunnelBackendType _backendType = TunnelBackendType.Xray;
    private string _coreBinaryPath = string.Empty;
    private string _coreWorkingDirectory = string.Empty;
    private bool _startCoreProcess;
    private int _localSocksPort = 10808;
    private int _localHttpPort = 10809;
    private string _coreExtraArguments = string.Empty;

    public MainWindowViewModel(
        IConfigurationStore configurationStore,
        VpnOrchestrator orchestrator,
        RoutingEngine routingEngine)
    {
        _configurationStore = configurationStore;
        _orchestrator = orchestrator;
        _routingEngine = routingEngine;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        StartCommand = new AsyncRelayCommand(StartAsync, () => !IsVpnRunning);
        StopCommand = new AsyncRelayCommand(StopAsync, () => IsVpnRunning);

        AddDomainRuleCommand = new RelayCommand(AddDomainRule);
        RemoveDomainRuleCommand = new RelayCommand(RemoveDomainRule, () => SelectedDomainRule is not null);
        AddApplicationRuleCommand = new RelayCommand(AddApplicationRule);
        RemoveApplicationRuleCommand = new RelayCommand(RemoveApplicationRule, () => SelectedApplicationRule is not null);
        AddDnsRuleCommand = new RelayCommand(AddDnsRule);
        RemoveDnsRuleCommand = new RelayCommand(RemoveDnsRule, () => SelectedDnsRule is not null);
        AddProfileCommand = new RelayCommand(AddProfile);
        RemoveProfileCommand = new RelayCommand(RemoveProfile, () => SelectedProfile is not null);
        ApplyRuPresetCommand = new RelayCommand(ApplyRuPreset);
        EvaluateRouteCommand = new RelayCommand(EvaluateRoute);
    }

    public ObservableCollection<DomainRouteRule> DomainRules { get; } = new();
    public ObservableCollection<ApplicationRouteRule> ApplicationRules { get; } = new();
    public ObservableCollection<DnsRouteRule> DnsRules { get; } = new();
    public ObservableCollection<VlessProfile> Profiles { get; } = new();

    public AsyncRelayCommand LoadCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }
    public AsyncRelayCommand StartCommand { get; }
    public AsyncRelayCommand StopCommand { get; }
    public RelayCommand AddDomainRuleCommand { get; }
    public RelayCommand RemoveDomainRuleCommand { get; }
    public RelayCommand AddApplicationRuleCommand { get; }
    public RelayCommand RemoveApplicationRuleCommand { get; }
    public RelayCommand AddDnsRuleCommand { get; }
    public RelayCommand RemoveDnsRuleCommand { get; }
    public RelayCommand AddProfileCommand { get; }
    public RelayCommand RemoveProfileCommand { get; }
    public RelayCommand ApplyRuPresetCommand { get; }
    public RelayCommand EvaluateRouteCommand { get; }

    public DomainRouteRule? SelectedDomainRule
    {
        get => _selectedDomainRule;
        set
        {
            if (SetProperty(ref _selectedDomainRule, value))
            {
                RemoveDomainRuleCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public ApplicationRouteRule? SelectedApplicationRule
    {
        get => _selectedApplicationRule;
        set
        {
            if (SetProperty(ref _selectedApplicationRule, value))
            {
                RemoveApplicationRuleCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public DnsRouteRule? SelectedDnsRule
    {
        get => _selectedDnsRule;
        set
        {
            if (SetProperty(ref _selectedDnsRule, value))
            {
                RemoveDnsRuleCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public VlessProfile? SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (SetProperty(ref _selectedProfile, value))
            {
                RemoveProfileCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsVpnRunning
    {
        get => _isVpnRunning;
        private set
        {
            if (SetProperty(ref _isVpnRunning, value))
            {
                StartCommand.RaiseCanExecuteChanged();
                StopCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string TestHost
    {
        get => _testHost;
        set => SetProperty(ref _testHost, value);
    }

    public string TestProcessName
    {
        get => _testProcessName;
        set => SetProperty(ref _testProcessName, value);
    }

    public string TestExecutablePath
    {
        get => _testExecutablePath;
        set => SetProperty(ref _testExecutablePath, value);
    }

    public string DecisionPreview
    {
        get => _decisionPreview;
        private set => SetProperty(ref _decisionPreview, value);
    }

    public RouteAction DefaultAction
    {
        get => _defaultAction;
        set => SetProperty(ref _defaultAction, value);
    }

    public DnsResolutionPath DefaultDnsPath
    {
        get => _defaultDnsPath;
        set => SetProperty(ref _defaultDnsPath, value);
    }

    public bool EnableSystemProxyMode
    {
        get => _enableSystemProxyMode;
        set => SetProperty(ref _enableSystemProxyMode, value);
    }

    public bool EnableTransparentProxyForApps
    {
        get => _enableTransparentProxyForApps;
        set => SetProperty(ref _enableTransparentProxyForApps, value);
    }

    public bool PreferDirectForRussianDomains
    {
        get => _preferDirectForRussianDomains;
        set => SetProperty(ref _preferDirectForRussianDomains, value);
    }

    public string LocalSystemProxyEndpoint
    {
        get => _localSystemProxyEndpoint;
        set => SetProperty(ref _localSystemProxyEndpoint, value);
    }

    public string DirectResolver
    {
        get => _directResolver;
        set => SetProperty(ref _directResolver, value);
    }

    public string TunnelResolver
    {
        get => _tunnelResolver;
        set => SetProperty(ref _tunnelResolver, value);
    }

    public bool UseDohForTunnel
    {
        get => _useDohForTunnel;
        set => SetProperty(ref _useDohForTunnel, value);
    }

    public string DohTemplate
    {
        get => _dohTemplate;
        set => SetProperty(ref _dohTemplate, value);
    }

    public TunnelBackendType BackendType
    {
        get => _backendType;
        set => SetProperty(ref _backendType, value);
    }

    public string CoreBinaryPath
    {
        get => _coreBinaryPath;
        set => SetProperty(ref _coreBinaryPath, value);
    }

    public string CoreWorkingDirectory
    {
        get => _coreWorkingDirectory;
        set => SetProperty(ref _coreWorkingDirectory, value);
    }

    public bool StartCoreProcess
    {
        get => _startCoreProcess;
        set => SetProperty(ref _startCoreProcess, value);
    }

    public int LocalSocksPort
    {
        get => _localSocksPort;
        set => SetProperty(ref _localSocksPort, value);
    }

    public int LocalHttpPort
    {
        get => _localHttpPort;
        set => SetProperty(ref _localHttpPort, value);
    }

    public string CoreExtraArguments
    {
        get => _coreExtraArguments;
        set => SetProperty(ref _coreExtraArguments, value);
    }

    public async Task InitializeAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        var configuration = await _configurationStore.LoadAsync();
        ApplyConfiguration(configuration);
        StatusText = "Configuration loaded";
    }

    private async Task SaveAsync()
    {
        var configuration = BuildConfiguration();
        await _configurationStore.SaveAsync(configuration);
        StatusText = "Configuration saved";
    }

    private async Task StartAsync()
    {
        try
        {
            var configuration = BuildConfiguration();
            await _configurationStore.SaveAsync(configuration);
            await _orchestrator.StartAsync(configuration);
            IsVpnRunning = true;
            StatusText = configuration.Runtime.StartCoreProcess
                ? $"VPN core started with external backend process. Config: {_orchestrator.LastGeneratedConfigPath}"
                : $"Config generated from rules. Core process launch is disabled. Config: {_orchestrator.LastGeneratedConfigPath}";
        }
        catch (Exception ex)
        {
            StatusText = $"Start failed: {ex.Message}";
            IsVpnRunning = false;
        }
    }

    private async Task StopAsync()
    {
        try
        {
            await _orchestrator.StopAsync();
            IsVpnRunning = false;
            StatusText = "VPN stopped";
        }
        catch (Exception ex)
        {
            StatusText = $"Stop failed: {ex.Message}";
        }
    }

    private void AddDomainRule()
    {
        var rule = new DomainRouteRule
        {
            Pattern = "new-rule.example",
            MatchType = DomainMatchType.Suffix,
            Action = RouteAction.Tunnel,
            Priority = NextPriority(DomainRules.Select(x => x.Priority))
        };

        DomainRules.Add(rule);
        SelectedDomainRule = rule;
    }

    private void RemoveDomainRule()
    {
        if (SelectedDomainRule is null)
        {
            return;
        }

        DomainRules.Remove(SelectedDomainRule);
        SelectedDomainRule = null;
    }

    private void AddApplicationRule()
    {
        var rule = new ApplicationRouteRule
        {
            Value = "chrome",
            MatchType = AppMatchType.ProcessName,
            Action = RouteAction.Tunnel,
            Priority = NextPriority(ApplicationRules.Select(x => x.Priority))
        };

        ApplicationRules.Add(rule);
        SelectedApplicationRule = rule;
    }

    private void RemoveApplicationRule()
    {
        if (SelectedApplicationRule is null)
        {
            return;
        }

        ApplicationRules.Remove(SelectedApplicationRule);
        SelectedApplicationRule = null;
    }

    private void AddDnsRule()
    {
        var rule = new DnsRouteRule
        {
            Pattern = "new-rule.example",
            MatchType = DomainMatchType.Suffix,
            ResolutionPath = DnsResolutionPath.TunnelResolver,
            Priority = NextPriority(DnsRules.Select(x => x.Priority))
        };

        DnsRules.Add(rule);
        SelectedDnsRule = rule;
    }

    private void RemoveDnsRule()
    {
        if (SelectedDnsRule is null)
        {
            return;
        }

        DnsRules.Remove(SelectedDnsRule);
        SelectedDnsRule = null;
    }

    private void AddProfile()
    {
        var profile = new VlessProfile
        {
            Name = $"Profile {Profiles.Count + 1}",
            Address = "vless.example.com",
            Port = 443,
            Uuid = Guid.NewGuid().ToString()
        };

        Profiles.Add(profile);
        SelectedProfile = profile;
    }

    private void RemoveProfile()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        var profile = SelectedProfile;
        Profiles.Remove(profile);
        SelectedProfile = Profiles.FirstOrDefault();
    }

    private void ApplyRuPreset()
    {
        EnsureDomainRule("instagram.com", DomainMatchType.Suffix, RouteAction.Tunnel, 10, "Preset blocked");
        EnsureDomainRule("facebook.com", DomainMatchType.Suffix, RouteAction.Tunnel, 20, "Preset blocked");
        EnsureDomainRule("discord.com", DomainMatchType.Suffix, RouteAction.Tunnel, 30, "Preset blocked");
        EnsureDnsRule("instagram.com", DomainMatchType.Suffix, DnsResolutionPath.TunnelResolver, 10);
        PreferDirectForRussianDomains = true;
        StatusText = "RU preset applied";
    }

    private void EvaluateRoute()
    {
        var configuration = BuildConfiguration();
        var context = new RoutingContext
        {
            DestinationHost = TestHost.Trim(),
            ProcessName = TestProcessName.Trim(),
            ExecutablePath = TestExecutablePath.Trim()
        };

        var decision = _routingEngine.Decide(context, configuration.Routing);
        DecisionPreview = $"{decision.Action} | DNS: {decision.DnsPath} | {decision.Reason}";
    }

    private void ApplyConfiguration(ClientConfiguration configuration)
    {
        DomainRules.Clear();
        foreach (var rule in configuration.Routing.DomainRules.OrderBy(x => x.Priority))
        {
            DomainRules.Add(Clone(rule));
        }

        ApplicationRules.Clear();
        foreach (var rule in configuration.Routing.ApplicationRules.OrderBy(x => x.Priority))
        {
            ApplicationRules.Add(Clone(rule));
        }

        DnsRules.Clear();
        foreach (var rule in configuration.Routing.DnsRules.OrderBy(x => x.Priority))
        {
            DnsRules.Add(Clone(rule));
        }

        Profiles.Clear();
        foreach (var profile in configuration.Profiles)
        {
            Profiles.Add(Clone(profile));
        }

        DefaultAction = configuration.Routing.DefaultAction;
        DefaultDnsPath = configuration.Routing.DefaultDnsPath;
        EnableSystemProxyMode = configuration.Routing.EnableSystemProxyMode;
        EnableTransparentProxyForApps = configuration.Routing.EnableTransparentProxyForApps;
        PreferDirectForRussianDomains = configuration.Routing.PreferDirectForRussianDomains;
        LocalSystemProxyEndpoint = configuration.Routing.LocalSystemProxyEndpoint;

        DirectResolver = configuration.Dns.DirectResolver;
        TunnelResolver = configuration.Dns.TunnelResolver;
        UseDohForTunnel = configuration.Dns.UseDohForTunnel;
        DohTemplate = configuration.Dns.DohTemplate;

        BackendType = configuration.Runtime.BackendType;
        CoreBinaryPath = configuration.Runtime.BinaryPath;
        CoreWorkingDirectory = configuration.Runtime.WorkingDirectory;
        StartCoreProcess = configuration.Runtime.StartCoreProcess;
        LocalSocksPort = configuration.Runtime.LocalSocksPort;
        LocalHttpPort = configuration.Runtime.LocalHttpPort;
        CoreExtraArguments = configuration.Runtime.ExtraArguments;

        SelectedProfile = Profiles.FirstOrDefault(x => x.Id == configuration.ActiveProfileId) ?? Profiles.FirstOrDefault();
    }

    private ClientConfiguration BuildConfiguration()
    {
        var config = new ClientConfiguration
        {
            Profiles = Profiles.Select(Clone).ToList(),
            ActiveProfileId = SelectedProfile?.Id,
            Routing = new RoutingSettings
            {
                DefaultAction = DefaultAction,
                DefaultDnsPath = DefaultDnsPath,
                EnableSystemProxyMode = EnableSystemProxyMode,
                EnableTransparentProxyForApps = EnableTransparentProxyForApps,
                PreferDirectForRussianDomains = PreferDirectForRussianDomains,
                LocalSystemProxyEndpoint = LocalSystemProxyEndpoint.Trim(),
                DomainRules = DomainRules.Select(Clone).ToList(),
                ApplicationRules = ApplicationRules.Select(Clone).ToList(),
                DnsRules = DnsRules.Select(Clone).ToList()
            },
            Dns = new DnsSettings
            {
                DirectResolver = DirectResolver.Trim(),
                TunnelResolver = TunnelResolver.Trim(),
                UseDohForTunnel = UseDohForTunnel,
                DohTemplate = DohTemplate.Trim()
            },
            Runtime = new TunnelRuntimeSettings
            {
                BackendType = BackendType,
                BinaryPath = CoreBinaryPath.Trim(),
                WorkingDirectory = CoreWorkingDirectory.Trim(),
                StartCoreProcess = StartCoreProcess,
                LocalSocksPort = ClampPort(LocalSocksPort, 10808),
                LocalHttpPort = ClampPort(LocalHttpPort, 10809),
                ExtraArguments = CoreExtraArguments.Trim()
            }
        };

        if (config.ActiveProfileId is null && config.Profiles.Count > 0)
        {
            config.ActiveProfileId = config.Profiles[0].Id;
            SelectedProfile = Profiles.FirstOrDefault(x => x.Id == config.ActiveProfileId);
        }

        return config;
    }

    private static int NextPriority(IEnumerable<int> priorities)
    {
        var existing = priorities.DefaultIfEmpty(0).Max();
        return existing + 10;
    }

    private static int ClampPort(int value, int fallback)
    {
        return value is >= 1 and <= 65535
            ? value
            : fallback;
    }

    private void EnsureDomainRule(string pattern, DomainMatchType matchType, RouteAction action, int priority, string note)
    {
        if (DomainRules.Any(x => x.Pattern.Equals(pattern, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        DomainRules.Add(new DomainRouteRule
        {
            Pattern = pattern,
            MatchType = matchType,
            Action = action,
            Priority = priority,
            Note = note,
            Enabled = true
        });
    }

    private void EnsureDnsRule(string pattern, DomainMatchType matchType, DnsResolutionPath path, int priority)
    {
        if (DnsRules.Any(x => x.Pattern.Equals(pattern, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        DnsRules.Add(new DnsRouteRule
        {
            Pattern = pattern,
            MatchType = matchType,
            ResolutionPath = path,
            Priority = priority,
            Enabled = true
        });
    }

    private static DomainRouteRule Clone(DomainRouteRule source) => new()
    {
        Id = source.Id,
        Pattern = source.Pattern,
        MatchType = source.MatchType,
        Action = source.Action,
        Priority = source.Priority,
        Enabled = source.Enabled,
        Note = source.Note
    };

    private static ApplicationRouteRule Clone(ApplicationRouteRule source) => new()
    {
        Id = source.Id,
        Value = source.Value,
        MatchType = source.MatchType,
        Action = source.Action,
        Priority = source.Priority,
        Enabled = source.Enabled,
        Note = source.Note
    };

    private static DnsRouteRule Clone(DnsRouteRule source) => new()
    {
        Id = source.Id,
        Pattern = source.Pattern,
        MatchType = source.MatchType,
        ResolutionPath = source.ResolutionPath,
        Priority = source.Priority,
        Enabled = source.Enabled,
        Note = source.Note
    };

    private static VlessProfile Clone(VlessProfile source) => new()
    {
        Id = source.Id,
        Name = source.Name,
        Address = source.Address,
        Port = source.Port,
        Uuid = source.Uuid,
        Encryption = source.Encryption,
        Flow = source.Flow,
        Transport = source.Transport,
        Security = source.Security,
        Sni = source.Sni,
        PublicKey = source.PublicKey,
        ShortId = source.ShortId,
        Path = source.Path,
        Host = source.Host,
        AllowInsecure = source.AllowInsecure
    };
}

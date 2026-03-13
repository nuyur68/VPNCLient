param(
    [ValidateSet("xray", "singbox")]
    [string]$Backend = "xray",
    [Parameter(Mandatory = $true)]
    [string]$BinaryPath,
    [string]$ConfigPath = ""
)

$ErrorActionPreference = "Stop"

$runtimeDir = Join-Path $env:LOCALAPPDATA "ModernVpnClient\runtime"

if ([string]::IsNullOrWhiteSpace($ConfigPath)) {
    $configFile = if ($Backend -eq "xray") { "xray.generated.json" } else { "singbox.generated.json" }
    $ConfigPath = Join-Path $runtimeDir $configFile
}

if (-not (Test-Path $BinaryPath)) {
    throw "Core binary not found: $BinaryPath"
}

if (-not (Test-Path $ConfigPath)) {
    throw "Config not found: $ConfigPath. Start the desktop app once to generate config from rules."
}

if ($Backend -eq "xray") {
    & $BinaryPath run -config $ConfigPath
}
else {
    & $BinaryPath run -c $ConfigPath
}

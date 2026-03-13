$ErrorActionPreference = "Stop"

$root = Split-Path -Path $PSScriptRoot -Parent
$env:DOTNET_CLI_HOME = Join-Path $root ".dotnet"

dotnet build (Join-Path $root "ModernVpnClient.slnx")
dotnet run --project (Join-Path $root "ModernVpn.Desktop\ModernVpn.Desktop.csproj")

# Modern VPN Client

Desktop VPN-приложение на C# (WPF), где пользователь работает только с правилами маршрутизации.  
JSON-конфиги `xray/sing-box` генерируются автоматически из этих правил.

## Что уже есть

- VLESS-профили
- split tunneling по доменам (`Direct` / `Tunnel`)
- правила по приложениям (process/path)
- DNS-правила (`System` / `DirectResolver` / `TunnelResolver`)
- системный прокси режим
- выбор backend: `Xray` или `SingBox`
- авто-генерация runtime-конфига
- запуск backend-процесса из приложения (опционально)

## Архитектура

- `ModernVpn.Core`:
  - доменные модели и правила
  - `RoutingEngine`
  - `VpnOrchestrator`
- `ModernVpn.Infrastructure`:
  - `JsonConfigurationStore`
  - `CoreProcessTunnelEngine` (генерация и запуск `xray/sing-box`)
  - `XrayConfigComposer` / `SingBoxConfigComposer`
  - `WindowsSystemProxyManager` (применяет системный прокси в Windows)
  - `WindowsTransparentProxyManager` (MVP-стаб для future WinDivert/WFP)
- `ModernVpn.Desktop`:
  - UI для управления правилами, профилями и runtime backend settings

## Куда пишутся runtime-файлы

- Конфиг приложения: `%LocalAppData%\ModernVpnClient\config.json`
- Сгенерированные конфиги ядра:
  - `%LocalAppData%\ModernVpnClient\runtime\xray.generated.json`
  - `%LocalAppData%\ModernVpnClient\runtime\singbox.generated.json`
- Логи ядра (если включен запуск процесса):
  - `%LocalAppData%\ModernVpnClient\runtime\xray.runtime.log`
  - `%LocalAppData%\ModernVpnClient\runtime\singbox.runtime.log`

## Команды запуска

### 1) Запуск desktop-приложения

```powershell
$env:DOTNET_CLI_HOME='d:\Code\VPN\.dotnet'
dotnet build d:\Code\VPN\ModernVpnClient.slnx
dotnet run --project d:\Code\VPN\ModernVpn.Desktop\ModernVpn.Desktop.csproj
```

или:

```powershell
powershell -ExecutionPolicy Bypass -File d:\Code\VPN\scripts\run-desktop.ps1
```

### 2) Ручной запуск инфраструктуры (ядра) по сгенерированному конфигу

`xray`:

```powershell
powershell -ExecutionPolicy Bypass -File d:\Code\VPN\scripts\start-core.ps1 -Backend xray -BinaryPath "C:\tools\xray\xray.exe"
```

`sing-box`:

```powershell
powershell -ExecutionPolicy Bypass -File d:\Code\VPN\scripts\start-core.ps1 -Backend singbox -BinaryPath "C:\tools\sing-box\sing-box.exe"
```

## Важный принцип

Пользователь ничего не пишет вручную в JSON.  
Вы настраиваете правила и профили в UI, дальше приложение само:

1. строит runtime-конфиг под выбранный backend;
2. применяет policy маршрутизации;
3. по флагу `Start backend process` запускает `xray/sing-box`.

## Следующий шаг для production

1. Реализовать полноценный apply/unset системного прокси через WinINET/Registry.
2. Подключить прозрачный перехват приложений (WinDivert/WFP/TUN).
3. Импорт `vless://` ссылок и secure storage для секретов.

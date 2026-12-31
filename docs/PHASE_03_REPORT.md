# Phase 3 Top Navigation Separation (UNVERIFIED)

## Navigation
- Queries: opens query reference and per-tab mapping editor (full SQL library/editor remains a later phase).
- Connections: opens only connection profiles (host, port, service, username, password entry).
- Settings: opens only Appearance preferences (theme, default layout).
- Tab settings: opens settings for the currently selected monitoring tab.
- Help: opens the Help content.
- Reports and Logs: remain clearly marked placeholders for their scheduled phases.

## Data ownership
- Connection owns its host/service/username and temporary password.
- Tab selects connection ID and owns query reference, mode, interval, alarm flag.
- No Windows Credential Manager, no plaintext password persistence.
- Password input is temporary while Settings is open; do not enter production credentials in this UI preview.
- No Oracle integration is present.

## Verification
```
dotnet build .\MonitoringTool.slnx -c Release
dotnet run --project .\tests\MonitoringTool.Config.SmokeTests\MonitoringTool.Config.SmokeTests.csproj -c Release
dotnet run --project .\src\MonitoringTool.App\MonitoringTool.App.csproj
```

Manual: click each top navigation button and verify correct destination; create two test connections and map different tabs to them; Apply and reopen. Confirm Settings does not show connection credentials. Verify no password in `%LOCALAPPDATA%\MonitoringTool\settings.json`. Check previously approved sidebar and layout behavior.

Windows Build and UI behavior not verified here; Phase 3 remains in progress.

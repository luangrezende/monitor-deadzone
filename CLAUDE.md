# monitor-deadzone

WPF tray app (.NET 10, x64) that hides dead pixel columns on the monitor edges: NVAPI custom resolution
narrower than native on the native timing, plus centered scaling. NVIDIA only.

## Comandos
- Build: `dotnet build -c Release`
- Testes: `dotnet test -c Release`
- Run: `run.cmd` (publish single-file, install to `%LOCALAPPDATA%\Programs\MonitorDeadzone`, open; a failed build keeps the installed copy)

## Arquitetura e convenções
- `Native/`: P/Invoke only. Struct sizes are pinned by tests to the C sizes (NVAPI pack 8; LUID is 4-byte aligned).
- `Core/`: display logic, settings, autostart, strings (pt + en, same keys, enforced by a test).
- The active custom mode can't be deleted: apply the new mode first, then delete the old ones; to remove, switch to native first.
- Launching the exe from a hidden console hides the first window (STARTUPINFO); open through Explorer or the shortcut when testing.

# Monitor Dead Zone

Hide dead pixel columns on the left and right edges of a monitor by shrinking the Windows desktop and centering it with black side bars, on NVIDIA GPUs.

<img src="docs/screenshot.png" alt="Monitor Dead Zone window: monitor preview, bar width slider, Apply, Full screen and Find the dead line buttons, start-with-Windows and auto-reapply options" width="390">

Windows, the taskbar, maximized windows, full-screen games and the mouse all stop before the bars, so nothing ends up under the dead line.

## Download

Get `MonitorDeadzone.exe` from the [latest release](https://github.com/luangrezende/monitor-deadzone/releases/latest). It is a single file with .NET included, for 64-bit Windows 10 or 11 with an NVIDIA GPU. Put it in a folder where it can stay (the start-with-Windows entry points to it) and run it. The exe is not signed, so Windows SmartScreen may ask you to confirm the first time (**More info → Run anyway**).

## Quick start

To build from source you need Windows 10 or 11, an NVIDIA GPU with its driver, and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bat
run.cmd
```

This builds the app, installs it to `%LOCALAPPDATA%\Programs\MonitorDeadzone` and opens it. Then:

1. Click **Find the dead line**. The screen switches to its full native width and shows a pixel ruler on both edges.
2. Click the first good column just past the dead line on each side, then press **Enter**. The wider side is used for both bars.
3. Fine-tune with the slider or the − / + buttons and click **Apply**. **Full screen** removes the bars.

The app keeps running in the notification area. By default it starts with Windows, minimized to the tray, and puts the bars back if a driver update or a game resets the resolution. Both options can be turned off in the window. The interface opens in Portuguese and can be switched to English.

## How it works

- Through NVAPI (`nvapi64.dll`, installed with the driver), it saves a custom resolution for the main display: the desktop width is the native width minus both bars, while the output timing stays at the monitor's native timing.
- It sets the display path scaling to centered (`SetDisplayConfig`), so the GPU draws the narrower desktop 1:1 in the middle and sends black on both sides. The monitor gets the same signal as before and does no scaling.
- Removing the bars switches the desktop back to the native size and deletes the saved custom resolution.

The bars are always the same width on both sides, because the GPU centers the image.

Settings are stored in `%APPDATA%\MonitorDeadzone\settings.json`. Start with Windows is the `MonitorDeadzone` value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

## Development

```bat
dotnet build -c Release
dotnet test -c Release
```

The tests check the native struct layouts against the sizes of the C structs, the width math and the settings file. `tools\make-icon.ps1` regenerates the app icon.

## License

[MIT](LICENSE)

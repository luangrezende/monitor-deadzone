using System;
using MonitorDeadzone.Native;

namespace MonitorDeadzone.Core;

public sealed record DisplayState(string DeviceName, int NativeWidth, int NativeHeight, int DesktopWidth, int DesktopHeight)
{
    public int SidePx => Math.Max(0, (NativeWidth - DesktopWidth) / 2);
    public bool IsFull => DesktopWidth >= NativeWidth;
}

public static class DeadzoneMath
{
    public const int MaxSidePx = 200;

    public static int Clamp(int sidePx) => Math.Clamp(sidePx, 0, MaxSidePx);

    /// <summary>Desktop width that leaves <paramref name="sidePx"/> black pixels on each side.</summary>
    public static int DesktopWidth(int nativeWidth, int sidePx)
    {
        if (sidePx < 0 || sidePx > MaxSidePx)
            throw new ArgumentOutOfRangeException(nameof(sidePx), sidePx, $"must be 0 to {MaxSidePx}");
        var width = nativeWidth - 2 * sidePx;
        if (width < nativeWidth / 2)
            throw new ArgumentOutOfRangeException(nameof(sidePx), sidePx, "leaves less than half the screen");
        return width;
    }

    /// <summary>
    /// Columns between the nearest vertical edge and column <paramref name="x"/>, which stays visible:
    /// the bar width that hides everything outside the clicked column.
    /// </summary>
    public static int DistanceFromEdge(int x, int width) => Math.Clamp(Math.Min(x, width - 1 - x), 0, MaxSidePx);
}

/// <summary>
/// Narrows the desktop of the main display while the GPU keeps sending the native timing,
/// so the image is centered with black bars that hide dead pixel columns on the edges.
/// </summary>
public sealed class DeadzoneService
{
    private readonly object _gate = new();

    public static string DeviceName => System.Windows.Forms.Screen.PrimaryScreen?.DeviceName ?? @"\\.\DISPLAY1";

    public DisplayState GetState()
    {
        lock (_gate)
        {
            var device = DeviceName;
            var timing = NvApi.CurrentTiming(NvApi.DisplayId(device));
            var mode = Win32Display.CurrentMode(device);
            return new DisplayState(device, timing.HVisible, timing.VVisible, (int)mode.PelsWidth, (int)mode.PelsHeight);
        }
    }

    public void Apply(int sidePx)
    {
        lock (_gate)
        {
            if (sidePx == 0)
            {
                RestoreFullLocked();
                return;
            }
            var displayId = NvApi.DisplayId(DeviceName);
            var timing = NvApi.CurrentTiming(displayId);
            var width = (uint)DeadzoneMath.DesktopWidth(timing.HVisible, sidePx);
            NvApi.TryAndSave(displayId, width, timing);
            foreach (var old in NvApi.CustomDisplays(displayId))
            {
                if (old.Width != width)
                    NvApi.Delete(displayId, old);
            }
            Win32Display.SetCenteredScaling();
        }
    }

    public void RestoreFull()
    {
        lock (_gate)
            RestoreFullLocked();
    }

    /// <summary>Full native desktop for this session only, keeping the saved dead zone mode.</summary>
    public void ShowNativeTemporarily()
    {
        lock (_gate)
        {
            var timing = NvApi.CurrentTiming(NvApi.DisplayId(DeviceName));
            Win32Display.SetDesktopSize(DeviceName, timing.HVisible, timing.VVisible, persist: false);
        }
    }

    private static void RestoreFullLocked()
    {
        var displayId = NvApi.DisplayId(DeviceName);
        var timing = NvApi.CurrentTiming(displayId);
        Win32Display.SetDesktopSize(DeviceName, timing.HVisible, timing.VVisible, persist: true);
        // The active custom mode can't be deleted, so this runs after the switch to native.
        foreach (var custom in NvApi.CustomDisplays(displayId))
            NvApi.Delete(displayId, custom);
    }
}

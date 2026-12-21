using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace MonitorDeadzone.Native;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct DevMode
{
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
    public ushort SpecVersion;
    public ushort DriverVersion;
    public ushort Size;
    public ushort DriverExtra;
    public uint Fields;
    public int PositionX;
    public int PositionY;
    public uint DisplayOrientation;
    public uint DisplayFixedOutput;
    public short Color;
    public short Duplex;
    public short YResolution;
    public short TTOption;
    public short Collate;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
    public ushort LogPixels;
    public uint BitsPerPel;
    public uint PelsWidth;
    public uint PelsHeight;
    public uint DisplayFlags;
    public uint DisplayFrequency;
    public uint IcmMethod;
    public uint IcmIntent;
    public uint MediaType;
    public uint DitherType;
    public uint Reserved1;
    public uint Reserved2;
    public uint PanningWidth;
    public uint PanningHeight;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigPathInfo
{
    public uint SourceAdapterLow;
    public int SourceAdapterHigh;
    public uint SourceId;
    public uint SourceModeInfoIdx;
    public uint SourceStatusFlags;
    public uint TargetAdapterLow;
    public int TargetAdapterHigh;
    public uint TargetId;
    public uint TargetModeInfoIdx;
    public int OutputTechnology;
    public int Rotation;
    public int Scaling;
    public uint RefreshNumerator;
    public uint RefreshDenominator;
    public int ScanLineOrdering;
    public int TargetAvailable;
    public uint TargetStatusFlags;
    public uint Flags;
}

/// <summary>DISPLAYCONFIG_MODE_INFO is only passed through, so it stays opaque.</summary>
[StructLayout(LayoutKind.Sequential, Size = 64)]
internal struct DisplayConfigModeInfo
{
    private long _first;
}

/// <summary>Desktop mode and scaling through the plain Windows display APIs.</summary>
internal static class Win32Display
{
    private const int EnumCurrentSettings = -1;
    private const uint DmPelsWidth = 0x80000;
    private const uint DmPelsHeight = 0x100000;
    private const uint CdsUpdateRegistry = 0x1;
    private const uint QdcOnlyActivePaths = 0x2;
    private const uint SdcApply = 0x80;
    private const uint SdcUseSuppliedDisplayConfig = 0x20;
    private const uint SdcSaveToDatabase = 0x200;
    private const uint SdcAllowChanges = 0x400;
    public const int ScalingCentered = 2;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettingsW(string deviceName, int modeNum, ref DevMode devMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsExW(string deviceName, ref DevMode devMode, IntPtr hwnd, uint flags, IntPtr param);

    [DllImport("user32.dll")]
    private static extern int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);

    [DllImport("user32.dll")]
    private static extern int QueryDisplayConfig(uint flags, ref uint pathCount, [Out] DisplayConfigPathInfo[] paths,
        ref uint modeCount, [Out] DisplayConfigModeInfo[] modes, IntPtr topologyId);

    [DllImport("user32.dll")]
    private static extern int SetDisplayConfig(uint pathCount, [In] DisplayConfigPathInfo[] paths, uint modeCount,
        [In] DisplayConfigModeInfo[] modes, uint flags);

    public static DevMode CurrentMode(string deviceName)
    {
        var mode = new DevMode { Size = (ushort)Marshal.SizeOf<DevMode>() };
        if (!EnumDisplaySettingsW(deviceName, EnumCurrentSettings, ref mode))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "EnumDisplaySettings failed");
        return mode;
    }

    /// <param name="persist">False changes only this session; the saved mode comes back at the next mode set.</param>
    public static void SetDesktopSize(string deviceName, uint width, uint height, bool persist)
    {
        var mode = CurrentMode(deviceName);
        mode.PelsWidth = width;
        mode.PelsHeight = height;
        mode.Fields = DmPelsWidth | DmPelsHeight;
        var result = ChangeDisplaySettingsExW(deviceName, ref mode, IntPtr.Zero, persist ? CdsUpdateRegistry : 0, IntPtr.Zero);
        if (result != 0)
            throw new InvalidOperationException($"ChangeDisplaySettingsEx {width}x{height} failed ({result})");
    }

    /// <summary>Show smaller source modes 1:1 in the middle of the screen instead of stretching them.</summary>
    public static void SetCenteredScaling()
    {
        Check(GetDisplayConfigBufferSizes(QdcOnlyActivePaths, out var pathCount, out var modeCount), "GetDisplayConfigBufferSizes");
        var paths = new DisplayConfigPathInfo[pathCount];
        var modes = new DisplayConfigModeInfo[modeCount];
        Check(QueryDisplayConfig(QdcOnlyActivePaths, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero), "QueryDisplayConfig");
        for (var i = 0; i < pathCount; i++)
            paths[i].Scaling = ScalingCentered;
        Check(SetDisplayConfig(pathCount, paths, modeCount, modes,
            SdcApply | SdcUseSuppliedDisplayConfig | SdcSaveToDatabase | SdcAllowChanges), "SetDisplayConfig");
    }

    private static void Check(int result, string what)
    {
        if (result != 0)
            throw new Win32Exception(result, $"{what} failed ({result})");
    }
}

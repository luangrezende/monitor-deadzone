using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace MonitorDeadzone.Native;

[InlineArray(40)]
internal struct Bytes40
{
    private byte _element;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NvTimingExt
{
    public uint Flag;
    public ushort Rr;
    public uint Rrx1k;
    public uint Aspect;
    public ushort Rep;
    public uint Status;
    public Bytes40 Name;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NvTiming
{
    public ushort HVisible;
    public ushort HBorder;
    public ushort HFrontPorch;
    public ushort HSyncWidth;
    public ushort HTotal;
    public byte HSyncPol;
    public ushort VVisible;
    public ushort VBorder;
    public ushort VFrontPorch;
    public ushort VSyncWidth;
    public ushort VTotal;
    public byte VSyncPol;
    public ushort Interlaced;
    public uint Pclk;
    public NvTimingExt Etc;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NvTimingInput
{
    public uint Version;
    public uint Width;
    public uint Height;
    public float Rr;
    // NV_TIMING_FLAG: the bitfields around its anonymous union take three 32-bit units.
    public uint Flag0;
    public uint Flag1;
    public uint Flag2;
    public int Type;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NvViewportF
{
    public float X;
    public float Y;
    public float W;
    public float H;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NvCustomDisplay
{
    public uint Version;
    public uint Width;
    public uint Height;
    public uint Depth;
    public int ColorFormat;
    public NvViewportF SrcPartition;
    public float XRatio;
    public float YRatio;
    public NvTiming Timing;
    public uint HwModeSetOnly;
}

internal sealed class NvApiException(string message) : Exception(message);

/// <summary>NVAPI entry points, resolved by id through nvapi_QueryInterface (ids from NVIDIA/nvapi nvapi_interface.h).</summary>
internal static class NvApi
{
    private const int TimingCurrent = 0;

    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface")]
    private static extern IntPtr QueryInterface(uint id);

    private delegate int InitializeFn();
    private delegate int GetErrorMessageFn(int status, [Out] byte[] message);
    private delegate int GetDisplayIdByDisplayNameFn([MarshalAs(UnmanagedType.LPStr)] string name, out uint displayId);
    private delegate int GetTimingFn(uint displayId, ref NvTimingInput input, out NvTiming timing);
    private delegate int EnumCustomDisplayFn(uint displayId, uint index, ref NvCustomDisplay custom);
    private delegate int TryCustomDisplayFn(ref uint displayIds, uint count, ref NvCustomDisplay custom);
    private delegate int SaveCustomDisplayFn(ref uint displayIds, uint count, uint outputIdOnly, uint monitorIdOnly);
    private delegate int DeleteCustomDisplayFn(ref uint displayIds, uint count, ref NvCustomDisplay custom);

    private static readonly Lazy<bool> Initialized = new(() =>
    {
        Check(Get<InitializeFn>(0x0150E828)(), "NvAPI_Initialize");
        return true;
    });

    private static T Get<T>(uint id) where T : Delegate
    {
        var ptr = QueryInterface(id);
        if (ptr == IntPtr.Zero)
            throw new NvApiException($"NVAPI function 0x{id:X8} is not available in this driver");
        return Marshal.GetDelegateForFunctionPointer<T>(ptr);
    }

    private static void Check(int status, string what)
    {
        if (status == 0)
            return;
        var buffer = new byte[64];
        var text = "";
        var getMessage = QueryInterface(0x6C2D048C);
        if (getMessage != IntPtr.Zero && Marshal.GetDelegateForFunctionPointer<GetErrorMessageFn>(getMessage)(status, buffer) == 0)
            text = Encoding.ASCII.GetString(buffer).TrimEnd('\0');
        throw new NvApiException($"{what} failed ({status} {text})");
    }

    private static void EnsureInitialized()
    {
        try
        {
            _ = Initialized.Value;
        }
        catch (DllNotFoundException)
        {
            throw new NvApiException("nvapi64.dll not found");
        }
    }

    public static uint DisplayId(string deviceName)
    {
        EnsureInitialized();
        Check(Get<GetDisplayIdByDisplayNameFn>(0xAE457190)(deviceName, out var id), "NvAPI_DISP_GetDisplayIdByDisplayName");
        return id;
    }

    public static NvTiming CurrentTiming(uint displayId)
    {
        var input = new NvTimingInput { Version = Version<NvTimingInput>(), Type = TimingCurrent };
        Check(Get<GetTimingFn>(0x175167E9)(displayId, ref input, out var timing), "NvAPI_DISP_GetTiming");
        return timing;
    }

    public static NvCustomDisplay[] CustomDisplays(uint displayId)
    {
        var enumerate = Get<EnumCustomDisplayFn>(0xA2072D59);
        var found = new System.Collections.Generic.List<NvCustomDisplay>();
        while (true)
        {
            var custom = new NvCustomDisplay { Version = Version<NvCustomDisplay>() };
            if (enumerate(displayId, (uint)found.Count, ref custom) != 0)
                return found.ToArray();
            found.Add(custom);
        }
    }

    /// <summary>Source mode of the given width on the unchanged output timing, saved for this monitor.</summary>
    public static void TryAndSave(uint displayId, uint width, NvTiming timing)
    {
        var custom = new NvCustomDisplay
        {
            Version = Version<NvCustomDisplay>(),
            Width = width,
            Height = timing.VVisible,
            Depth = 32,
            SrcPartition = new NvViewportF { W = 1, H = 1 },
            XRatio = 1,
            YRatio = 1,
            Timing = timing,
        };
        var id = displayId;
        Check(Get<TryCustomDisplayFn>(0x1F7DB630)(ref id, 1, ref custom), "NvAPI_DISP_TryCustomDisplay");
        Check(Get<SaveCustomDisplayFn>(0x49882876)(ref id, 1, 1, 1), "NvAPI_DISP_SaveCustomDisplay");
    }

    public static void Delete(uint displayId, NvCustomDisplay custom)
    {
        var id = displayId;
        Check(Get<DeleteCustomDisplayFn>(0x552E5B9B)(ref id, 1, ref custom), "NvAPI_DISP_DeleteCustomDisplay");
    }

    private static uint Version<T>() where T : struct => (uint)Marshal.SizeOf<T>() | (1u << 16);
}

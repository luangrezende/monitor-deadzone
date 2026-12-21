using System.Runtime.InteropServices;
using MonitorDeadzone.Core;
using MonitorDeadzone.Native;

namespace MonitorDeadzone.Tests;

public class NativeLayoutTests
{
    // Sizes of the C structs (MSVC x64, NVAPI pack 8), checked with ctypes against nvapi64.dll.
    [Theory]
    [InlineData(typeof(NvTiming), 96)]
    [InlineData(typeof(NvTimingInput), 32)]
    [InlineData(typeof(NvCustomDisplay), 144)]
    [InlineData(typeof(DevMode), 220)]
    [InlineData(typeof(DisplayConfigPathInfo), 72)]
    [InlineData(typeof(DisplayConfigModeInfo), 64)]
    public void Struct_matches_native_size(Type type, int size) => Assert.Equal(size, Marshal.SizeOf(type));
}

public class DeadzoneMathTests
{
    [Fact]
    public void Desktop_width_removes_the_bar_from_both_sides() =>
        Assert.Equal(3780, DeadzoneMath.DesktopWidth(3840, 30));

    [Theory]
    [InlineData(-1)]
    [InlineData(DeadzoneMath.MaxSidePx + 1)]
    public void Desktop_width_rejects_bars_out_of_range(int side) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => DeadzoneMath.DesktopWidth(3840, side));

    [Fact]
    public void Desktop_width_rejects_bars_that_leave_less_than_half_the_screen() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => DeadzoneMath.DesktopWidth(640, 200));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(30, 30)]
    [InlineData(3839, 0)]
    [InlineData(3809, 30)]
    public void Click_distance_counts_columns_outside_the_clicked_one(int x, int expected) =>
        Assert.Equal(expected, DeadzoneMath.DistanceFromEdge(x, 3840));

    [Fact]
    public void Click_distance_is_capped_at_the_maximum_bar() =>
        Assert.Equal(DeadzoneMath.MaxSidePx, DeadzoneMath.DistanceFromEdge(1920, 3840));

    [Fact]
    public void State_reports_bar_width_from_desktop_and_native_width()
    {
        var state = new DisplayState(@"\\.\DISPLAY1", 3840, 2160, 3780, 2160);
        Assert.Equal(30, state.SidePx);
        Assert.False(state.IsFull);
    }
}

public class AppSettingsTests
{
    [Fact]
    public void Settings_survive_a_save_and_load()
    {
        var path = Path.Combine(Path.GetTempPath(), $"deadzone-{Guid.NewGuid():N}", "settings.json");
        new AppSettings { SidePx = 34, StartWithWindows = false, AutoReapply = false, Language = "en" }.Save(path);

        var loaded = AppSettings.Load(path);

        Assert.Equal((34, false, false, "en"), (loaded.SidePx, loaded.StartWithWindows, loaded.AutoReapply, loaded.Language));
        Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
    }

    [Fact]
    public void Corrupt_settings_fall_back_to_defaults()
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, "{ not json");

        var loaded = AppSettings.Load(path);

        Assert.Equal(0, loaded.SidePx);
        File.Delete(path);
    }

    [Fact]
    public void New_settings_default_to_portuguese() => Assert.Equal("pt", new AppSettings().Language);

    [Fact]
    public void Every_string_exists_in_both_languages() =>
        Assert.Equal(Loc.Pt.Keys.Order(), Loc.En.Keys.Order());
}

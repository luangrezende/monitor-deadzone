using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using MonitorDeadzone.Core;
using MonitorDeadzone.Native;

namespace MonitorDeadzone;

public partial class App : Application
{
    private const string InstanceName = @"Local\MonitorDeadzone.Instance";
    private const string ShowSignalName = @"Local\MonitorDeadzone.Show";

    private Mutex? _instance;
    private EventWaitHandle? _showSignal;
    private TrayIcon? _tray;
    private MainWindow? _window;
    private readonly DispatcherTimer _reapplyTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private bool _suppressReapply;

    internal static new App Current => (App)Application.Current;
    internal DeadzoneService Service { get; } = new();
    internal AppSettings Settings { get; private set; } = new();
    internal bool IsExiting { get; private set; }
    internal bool IsBusy { get; private set; }

    /// <summary>Raised on the UI thread after any display change, ours or from Windows.</summary>
    internal event Action? DisplayChanged;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _instance = new Mutex(true, InstanceName, out var isFirst);
        if (!isFirst)
        {
            SignalRunningInstance();
            Shutdown();
            return;
        }

        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignalName);
        var listener = new Thread(() =>
        {
            while (_showSignal.WaitOne())
                Dispatcher.BeginInvoke(ShowMainWindow);
        }) { IsBackground = true };
        listener.Start();

        Settings = AppSettings.Load(AppSettings.DefaultPath);
        Loc.Instance.Language = Settings.Language;
        if (Environment.ProcessPath is { } exe)
            Autostart.Set(Settings.StartWithWindows, exe);

        _window = new MainWindow();
        _tray = new TrayIcon();
        _reapplyTimer.Tick += async (_, _) =>
        {
            _reapplyTimer.Stop();
            await ReapplyIfUndoneAsync();
        };
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        if (!e.Args.Contains(Autostart.TrayArgument))
            ShowMainWindow();
        _ = ReapplyIfUndoneAsync();
    }

    private static void SignalRunningInstance()
    {
        try
        {
            using var signal = EventWaitHandle.OpenExisting(ShowSignalName);
            signal.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            // The first instance is still starting; it shows its own window.
        }
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        DisplayChanged?.Invoke();
        _reapplyTimer.Stop();
        _reapplyTimer.Start();
    });

    internal void ShowMainWindow()
    {
        if (_window is null)
            return;
        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
            _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    internal void SaveSettings() => Settings.Save(AppSettings.DefaultPath);

    internal DisplayState? TryGetState()
    {
        try
        {
            return Service.GetState();
        }
        catch (Exception ex) when (ex is NvApiException or Win32Exception or DllNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Runs a display change off the UI thread; errors go to a message box.</summary>
    internal async Task<bool> ChangeDisplayAsync(Action change)
    {
        if (IsBusy)
            return false;
        IsBusy = true;
        DisplayChanged?.Invoke();
        try
        {
            await Task.Run(change);
            return true;
        }
        catch (Exception ex) when (ex is NvApiException or Win32Exception or InvalidOperationException or ArgumentOutOfRangeException)
        {
            MessageBox.Show(Loc.Instance.Format("Error", ex.Message), Loc.Instance["AppTitle"],
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        finally
        {
            IsBusy = false;
            DisplayChanged?.Invoke();
        }
    }

    internal async Task ApplyAsync(int sidePx)
    {
        if (await ChangeDisplayAsync(() => Service.Apply(sidePx)))
        {
            Settings.SidePx = sidePx;
            SaveSettings();
        }
    }

    /// <summary>Shows the native desktop with the test pattern, then applies what the user picked (or the old value).</summary>
    internal async Task<int?> FindDeadLineAsync()
    {
        _suppressReapply = true;
        try
        {
            if (!await ChangeDisplayAsync(Service.ShowNativeTemporarily))
                return null;
            await Task.Delay(800);
            var pattern = new TestPatternWindow();
            pattern.ShowDialog();
            var picked = pattern.Result;
            var side = picked ?? Settings.SidePx;
            if (side > 0)
                await ApplyAsync(side);
            else
                await ChangeDisplayAsync(Service.RestoreFull);
            return picked;
        }
        finally
        {
            _suppressReapply = false;
        }
    }

    /// <summary>Driver updates and some games reset the desktop to the native size; put the dead zone back.</summary>
    private async Task ReapplyIfUndoneAsync()
    {
        if (_suppressReapply || IsBusy || !Settings.AutoReapply || Settings.SidePx == 0)
            return;
        var state = await Task.Run(TryGetState);
        if (state is { IsFull: true })
            await ChangeDisplayAsync(() => Service.Apply(Settings.SidePx));
    }

    internal void Quit()
    {
        IsExiting = true;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _tray?.Dispose();
        _window?.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _instance?.Dispose();
        _showSignal?.Dispose();
        base.OnExit(e);
    }
}

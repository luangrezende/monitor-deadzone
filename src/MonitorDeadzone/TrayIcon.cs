using System;
using System.Windows;
using MonitorDeadzone.Core;
using Forms = System.Windows.Forms;

namespace MonitorDeadzone;

/// <summary>Notification area icon: status tooltip, quick apply / full screen, open and exit.</summary>
internal sealed class TrayIcon : IDisposable
{
    private static TrayIcon? _current;
    private bool _disposed;

    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ToolStripMenuItem _open = new();
    private readonly Forms.ToolStripMenuItem _apply = new();
    private readonly Forms.ToolStripMenuItem _full = new();
    private readonly Forms.ToolStripMenuItem _exit = new();

    private static App App => App.Current;

    public TrayIcon()
    {
        var resource = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"))!;
        using var stream = resource.Stream;
        _icon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize),
            Visible = true,
            ContextMenuStrip = new Forms.ContextMenuStrip(),
        };
        _icon.ContextMenuStrip.Items.AddRange([_open, new Forms.ToolStripSeparator(), _apply, _full, new Forms.ToolStripSeparator(), _exit]);
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                App.ShowMainWindow();
        };
        _open.Click += (_, _) => App.ShowMainWindow();
        _apply.Click += async (_, _) => await App.ApplyAsync(App.Settings.SidePx);
        _full.Click += async (_, _) => await App.ApplyAsync(0);
        _exit.Click += (_, _) => App.Quit();
        _open.Font = new System.Drawing.Font(_open.Font, System.Drawing.FontStyle.Bold);
        _icon.ContextMenuStrip.Opening += (_, _) => Render();

        App.DisplayChanged += Render;
        Loc.Instance.PropertyChanged += (_, _) => Render();
        _current = this;
        Render();
    }

    public static void ShowHint(string text) =>
        _current?._icon.ShowBalloonTip(3000, Loc.Instance["AppTitle"], text, Forms.ToolTipIcon.None);

    private void Render()
    {
        var loc = Loc.Instance;
        var state = App.TryGetState();
        var side = state?.SidePx ?? 0;
        _icon.Text = side > 0 ? loc.Format("TrayTip", side) : loc["TrayTipOff"];
        _open.Text = loc["TrayOpen"];
        _apply.Text = loc.Format("TrayApply", App.Settings.SidePx);
        _apply.Visible = App.Settings.SidePx > 0 && side != App.Settings.SidePx;
        _full.Text = loc["Full"];
        _full.Enabled = state is { IsFull: false };
        _exit.Text = loc["TrayExit"];
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        App.DisplayChanged -= Render;
        _icon.Visible = false;
        _icon.Dispose();
        _current = null;
    }
}

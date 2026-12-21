using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MonitorDeadzone.Core;

namespace MonitorDeadzone;

public partial class MainWindow : Window
{
    private const double PreviewInnerWidth = 374;

    private DisplayState? _state;
    private bool _syncing;
    private bool _toldAboutTray;

    private static App App => App.Current;

    public MainWindow()
    {
        InitializeComponent();
        SideSlider.Maximum = DeadzoneMath.MaxSidePx;
        StartWithWindowsBox.IsChecked = App.Settings.StartWithWindows;
        AutoReapplyBox.IsChecked = App.Settings.AutoReapply;
        LanguageBox.SelectedItem = LanguageBox.Items.Cast<ComboBoxItem>()
            .First(i => (string)i.Tag == Loc.Instance.Language);

        App.DisplayChanged += Refresh;
        Loc.Instance.PropertyChanged += (_, _) => Render();
        Refresh();
        SetSide(_state?.SidePx ?? App.Settings.SidePx);
    }

    private int Side => (int)SideSlider.Value;

    private void Refresh()
    {
        _state = App.TryGetState();
        Render();
    }

    private void SetSide(int side)
    {
        _syncing = true;
        SideSlider.Value = DeadzoneMath.Clamp(side);
        SideBox.Text = Side.ToString();
        _syncing = false;
        Render();
    }

    private void Render()
    {
        var loc = Loc.Instance;
        var busy = App.IsBusy;
        if (_state is null)
        {
            SubtitleText.Text = loc["NoNvidia"];
            StatusText.Text = "";
            ApplyButton.IsEnabled = FullButton.IsEnabled = FindButton.IsEnabled = false;
            return;
        }

        SubtitleText.Text = loc.Format("Subtitle", _state.NativeWidth, _state.NativeHeight);
        var usable = _state.NativeWidth - 2 * Side;
        UsableText.Text = loc.Format("Usable", usable);
        var bar = Side == 0 ? 0 : Math.Max(1.5, PreviewInnerWidth * Side / _state.NativeWidth);
        LeftBarColumn.Width = RightBarColumn.Width = new GridLength(bar);

        StatusText.Text = busy ? loc["StatusBusy"]
            : Side != _state.SidePx ? loc.Format("StatusPending", Side)
            : _state.IsFull ? loc["StatusFull"]
            : loc.Format("StatusApplied", _state.SidePx, _state.DesktopWidth, _state.DesktopHeight);

        ApplyButton.IsEnabled = !busy && Side != _state.SidePx;
        FullButton.IsEnabled = !busy && !_state.IsFull;
        FindButton.IsEnabled = !busy;
    }

    private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing || SideBox is null)
            return;
        SetSide((int)e.NewValue);
    }

    private void OnMinus(object sender, RoutedEventArgs e) => SetSide(Side - 1);

    private void OnPlus(object sender, RoutedEventArgs e) => SetSide(Side + 1);

    private void OnBoxCommit(object sender, RoutedEventArgs e) =>
        SetSide(int.TryParse(SideBox.Text, out var value) ? value : Side);

    private void OnBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            OnBoxCommit(sender, e);
        else if (e.Key == Key.Up)
            SetSide(Side + 1);
        else if (e.Key == Key.Down)
            SetSide(Side - 1);
    }

    private async void OnApply(object sender, RoutedEventArgs e)
    {
        OnBoxCommit(sender, e);
        await App.ApplyAsync(Side);
    }

    private async void OnFull(object sender, RoutedEventArgs e)
    {
        await App.ApplyAsync(0);
        SetSide(0);
    }

    private async void OnFind(object sender, RoutedEventArgs e)
    {
        if (await App.FindDeadLineAsync() is { } picked)
            SetSide(picked);
        Activate();
    }

    private void OnStartWithWindows(object sender, RoutedEventArgs e)
    {
        App.Settings.StartWithWindows = StartWithWindowsBox.IsChecked == true;
        if (Environment.ProcessPath is { } exe)
            Autostart.Set(App.Settings.StartWithWindows, exe);
        App.SaveSettings();
    }

    private void OnAutoReapply(object sender, RoutedEventArgs e)
    {
        App.Settings.AutoReapply = AutoReapplyBox.IsChecked == true;
        App.SaveSettings();
    }

    private void OnLanguage(object sender, SelectionChangedEventArgs e)
    {
        if (LanguageBox.SelectedItem is not ComboBoxItem { Tag: string language } || language == Loc.Instance.Language)
            return;
        Loc.Instance.Language = language;
        App.Settings.Language = language;
        App.SaveSettings();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (App.IsExiting)
            return;
        e.Cancel = true;
        Hide();
        if (!_toldAboutTray)
        {
            _toldAboutTray = true;
            TrayIcon.ShowHint(Loc.Instance["StillRunning"]);
        }
    }
}

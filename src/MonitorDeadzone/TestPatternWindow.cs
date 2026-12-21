using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using MonitorDeadzone.Core;

namespace MonitorDeadzone;

/// <summary>
/// Full-screen solid colour with pixel rulers on both edges. The user clicks the first good column
/// after each dead line; the wider side becomes the bar width.
/// </summary>
internal sealed class TestPatternWindow : Window
{
    private static readonly Color[] Backgrounds =
    [
        Colors.White, Color.FromRgb(255, 0, 0), Color.FromRgb(0, 255, 0), Color.FromRgb(0, 0, 255),
        Color.FromRgb(128, 128, 128), Colors.Black,
    ];

    private readonly PatternSurface _surface = new();

    public int? Result { get; private set; }

    public TestPatternWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        Left = 0;
        Top = 0;
        WindowState = WindowState.Maximized;
        Cursor = Cursors.Cross;
        Content = _surface;
        KeyDown += OnKey;
        Loaded += (_, _) => Activate();
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                break;
            case Key.Enter when _surface.Picked is { } picked:
                Result = picked;
                Close();
                break;
            case Key.Space:
                _surface.NextColour();
                break;
        }
    }

    private sealed class PatternSurface : FrameworkElement
    {
        private const int RulerSpan = DeadzoneMath.MaxSidePx;
        private int _colour;
        private int? _left;
        private int? _right;
        private int? _hoverColumn;

        public int? Picked => _left is null && _right is null ? null : Math.Max(_left ?? 0, _right ?? 0);

        public PatternSurface()
        {
            MouseMove += (_, e) =>
            {
                _hoverColumn = Column(e.GetPosition(this).X);
                InvalidateVisual();
            };
            MouseLeftButtonUp += (_, e) =>
            {
                var column = Column(e.GetPosition(this).X);
                var distance = DeadzoneMath.DistanceFromEdge(column, WidthPx);
                if (column < WidthPx / 2)
                    _left = distance;
                else
                    _right = distance;
                InvalidateVisual();
            };
            MouseRightButtonUp += (_, _) => NextColour();
        }

        public void NextColour()
        {
            _colour = (_colour + 1) % Backgrounds.Length;
            InvalidateVisual();
        }

        private double Scale => VisualTreeHelper.GetDpi(this).DpiScaleX;
        private int WidthPx => (int)Math.Round(ActualWidth * Scale);
        private int Column(double x) => Math.Clamp((int)Math.Floor(x * Scale), 0, WidthPx - 1);

        /// <summary>Device pixel column to a DIP rectangle one pixel wide.</summary>
        private Rect ColumnRect(int column, double top, double height) =>
            new(column / Scale, top, 1 / Scale, height);

        protected override void OnRender(DrawingContext dc)
        {
            var background = Backgrounds[_colour];
            var light = background.R * 0.3 + background.G * 0.59 + background.B * 0.11 > 140;
            var ink = new SolidColorBrush(light ? Colors.Black : Colors.White);
            var marker = new SolidColorBrush(Color.FromRgb(255, 140, 0));
            var width = WidthPx;
            var height = ActualHeight;
            var middle = height / 2;

            dc.DrawRectangle(new SolidColorBrush(background), null, new Rect(0, 0, ActualWidth, height));

            // Faint full-height guides every 10 px make the dead line easy to place against the ruler.
            var guide = new SolidColorBrush(Color.FromArgb(70, ink.Color.R, ink.Color.G, ink.Color.B));
            for (var px = 0; px <= RulerSpan; px += 5)
            {
                var length = px % 50 == 0 ? 140 : px % 10 == 0 ? 90 : 40;
                foreach (var column in new[] { px, width - 1 - px })
                {
                    if (px % 10 == 0)
                        dc.DrawRectangle(guide, null, ColumnRect(column, 0, height));
                    dc.DrawRectangle(ink, null, ColumnRect(column, middle - length / 2.0, length));
                    if (px % 10 == 0 && px > 0)
                    {
                        // Three staggered rows so the 10 px labels don't overlap.
                        var row = px / 10 % 3;
                        DrawText(dc, px.ToString(CultureInfo.InvariantCulture), column / Scale, middle + 76 + row * 18,
                            ink, 11, center: true);
                    }
                }
            }

            if (_left is { } left)
                dc.DrawRectangle(marker, null, ColumnRect(left, 0, height));
            if (_right is { } right)
                dc.DrawRectangle(marker, null, ColumnRect(width - 1 - right, 0, height));

            var loc = Loc.Instance;
            if (_hoverColumn is { } hover)
            {
                dc.DrawRectangle(ink, null, ColumnRect(hover, 0, height));
                var label = loc.Format("PatternHover", DeadzoneMath.DistanceFromEdge(hover, width));
                var x = hover / Scale + (hover < width / 2 ? 12 : -12);
                DrawText(dc, label, x, middle - 110, ink, 16, alignRight: hover >= width / 2);
            }

            var summary = loc.Format("PatternPick",
                _left?.ToString(CultureInfo.InvariantCulture) ?? loc["NotSet"],
                _right?.ToString(CultureInfo.InvariantCulture) ?? loc["NotSet"],
                Picked?.ToString(CultureInfo.InvariantCulture) ?? loc["NotSet"]);
            var panel = new Rect(ActualWidth / 2 - 420, height * 0.22, 840, 96);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(225, 20, 20, 20)), null, panel, 10, 10);
            var white = Brushes.White;
            DrawText(dc, loc["PatternHelp"], ActualWidth / 2, panel.Top + 18, white, 15, center: true, maxWidth: 800);
            DrawText(dc, summary, ActualWidth / 2, panel.Top + 54, white, 20, center: true, bold: true);
        }

        private void DrawText(DrawingContext dc, string text, double x, double y, Brush brush, double size,
            bool center = false, bool alignRight = false, double maxWidth = 0, bool bold = false)
        {
            var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal,
                    FontStretches.Normal), size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            if (maxWidth > 0)
                formatted.MaxTextWidth = maxWidth;
            var left = center ? x - formatted.Width / 2 : alignRight ? x - formatted.Width : x;
            dc.DrawText(formatted, new Point(left, y));
        }
    }
}

using System;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using WpfApp = System.Windows.Application;

namespace TaskbarLumos.OSD;

public sealed class OsdService
{
    private readonly Dispatcher _ui;
    private OsdWindow? _win;
    private readonly DispatcherTimer _hideTimer;

    public OsdService()
    {
        // In mixed WPF+WinForms projects, always fully qualify/alias WPF Application. [web:291]
        // Prefer the UI dispatcher. [web:340]
        _ui = WpfApp.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
        _hideTimer.Tick += (_, __) => Hide();
    }

    public void ShowAtPoint(string mode, int value0to100, int x, int y)
    {
        _ui.Invoke(() =>
        {
            _win ??= new OsdWindow();
            _win.SetModeAndValue(mode, value0to100);

            var screen = Forms.Screen.FromPoint(new System.Drawing.Point(x, y));
            var wa = screen.WorkingArea;

            // Convert physical pixels -> WPF DIPs using the window DPI scale. [web:371]
            var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(_win);
            double scaleX = dpi.DpiScaleX;
            double scaleY = dpi.DpiScaleY;

            // Center horizontally on that monitor.
            double centerXPx = wa.Left + wa.Width / 2.0;
            _win.Left = (centerXPx / scaleX) - (_win.Width / 2.0);

            // Vertical position: top with a small margin (Windows-flyout-like).
            double topPx = wa.Top + 20;
            _win.Top = topPx / scaleY;

            if (!_win.IsVisible)
                _win.Show();

            _win.Opacity = 1;

            _hideTimer.Stop();
            _hideTimer.Start();
        });
    }

    public void Hide()
    {
        _ui.Invoke(() =>
        {
            _hideTimer.Stop();
            if (_win is { IsVisible: true })
                _win.Hide();
        });
    }
}

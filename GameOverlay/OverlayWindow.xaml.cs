using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace GameOverlay
{
    public partial class OverlayWindow : Window
    {
        IntPtr hwnd;

        public OverlayWindow() => InitializeComponent();

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            hwnd = new WindowInteropHelper(this).Handle;
            // Click-through, never takes focus, hidden from Alt+Tab
            const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x08000000;
            Native.SetWindowLong(hwnd, GWL_EXSTYLE, Native.GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_LAYERED | WS_EX_NOACTIVATE);
        }

        internal void Render(Snapshot d, float? fps, double[] frameTimes, Settings s, Native.RECT mon)
        {
            View.Render(d, fps, frameTimes, s);
            if (!IsVisible) Show();
            UpdateLayout();
            Place(s.Position, mon);
        }

        // Positions in physical pixels on the game's monitor and re-asserts topmost (games often push themselves above)
        void Place(string pos, Native.RECT m)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            int w = (int)(ActualWidth * dpi.DpiScaleX), h = (int)(ActualHeight * dpi.DpiScaleY), pad = 8;
            int x = pos.EndsWith("Right") ? m.Right - w - pad : pos.EndsWith("Center") ? (m.Left + m.Right - w) / 2 : m.Left + pad;
            int y = pos.StartsWith("Bottom") ? m.Bottom - h - pad : m.Top + pad;
            const uint SWP_NOSIZE = 0x1, SWP_NOACTIVATE = 0x10;
            Native.SetWindowPos(hwnd, new IntPtr(-1) /*HWND_TOPMOST*/, x, y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
        }
    }
}

using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace GameOverlay
{
    public partial class SettingsWindow : Window
    {
        Settings draft; // edits go here and reach the overlay only on "Aplicar"

        public record FontChoice(string Name, string Family);

        // All ship with Windows 11; "Segoe UI Variable" falls back to Segoe UI on Windows 10
        static readonly FontChoice[] FontChoices =
        {
            new("Consolas (padrão)", "Consolas"),
            new("Segoe UI (Windows)", "Segoe UI Variable Display, Segoe UI"),
            new("Cascadia Mono", "Cascadia Mono"),
            new("Cascadia Code", "Cascadia Code"),
            new("Bahnschrift", "Bahnschrift"),
            new("Lucida Console", "Lucida Console"),
            new("Courier New", "Courier New"),
            new("Arial", "Arial"),
            new("Verdana", "Verdana"),
            new("Trebuchet MS", "Trebuchet MS"),
        };

        OverlayView preview;
        Viewbox previewBox;
        readonly System.Windows.Threading.DispatcherTimer previewTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
        readonly Random rnd = new();
        float fakeCpu = 38, fakeGpu = 90;
        readonly int? fakeBattery = WinForms.SystemInformation.PowerStatus.BatteryChargeStatus.HasFlag(WinForms.BatteryChargeStatus.NoSystemBattery) ? null : 76;

        public SettingsWindow()
        {
            InitializeComponent();
            FontBox.ItemsSource = FontChoices;
            Tabs.ApplyTemplate();
            preview = (OverlayView)Tabs.Template.FindName("Preview", Tabs);
            previewBox = (Viewbox)Tabs.Template.FindName("PreviewBox", Tabs);
            previewTimer.Tick += (_, _) => RefreshPreview();
            Version.Text = "versão " + typeof(App).Assembly.GetName().Version.ToString(3);
            IsVisibleChanged += (_, _) =>
            {
                if (IsVisible) { Load(); previewTimer.Start(); } else { previewTimer.Stop(); StopRecording(); } // no preview work while hidden
            };
            StateChanged += (_, _) =>
            {
                if (WindowState == WindowState.Minimized && App.S.MinimizeToTray) { Hide(); WindowState = WindowState.Normal; }
                // Without the native frame a maximized window spills past the screen edge by the resize border
                BorderThickness = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            };
            // Cheap dirty check after any click or key, instead of change notifications on every setting
            PreviewMouseUp += (_, _) => Dispatcher.BeginInvoke(() => UpdateStatus());
            PreviewKeyUp += (_, _) => UpdateStatus();
        }

        /// <summary>Draws the preview overlay with the options being edited, using made-up but lively numbers.</summary>
        void RefreshPreview()
        {
            if (draft == null || preview == null) return;
            fakeCpu = Math.Clamp(fakeCpu + rnd.Next(-6, 7), 15, 75);
            fakeGpu = Math.Clamp(fakeGpu + rnd.Next(-4, 5), 70, 99);
            float fps = 140 + rnd.Next(0, 8);
            var ft = new double[60];
            for (int i = 0; i < ft.Length; i++) ft[i] = 1000.0 / fps + rnd.NextDouble() - 0.5 + (rnd.Next(30) == 0 ? 9 : 0);
            var d = new Snapshot
            {
                CpuLoad = fakeCpu, CpuTemp = 62, GpuLoad = fakeGpu, GpuTemp = 68, VramUsedMb = 5530, VramTotalMb = 8192,
                RamUsedGb = 12.4, RamTotalGb = 32, BatteryPct = fakeBattery,
            };
            preview.Render(d, fps, ft, draft);
            string pos = draft.Position ?? "TopLeft";
            previewBox.HorizontalAlignment = pos.EndsWith("Right") ? HorizontalAlignment.Right : pos.EndsWith("Center") ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            previewBox.VerticalAlignment = VerticalAlignment.Center;
        }

        void Load()
        {
            draft = App.S.Clone();
            DataContext = draft;
            if (FindName("Pos" + draft.Position) is RadioButton p) p.IsChecked = true;
            if (FindName("Theme" + draft.Theme) is RadioButton t) t.IsChecked = true;
            recording = false;
            savedTimer.Stop();
            ShowHotkey();
            ApplyTheme(draft.Theme);
            UpdateStatus();
            RefreshPreview();
        }

        bool Dirty => JsonSerializer.Serialize(draft) != JsonSerializer.Serialize(App.S);

        void UpdateStatus(bool justApplied = false)
        {
            if (draft == null) return;
            bool dirty = Dirty;
            StatusIcon.Text = justApplied ? "" : "";
            Status.Text = justApplied ? "Pronto, já está no overlay." : dirty ? "Você tem alterações que ainda não foram aplicadas." : "";
        }
        void UpdateStatus() { UpdateStatus(false); RefreshPreview(); }

        void ApplyClick(object sender, RoutedEventArgs e)
        {
            StopRecording();
            bool hotkeyOk = App.Apply(draft);
            UpdateStatus(true);
            if (!hotkeyOk) { StatusIcon.Text = "\uE7BA"; Status.Text = $"Outro programa já usa {draft.Hotkey}. Escolha outro atalho."; }
        }

        // Gravação do atalho: clique no botão e aperte a combinação
        bool recording;

        void ShowHotkey(string message = null, bool error = false)
        {
            bool has = !string.IsNullOrEmpty(draft?.Hotkey);
            HotkeyBox.SetResourceReference(BorderBrushProperty, recording ? "Accent" : "CtrlStroke");
            HotkeyBox.BorderThickness = new Thickness(recording ? 2 : 1);
            HotkeyClearButton.Visibility = has && !recording ? Visibility.Visible : Visibility.Hidden;
            if (message != null || recording || !has)
            {
                var hint = new TextBlock { Margin = new Thickness(6, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
                if (message != null && !recording) // aviso depois de salvar: ícone + texto
                    hint.Inlines.Add(new System.Windows.Documents.Run(error ? "\uE7BA  " : "\uE73E  ") { FontFamily = (FontFamily)FindResource("Icons"), FontSize = 12 });
                hint.Inlines.Add(message ?? (recording ? "Aperte a combinação..." : "Sem atalho"));
                if (error) hint.Foreground = new SolidColorBrush(Color.FromRgb(0xE8, 0x4A, 0x3C));
                else hint.SetResourceReference(TextBlock.ForegroundProperty, message != null || recording ? "Accent" : "TextSec");
                System.Windows.Automation.AutomationProperties.SetName(HotkeyBox, "Atalho: " + (message ?? draft?.Hotkey));
                HotkeyBox.Content = hint;
                return;
            }
            System.Windows.Automation.AutomationProperties.SetName(HotkeyBox, "Atalho");
            // uma "tecla" para cada parte: Ctrl, Alt, O
            var keys = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var part in draft.Hotkey.Split('+'))
            {
                var cap = new Border
                {
                    CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1, 1, 1, 2),
                    Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 4, 0), MinWidth = 26,
                    Child = new TextBlock { Text = part, FontSize = 12, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center },
                };
                cap.SetResourceReference(Border.BackgroundProperty, "Keycap");
                cap.SetResourceReference(Border.BorderBrushProperty, "KeycapStroke");
                keys.Children.Add(cap);
            }
            HotkeyBox.Content = keys;
        }

        void HotkeyClick(object sender, RoutedEventArgs e)
        {
            recording = true;
            GlobalHotkey.Set(""); // senão o atalho atual é engolido pelo Windows antes de chegar aqui
            ShowHotkey();
        }

        void HotkeyClear(object sender, RoutedEventArgs e) { StopRecording(); draft.Hotkey = ""; SaveHotkey(); }

        readonly System.Windows.Threading.DispatcherTimer savedTimer = new() { Interval = TimeSpan.FromSeconds(2) };

        /// <summary>Grava o atalho na hora e avisa dentro do próprio campo: "Salvo", ou em vermelho se outro programa já usa.</summary>
        void SaveHotkey()
        {
            string wanted = draft.Hotkey;
            bool ok = App.SaveHotkey(wanted);
            if (!ok) draft.Hotkey = App.S.Hotkey; // volta para o que continua valendo
            ShowHotkey(ok ? (string.IsNullOrEmpty(wanted) ? "Atalho removido" : "Salvo") : $"{wanted} já é usado", error: !ok);
            savedTimer.Stop();
            savedTimer.Tick -= HideSaved; savedTimer.Tick += HideSaved;
            savedTimer.Interval = TimeSpan.FromSeconds(ok ? 2 : 4);
            savedTimer.Start();
            UpdateStatus();
        }

        void HideSaved(object sender, EventArgs e) { savedTimer.Stop(); if (!recording) ShowHotkey(); }

        void StopRecording()
        {
            if (!recording) return;
            recording = false;
            GlobalHotkey.Set(App.S.Hotkey);
            ShowHotkey();
        }

        protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            if (!recording) { base.OnPreviewKeyDown(e); return; }
            e.Handled = true;
            var key = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;
            if (key == System.Windows.Input.Key.Escape) { StopRecording(); return; }
            if (key is System.Windows.Input.Key.LeftCtrl or System.Windows.Input.Key.RightCtrl or System.Windows.Input.Key.LeftAlt
                or System.Windows.Input.Key.RightAlt or System.Windows.Input.Key.LeftShift or System.Windows.Input.Key.RightShift
                or System.Windows.Input.Key.LWin or System.Windows.Input.Key.RWin) return; // espera a tecla principal
            var text = GlobalHotkey.FromKeys(key, System.Windows.Input.Keyboard.Modifiers);
            if (text == null) { ShowHotkey("Use Ctrl, Alt, Shift ou Win junto", error: true); return; }
            draft.Hotkey = text;
            StopRecording();
            SaveHotkey();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            // With Mica the frame is extended over the whole window and DWM would still paint its own
            // caption buttons under ours; dropping WS_SYSMENU stops that (minimize/close are our buttons)
            var hwnd = new WindowInteropHelper(this).Handle;
            const int GWL_STYLE = -16, WS_SYSMENU = 0x80000;
            Native.SetWindowLong(hwnd, GWL_STYLE, Native.GetWindowLong(hwnd, GWL_STYLE) & ~WS_SYSMENU);
        }

        void CancelClick(object sender, RoutedEventArgs e) => Hide();
        void MinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        void CloseClick(object sender, RoutedEventArgs e) => Close();

        protected override void OnClosing(CancelEventArgs e)
        {
            if (App.Quitting) return;
            if (App.S.CloseToTray) { e.Cancel = true; Hide(); return; }
            App.Quit();
        }

        void PositionChecked(object sender, RoutedEventArgs e) { if (draft != null) draft.Position = (string)((FrameworkElement)sender).Tag; }

        void ThemeChecked(object sender, RoutedEventArgs e)
        {
            if (draft == null) return;
            draft.Theme = (string)((FrameworkElement)sender).Tag;
            ApplyTheme(draft.Theme); // preview right away: it only affects this window
        }

        void PickColor(object sender, RoutedEventArgs e)
        {
            var b = (Button)sender;
            var prop = typeof(Settings).GetProperty((string)b.Tag);
            var dlg = new WinForms.ColorDialog { FullOpen = true };
            try { var c = (Color)ColorConverter.ConvertFromString((string)prop.GetValue(draft)); dlg.Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B); } catch { }
            if (dlg.ShowDialog() != WinForms.DialogResult.OK) return;
            prop.SetValue(draft, $"#{dlg.Color.R:X2}{dlg.Color.G:X2}{dlg.Color.B:X2}");
            // Settings has no change notifications, so refresh this row's bindings by hand
            DataContext = null; DataContext = draft;
            UpdateStatus();
        }

        // ---------- Tema (Windows 11: Mica + cores do Fluent) ----------

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins m);
        [StructLayout(LayoutKind.Sequential)] struct Margins { public int L, R, T, B; }

        static bool SystemIsDark() =>
            Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is int v && v == 0;

        void ApplyTheme(string theme)
        {
            bool dark = theme == "Dark" || (theme != "Light" && SystemIsDark());
            var hwnd = new WindowInteropHelper(this).EnsureHandle();
            int on = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, 20 /*USE_IMMERSIVE_DARK_MODE*/, ref on, 4);

            bool mica = Environment.OSVersion.Version.Build >= 22621;
            if (mica)
            {
                Background = Brushes.Transparent;
                HwndSource.FromHwnd(hwnd).CompositionTarget.BackgroundColor = Colors.Transparent;
                var m = new Margins { L = -1, R = -1, T = -1, B = -1 };
                DwmExtendFrameIntoClientArea(hwnd, ref m);
                int backdrop = 2; // DWMSBT_MAINWINDOW = Mica
                DwmSetWindowAttribute(hwnd, 38 /*SYSTEMBACKDROP_TYPE*/, ref backdrop, 4);
            }
            else Background = Hex(dark ? "#202020" : "#F3F3F3");

            // Fluent design tokens (WinUI 3 default values)
            Set("Text", dark ? "#FFFFFF" : "#E4000000");
            Set("TextSec", dark ? "#C5FFFFFF" : "#9E000000");
            Set("Card", dark ? "#0DFFFFFF" : "#B3FFFFFF");
            Set("CardStroke", dark ? "#33000000" : "#0F000000");
            Set("Ctrl", dark ? "#0FFFFFFF" : "#B3FFFFFF");
            Set("CtrlHover", dark ? "#15FFFFFF" : "#80F9F9F9");
            Set("CtrlStroke", dark ? "#18FFFFFF" : "#29000000");
            Set("Strong", dark ? "#8BFFFFFF" : "#72000000");
            Set("Accent", dark ? "#60CDFF" : "#005FB8");
            Set("OnAccent", dark ? "#000000" : "#FFFFFF");
            Set("NavHover", dark ? "#0FFFFFFF" : "#0A000000");
            Set("NavSel", dark ? "#15FFFFFF" : "#0F000000");
            Set("Footer", dark ? "#26000000" : "#80FFFFFF");
            Set("ThumbBg", dark ? "#454545" : "#FFFFFF");
            Set("Flyout", dark ? "#2C2C2C" : "#F9F9F9");
            Set("Keycap", dark ? "#1FFFFFFF" : "#FFFFFF");
            Set("KeycapStroke", dark ? "#2EFFFFFF" : "#38000000");
            Foreground = (Brush)Resources["Text"]; // a DynamicResource on the window's own Foreground never picked these up
        }

        void Set(string key, string hex) => Resources[key] = Hex(hex);
        static SolidColorBrush Hex(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    }
}

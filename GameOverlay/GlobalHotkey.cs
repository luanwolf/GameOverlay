using System;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace GameOverlay
{
    /// <summary>Atalho de teclado que funciona em qualquer lugar, até com o jogo em foco (RegisterHotKey).</summary>
    static class GlobalHotkey
    {
        const int Id = 1, WM_HOTKEY = 0x312;
        const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_WIN = 8, MOD_NOREPEAT = 0x4000;
        static HwndSource window;
        static readonly KeyGestureConverter converter = new();

        public static event Action Pressed;

        [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        /// <summary>Troca o atalho; vazio desliga. False se o texto não vale ou outro programa já usa a combinação.</summary>
        public static bool Set(string text)
        {
            if (window == null)
            {
                window = new HwndSource(new HwndSourceParameters("GameOverlay.Hotkey") { ParentWindow = new IntPtr(-3) }); // janela só de mensagens
                window.AddHook(Hook);
            }
            UnregisterHotKey(window.Handle, Id);
            if (string.IsNullOrWhiteSpace(text)) return true;
            var g = Parse(text);
            if (g == null) return false;
            uint mods = MOD_NOREPEAT;
            if (g.Modifiers.HasFlag(ModifierKeys.Alt)) mods |= MOD_ALT;
            if (g.Modifiers.HasFlag(ModifierKeys.Control)) mods |= MOD_CONTROL;
            if (g.Modifiers.HasFlag(ModifierKeys.Shift)) mods |= MOD_SHIFT;
            if (g.Modifiers.HasFlag(ModifierKeys.Windows)) mods |= MOD_WIN;
            return RegisterHotKey(window.Handle, Id, mods, (uint)KeyInterop.VirtualKeyFromKey(g.Key));
        }

        public static KeyGesture Parse(string text)
        {
            try { return (KeyGesture)converter.ConvertFromInvariantString(text); } catch { return null; }
        }

        /// <summary>Texto do atalho apertado, ou null se a combinação não serve (letra sem Ctrl/Alt/Shift/Win, por exemplo).</summary>
        public static string FromKeys(Key key, ModifierKeys mods)
        {
            try { return converter.ConvertToInvariantString(new KeyGesture(key, mods)); } catch (NotSupportedException) { return null; }
        }

        static IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == Id) { handled = true; Pressed?.Invoke(); }
            return IntPtr.Zero;
        }
    }
}

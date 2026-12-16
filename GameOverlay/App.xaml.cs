using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace GameOverlay
{
    public partial class App : Application
    {
        public static Settings S;

        Mutex mutex;
        WinForms.NotifyIcon tray;
        WinForms.ToolStripMenuItem toggleItem;
        OverlayWindow overlay;
        SettingsWindow settingsWin;
        Sensors sensors;
        FpsMonitor fps;
        readonly CancellationTokenSource cts = new();
        static readonly SemaphoreSlim wake = new(0, 1);

        /// <summary>Makes the loop redraw now instead of waiting for the next tick.</summary>
        public static void Wake() { if (wake.CurrentCount == 0) try { wake.Release(); } catch (SemaphoreFullException) { } }

        /// <summary>Applies the edited copy from the settings window, saves it and redraws immediately.</summary>
        /// <returns>false se o atalho não pôde ser registrado (outro programa já usa)</returns>
        /// <summary>O atalho vale e fica salvo na hora em que é gravado, sem esperar o Aplicar.</summary>
        /// <returns>false se outro programa já usa a combinação; aí o atalho anterior continua valendo</returns>
        public static bool SaveHotkey(string hotkey)
        {
            if (!GlobalHotkey.Set(hotkey)) { GlobalHotkey.Set(S.Hotkey); return false; }
            S.Hotkey = hotkey;
            try { S.Save(); } catch (Exception ex) { Log("save", ex); }
            return true;
        }

        public static bool Apply(Settings draft)
        {
            bool autostartChanged = draft.StartWithWindows != S.StartWithWindows;
            S = draft.Clone();
            try { S.Save(); } catch (Exception ex) { Log("save", ex); }
            if (autostartChanged) Autostart.Set(S.StartWithWindows);
            bool hotkeyOk = GlobalHotkey.Set(S.Hotkey);
            Wake();
            return hotkeyOk;
        }

        // pelo atalho: -1 = automático, 0 = escondido na marra, 1 = mostrando na marra
        static volatile int forced = -1;
        static volatile bool autoShow;

        /// <summary>Inverte o que está na tela agora. Se isso coincide com o automático, volta a ser automático.</summary>
        void ToggleForced()
        {
            bool show = !overlay.IsVisible;
            forced = show == autoShow ? -1 : show ? 1 : 0;
            Wake();
        }

        const string ShowEventName = "GameOverlay.ShowSettings";

        /// <summary>
        /// Evento que pede à instância aberta para mostrar as configurações. Ela roda como administrador; a permissão
        /// explícita deixa uma cópia aberta sem administrador (pela chave Run ou duplo clique) avisar que está ali.
        /// </summary>
        static EventWaitHandle ShowEvent()
        {
            var sec = new EventWaitHandleSecurity();
            sec.AddAccessRule(new EventWaitHandleAccessRule(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
                EventWaitHandleRights.Synchronize | EventWaitHandleRights.Modify, AccessControlType.Allow));
            sec.AddAccessRule(new EventWaitHandleAccessRule(WindowsIdentity.GetCurrent().User, EventWaitHandleRights.FullControl, AccessControlType.Allow));
            return EventWaitHandleAcl.Create(false, EventResetMode.AutoReset, ShowEventName, out _, sec);
        }

        static bool IsAdmin() => new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

        protected override void OnStartup(StartupEventArgs e)
        {
            // Aberto sem administrador: se já tem um rodando, só avisa ele. No início com o Windows sobe pela tarefa (sem UAC);
            // fora isso pede administrador. --limited roda assim mesmo, sem temperatura da CPU nem QPS.
            if (!IsAdmin() && !e.Args.Contains("--limited"))
            {
                if (EventWaitHandleAcl.TryOpenExisting(ShowEventName, EventWaitHandleRights.Modify, out var running))
                {
                    if (e.Args.Contains("--uninstall")) MessageBox.Show("Feche o GameOverlay antes (Sair, no ícone perto do relógio) e tente de novo.", "GameOverlay");
                    else if (!e.Args.Contains("--tray")) running.Set();
                    running.Dispose(); Shutdown(); return;
                }
                if (!(e.Args.Contains("--tray") && Autostart.RunTask()))
                    try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath, string.Join(" ", e.Args)) { UseShellExecute = true, Verb = "runas" }); }
                    catch (System.ComponentModel.Win32Exception) { } // UAC cancelado
                Shutdown(); return;
            }

            mutex = new Mutex(true, "GameOverlay.SingleInstance", out bool first);
            // a versão nova abre enquanto a antiga ainda está fechando
            if (!first && e.Args.Contains("--updated"))
                try { first = mutex.WaitOne(15000); } catch (AbandonedMutexException) { first = true; }
            bool uninstall = e.Args.Contains("--uninstall");
            using var showEvt = ShowEvent();
            if (!first)
            {
                if (!uninstall) showEvt.Set(); // abrir o app de novo mostra as configurações do que já está rodando
                else MessageBox.Show("Feche o GameOverlay antes (Sair, no ícone perto do relógio) e tente de novo.", "GameOverlay");
                Shutdown(); return;
            }
            if (uninstall)
            {
                if (MessageBox.Show("O GameOverlay vai ser removido do PC, junto com o atalho, o início com o Windows e as suas configurações.",
                        "Remover o GameOverlay?", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK)
                    Installer.Uninstall();
                Shutdown(); return;
            }
            if (!Installer.IsInstalledCopy && Installer.CanInstall && Installer.Install())
            {
                mutex.ReleaseMutex(); // a cópia instalada precisa ser a primeira instância
                Process.Start(Installer.Exe, "--welcome");
                Shutdown(); return;
            }
            if (Installer.IsInstalledCopy) Installer.Register();

            S = Settings.Load();
            if (S.StartWithWindows) Autostart.Set(true); // refresh the path in case the exe moved
            overlay = new OverlayWindow();

            toggleItem = new WinForms.ToolStripMenuItem("Mostrar overlay", null, (_, _) => { S.OverlayEnabled = toggleItem.Checked; forced = -1; Wake(); }) { CheckOnClick = true, Checked = S.OverlayEnabled };
            var menu = new WinForms.ContextMenuStrip();
            menu.Items.Add(toggleItem);
            menu.Items.Add("Configurações", null, (_, _) => ShowSettings());
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add("Sair", null, (_, _) => Quit());
            menu.Opening += (_, _) => toggleItem.Checked = S.OverlayEnabled;
            tray = new WinForms.NotifyIcon { Icon = TrayIcon(), Text = "GameOverlay", Visible = true, ContextMenuStrip = menu };
            tray.DoubleClick += (_, _) => ShowSettings();

            var showWait = ShowEvent();
            ThreadPool.RegisterWaitForSingleObject(showWait, (_, _) => Dispatcher.BeginInvoke(() => ShowSettings()), null, -1, false);
            GlobalHotkey.Pressed += ToggleForced;
            if (!GlobalHotkey.Set(S.Hotkey)) Log("atalho", new Exception($"não deu para registrar {S.Hotkey}"));

            if (e.Args.Contains("--welcome") || (!S.StartMinimized && !e.Args.Contains("--tray"))) ShowSettings();
            Task.Run(Loop);

            if (Updater.CleanUp()) tray.ShowBalloonTip(5000, "GameOverlay atualizado", $"Agora na versão {Installer.Version}.", WinForms.ToolTipIcon.None);
            if (Installer.IsInstalledCopy)
            {
                // procura versão nova 1 min depois de abrir e depois a cada 6 h
                var updates = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
                updates.Tick += async (_, _) => { updates.Interval = TimeSpan.FromHours(6); await Update(); };
                updates.Start();
            }
        }

        async Task Loop()
        {
            try { sensors = new Sensors(); } catch (Exception ex) { Log("sensores", ex); }
            try { fps = new FpsMonitor(); } catch (Exception ex) { Log("fps/etw", ex); }

            while (!cts.IsCancellationRequested)
            {
                try
                {
                    var s = S;
                    var fg = Native.GetForegroundWindow();
                    Native.GetWindowThreadProcessId(fg, out int pid);
                    bool covers = Native.CoversMonitor(fg, out var mon);
                    var (f, frames) = fps?.Get(pid) ?? (null, null);
                    bool game = GameDetector.IsGame(Native.ProcessPath(pid), covers, f > 0, s);
                    autoShow = s.OverlayEnabled && (!s.OnlyInGames || game);
                    bool show = forced == -1 ? autoShow : forced == 1;
                    var snap = show ? sensors?.Read(s) ?? new Snapshot() : null; // hardware not polled while hidden
                    Dispatcher.Invoke(() => { if (show) overlay.Render(snap, f, frames, s, mon); else overlay.Hide(); });
                }
                catch (Exception ex) when (!cts.IsCancellationRequested) { Log("loop", ex); }
                try { await wake.WaitAsync(Math.Clamp(S.IntervalMs, 250, 5000), cts.Token); } catch (OperationCanceledException) { }
            }
        }

        static Drawing.Icon TrayIcon()
        {
            using var ico = GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico")).Stream;
            return new Drawing.Icon(ico, WinForms.SystemInformation.SmallIconSize);
        }

        public void ShowSettings()
        {
            settingsWin ??= new SettingsWindow();
            settingsWin.Show();
            if (settingsWin.WindowState == WindowState.Minimized) settingsWin.WindowState = WindowState.Normal;
            settingsWin.Activate();
        }

        bool updating;

        async Task Update()
        {
            if (updating) return;
            updating = true;
            try
            {
                var v = await Task.Run(Updater.Download);
                if (v == null) return;
                // não troca no meio do jogo nem com as configurações abertas
                while (overlay.IsVisible || settingsWin?.IsVisible == true) await Task.Delay(30_000);
                if (!Updater.Swap()) return;
                Process.Start(Installer.Exe, "--tray --updated");
                Quit();
            }
            catch (Exception ex) { Log("atualizar", ex); } // sem internet ou GitHub fora do ar: tenta de novo na próxima vez
            finally { updating = false; }
        }

        public static bool Quitting;
        public static void Quit() { Quitting = true; Current.Shutdown(); }

        protected override void OnExit(ExitEventArgs e)
        {
            cts.Cancel();
            try { S?.Save(); } catch (Exception ex) { Log("save", ex); }
            fps?.Dispose();      // stops the ETW session
            sensors?.Dispose();  // unloads the hardware driver
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            base.OnExit(e);
        }

        public static void Log(string where, Exception ex)
        {
            try { Directory.CreateDirectory(Settings.Dir); File.AppendAllText(Path.Combine(Settings.Dir, "error.log"), $"{DateTime.Now:s} [{where}] {ex}\n"); } catch { }
        }
    }
}

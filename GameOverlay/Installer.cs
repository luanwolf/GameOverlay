using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace GameOverlay
{
    /// <summary>
    /// Instalação por usuário: o exe vai para %LOCALAPPDATA%\Programs\GameOverlay, ganha atalho no Menu Iniciar
    /// e aparece em Configurações > Aplicativos instalados como Heyash Softwares.
    /// Abrir um exe novo de outro lugar (com o app fechado) atualiza a cópia instalada.
    /// </summary>
    static class Installer
    {
        public const string Publisher = "Heyash Softwares";
        public static readonly string Version = typeof(Installer).Assembly.GetName().Version.ToString(3); // vem do <Version> do .csproj
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "GameOverlay");
        public static readonly string Exe = Path.Combine(Dir, "GameOverlay.exe");
        static readonly string Shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "GameOverlay.lnk");
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\GameOverlay";

        public static bool IsInstalledCopy => string.Equals(Path.GetFullPath(Environment.ProcessPath), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase);

        /// <summary>Só o exe único da release se instala; o build de desenvolvimento precisa das DLLs ao lado.</summary>
        public static bool CanInstall => !File.Exists(Path.ChangeExtension(Environment.ProcessPath, ".dll"));

        /// <summary>Copia o exe atual para a pasta do app e registra. False se não deu (o app roda de onde está).</summary>
        public static bool Install()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.Copy(Environment.ProcessPath, Exe, true);
                Register();
                return true;
            }
            catch (Exception ex) { App.Log("instalar", ex); return false; } // pasta bloqueada ou exe instalado em uso
        }

        public static void Register()
        {
            try
            {
                if (!File.Exists(Shortcut)) CreateShortcut();
                using var k = Registry.CurrentUser.CreateSubKey(UninstallKey);
                k.SetValue("DisplayName", "GameOverlay");
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", Publisher);
                k.SetValue("DisplayIcon", Exe);
                k.SetValue("InstallLocation", Dir);
                k.SetValue("UninstallString", $"\"{Exe}\" --uninstall");
                k.SetValue("URLInfoAbout", "https://github.com/" + Updater.Repo);
                k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024));
                k.SetValue("NoModify", 1);
                k.SetValue("NoRepair", 1);
            }
            catch (Exception ex) { App.Log("registrar", ex); } // sem atalho ou sem entrada, o app funciona igual
        }

        /// <summary>Tira o início com o Windows, o atalho, a entrada e as configurações, e apaga a pasta depois que o app fecha.</summary>
        public static void Uninstall()
        {
            Autostart.Set(false);
            try { File.Delete(Shortcut); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }
            try { Directory.Delete(Settings.Dir, true); } catch { }
            // um exe em uso não pode ser apagado: um cmd espera o app fechar e apaga a pasta
            if (IsInstalledCopy)
                Process.Start(new ProcessStartInfo("cmd.exe", $"/c timeout /t 3 /nobreak >nul & rmdir /s /q \"{Dir}\"") { CreateNoWindow = true, UseShellExecute = false });
        }

        /// <summary>Atalho .lnk pelo WScript.Shell, que vem em todo Windows.</summary>
        static void CreateShortcut()
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t), lnk = null;
            try
            {
                lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { Shortcut });
                var lt = lnk.GetType();
                void Set(string name, object value) => lt.InvokeMember(name, BindingFlags.SetProperty, null, lnk, new[] { value });
                Set("TargetPath", Exe);
                Set("WorkingDirectory", Dir);
                Set("Description", "Overlay de desempenho para jogos: QPS, CPU, GPU, memória e temperaturas");
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
            }
            finally
            {
                if (lnk != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(lnk);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
            }
        }
    }
}

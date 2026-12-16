using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace GameOverlay
{
    /// <summary>
    /// Início com o Windows em duas partes:
    /// - entrada em HKCU\...\Run, a mesma dos outros apps: é o que aparece (e se desliga) em Aplicativos de inicialização do
    ///   Gerenciador de Tarefas. Ela abre o exe sem administrador, só para chamar a tarefa abaixo;
    /// - tarefa do Agendador sem gatilho, que abre o exe já como administrador sem o aviso do UAC.
    /// O XML evita os padrões do schtasks, que bloqueiam na bateria e matam o app depois de 72 h.
    /// </summary>
    static class Autostart
    {
        const string TaskName = "GameOverlay";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static void Set(bool on)
        {
            try
            {
                using (var run = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) run.SetValue("GameOverlay", $"\"{Environment.ProcessPath}\" --tray");
                    else run.DeleteValue("GameOverlay", false);
                }
                if (!on) { Run($"/delete /tn {TaskName} /f"); return; }
                var user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
                var xml = $@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <Principals><Principal id=""Author""><UserId>{user}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>7</Priority>
  </Settings>
  <Actions Context=""Author""><Exec><Command>{SecurityElement.Escape(Environment.ProcessPath)}</Command><Arguments>--tray</Arguments></Exec></Actions>
</Task>";
                var file = Path.Combine(Path.GetTempPath(), "GameOverlay-task.xml");
                File.WriteAllText(file, xml, Encoding.Unicode);
                Run($"/create /tn {TaskName} /xml \"{file}\" /f");
                File.Delete(file);
            }
            catch (Exception ex) { App.Log("autostart", ex); }
        }

        /// <summary>Abre o app como administrador pela tarefa. False se a tarefa não existe ou não rodou.</summary>
        public static bool RunTask() => Run($"/run /tn {TaskName}") == 0;

        static int Run(string args)
        {
            using var p = Process.Start(new ProcessStartInfo("schtasks.exe", args) { CreateNoWindow = true, UseShellExecute = false });
            return p != null && p.WaitForExit(5000) ? p.ExitCode : -1;
        }
    }
}

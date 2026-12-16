using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace GameOverlay
{
    /// <summary>
    /// Starts with Windows via a Task Scheduler logon task: the Run registry key cannot start an admin app without a UAC prompt.
    /// XML is used because schtasks' defaults would block start on battery and kill the app after 72 h.
    /// </summary>
    static class Autostart
    {
        const string TaskName = "GameOverlay";

        public static void Set(bool on)
        {
            try
            {
                if (!on) { Run($"/delete /tn {TaskName} /f"); return; }
                var user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
                var xml = $@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{user}</UserId></LogonTrigger></Triggers>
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

        static void Run(string args) =>
            Process.Start(new ProcessStartInfo("schtasks.exe", args) { CreateNoWindow = true, UseShellExecute = false })?.WaitForExit(5000);
    }
}

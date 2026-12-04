using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace ArcPower;

/// <summary>Автозапуск через планировщик заданий: запуск при входе в систему с правами администратора, без окна UAC и в том числе на батарее.</summary>
static class Autostart
{
    const string TaskName = "ARC Power";
    public static bool Cached { get; private set; }

    static int Sch(string args)
    {
        var psi = new ProcessStartInfo("schtasks.exe", args)
        {
            CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true
        };
        using var p = Process.Start(psi)!;
        p.StandardOutput.ReadToEnd();
        p.StandardError.ReadToEnd();
        p.WaitForExit(15000);
        return p.ExitCode;
    }

    public static bool IsEnabled()
    {
        try { return Sch($"/query /tn \"{TaskName}\"") == 0; } catch { return false; }
    }

    public static void RefreshCache() => Cached = IsEnabled();

    public static void Set(bool on)
    {
        foreach (var old in new[] { "TecnoPower", "ArcPower" })
        {
            try { Sch($"/delete /tn \"{old}\" /f"); } catch { }
        }
        if (!on)
        {
            Sch($"/delete /tn \"{TaskName}\" /f");
            Cached = false;
            return;
        }

        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("Не удалось определить путь к программе");
        var user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
        var cmd = SecurityElement.Escape(exe);
        var xml = $@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.4"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <RegistrationInfo><Description>ARC Power: запуск в трее при входе в систему</Description></RegistrationInfo>
  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{user}</UserId><Delay>PT10S</Delay></LogonTrigger></Triggers>
  <Principals><Principal id=""Author""><UserId>{user}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>true</StartWhenAvailable>
    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
    <IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <RunOnlyIfIdle>false</RunOnlyIfIdle>
    <WakeToRun>false</WakeToRun>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>7</Priority>
  </Settings>
  <Actions Context=""Author""><Exec><Command>{cmd}</Command><Arguments>--tray</Arguments></Exec></Actions>
</Task>";
        var tmp = Path.Combine(Path.GetTempPath(), "arcpower-task.xml");
        File.WriteAllText(tmp, xml, Encoding.Unicode);
        try
        {
            int code = Sch($"/create /tn \"{TaskName}\" /xml \"{tmp}\" /f");
            if (code != 0) throw new InvalidOperationException("Планировщик заданий вернул код " + code);
            Cached = true;
        }
        finally { try { File.Delete(tmp); } catch { } }
    }
}

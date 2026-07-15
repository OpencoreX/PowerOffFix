using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using Microsoft.Win32;

namespace PowerOffFix.Services
{
    internal sealed class PowerFixService
    {
        private static readonly string[] LabDrivers = { "kmclass", "VLKernelLab" };

        public IReadOnlyList<string> ApplyAllFixes(bool removeLabDrivers)
        {
            var log = new List<string>();
            Run(log, "Set Start Menu power button = Shut down", () =>
            {
                RunPowerCfg("/setacvalueindex SCHEME_CURRENT SUB_BUTTONS UIBUTTON_ACTION 3");
                RunPowerCfg("/setdcvalueindex SCHEME_CURRENT SUB_BUTTONS UIBUTTON_ACTION 3");
                RunPowerCfg("/setactive SCHEME_CURRENT");
            });
            Run(log, "Disable Fast Startup", () =>
            {
                RunPowerCfg("/h off");
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power", true))
                    key?.SetValue("HiberbootEnabled", 0, RegistryValueKind.DWord);
            });
            Run(log, "Disable Hybrid Sleep", () =>
            {
                RunPowerCfg("/setacvalueindex SCHEME_CURRENT SUB_SLEEP HYBRIDSLEEP 0");
                RunPowerCfg("/setdcvalueindex SCHEME_CURRENT SUB_SLEEP HYBRIDSLEEP 0");
                RunPowerCfg("/setactive SCHEME_CURRENT");
            });
            Run(log, "Disable Wake Timers (AC)", () =>
            {
                RunPowerCfg("/setacvalueindex SCHEME_CURRENT SUB_SLEEP RTCWAKE 0");
                RunPowerCfg("/setactive SCHEME_CURRENT");
            });
            Run(log, "Disable wake-capable devices", DisableWakeDevices);
            if (removeLabDrivers) Run(log, "Stop/remove lab kernel drivers", RemoveLabDrivers);
            return log;
        }

        public void ForceShutdown(int delaySeconds)
        {
            var args = delaySeconds <= 0 ? "/s /f /t 0" : $"/s /f /t {delaySeconds}";
            RunProcess("shutdown.exe", args, timeoutMs: 5000);
        }

        public void AbortShutdown() => RunProcess("shutdown.exe", "/a", timeoutMs: 5000);

        public void ScheduleShutdown(int delaySeconds, bool applyFixesFirst, bool removeLabDrivers)
        {
            if (applyFixesFirst) ApplyAllFixes(removeLabDrivers);
            ForceShutdown(Math.Max(0, delaySeconds));
        }

        private static void DisableWakeDevices()
        {
            var output = RunProcess("powercfg.exe", "-devicequery wake_armed", captureOutput: true);
            if (string.IsNullOrWhiteSpace(output)) return;
            foreach (var line in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var device = line.Trim();
                if (device.Length == 0) continue;
                RunProcess("powercfg.exe", $"-deviceenablewake \"{device}\" off", timeoutMs: 8000);
            }
        }

        private static void RemoveLabDrivers()
        {
            foreach (var name in LabDrivers)
            {
                try
                {
                    using (var sc = new ServiceController(name))
                    {
                        if (sc.Status != ServiceControllerStatus.Stopped)
                        {
                            sc.Stop();
                            sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(8));
                        }
                    }
                }
                catch { }
                RunProcess("sc.exe", $"stop {name}", timeoutMs: 8000);
                RunProcess("sc.exe", $"delete {name}", timeoutMs: 8000);
            }
        }

        private static void RunPowerCfg(string args) => RunProcess("powercfg.exe", args, timeoutMs: 10000);

        private static string RunProcess(string fileName, string arguments, bool captureOutput = false, int timeoutMs = 15000)
        {
            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = captureOutput,
                    RedirectStandardError = captureOutput
                };
                process.Start();
                string output = null;
                if (captureOutput) output = process.StandardOutput.ReadToEnd();
                if (!process.WaitForExit(timeoutMs))
                {
                    try { process.Kill(); } catch { }
                    throw new System.TimeoutException($"{fileName} {arguments}");
                }
                if (process.ExitCode != 0 && !captureOutput && !(fileName.EndsWith("shutdown.exe", StringComparison.OrdinalIgnoreCase) && arguments == "/a"))
                    throw new InvalidOperationException($"{fileName} exit {process.ExitCode}: {arguments}");
                return output ?? string.Empty;
            }
        }

        private static void Run(List<string> log, string title, Action action)
        {
            try { action(); log.Add($"[OK] {title}"); }
            catch (Exception ex) { log.Add($"[FAIL] {title}: {ex.Message}"); }
        }

        public static bool IsAdministrator()
        {
            using (var identity = System.Security.Principal.WindowsIdentity.GetCurrent())
            {
                var principal = new System.Security.Principal.WindowsPrincipal(identity);
                return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
        }

        public string GetDiagnostics()
        {
            var lines = new List<string> { $"Admin: {IsAdministrator()}", $"Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}" };
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power"))
                    lines.Add($"Fast Startup: {key?.GetValue("HiberbootEnabled") ?? "n/a"}");
            }
            catch (Exception ex) { lines.Add($"Fast Startup: {ex.Message}"); }
            try
            {
                var wake = RunProcess("powercfg.exe", "-devicequery wake_armed", captureOutput: true);
                var devices = wake.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
                lines.Add($"Wake devices ({devices.Length}): {string.Join(", ", devices)}");
            }
            catch (Exception ex) { lines.Add($"Wake devices: {ex.Message}"); }
            foreach (var driver in LabDrivers)
            {
                try { using (var sc = new ServiceController(driver)) lines.Add($"Driver {driver}: {sc.Status}"); }
                catch { lines.Add($"Driver {driver}: not installed"); }
            }
            return string.Join(Environment.NewLine, lines);
        }
    }
}
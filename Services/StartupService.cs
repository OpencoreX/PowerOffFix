using System;
using System.IO;
using Microsoft.Win32;

namespace PowerOffFix.Services
{
    internal static class StartupService
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "PowerOffFix";

        public static bool IsEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                    return key?.GetValue(ValueName) != null;
            }
            catch { return false; }
        }

        public static void SetEnabled(bool enabled)
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (key == null) return;
                if (enabled)
                {
                    var exe = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                    if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return;
                    key.SetValue(ValueName, '"' + exe + '"');
                }
                else
                {
                    if (key.GetValue(ValueName) != null) key.DeleteValue(ValueName, false);
                }
            }
        }
    }
}
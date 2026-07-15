using System;
using System.Globalization;
using System.IO;

namespace PowerOffFix.Services
{
    internal sealed class WidgetSettings
    {
        public double Left { get; set; } = double.NaN;
        public double Top { get; set; } = double.NaN;
        public double Opacity { get; set; } = 0.92;
        public bool AlwaysOnTop { get; set; } = true;
        public bool ClickThrough { get; set; }
        public bool RunAtStartup { get; set; }
        public bool IsCollapsed { get; set; }
        public bool ApplyFixesOnSchedule { get; set; } = true;
        public bool RemoveLabDrivers { get; set; } = true;
        public bool UseDelayMode { get; set; } = true;
        public int DelayHours { get; set; }
        public int DelayMinutes { get; set; } = 5;
        public int DelaySeconds { get; set; }
        public int ScheduleHour { get; set; } = DateTime.Now.Hour;
        public int ScheduleMinute { get; set; } = (DateTime.Now.Minute + 5) % 60;
    }

    internal static class WidgetSettingsStore
    {
        private static readonly string Path = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "PowerOffFix", "settings.ini");

        public static WidgetSettings Load()
        {
            var s = new WidgetSettings();
            if (!File.Exists(Path)) return s;
            foreach (var raw in File.ReadAllLines(Path))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var i = line.IndexOf('=');
                if (i <= 0) continue;
                var key = line.Substring(0, i).Trim();
                var val = line.Substring(i + 1).Trim();
                switch (key)
                {
                    case "Left": s.Left = ParseDouble(val, double.NaN); break;
                    case "Top": s.Top = ParseDouble(val, double.NaN); break;
                    case "Opacity": s.Opacity = ParseDouble(val, 0.92); break;
                    case "AlwaysOnTop": s.AlwaysOnTop = val == "1"; break;
                    case "ClickThrough": s.ClickThrough = val == "1"; break;
                    case "RunAtStartup": s.RunAtStartup = val == "1"; break;
                    case "IsCollapsed": s.IsCollapsed = val == "1"; break;
                    case "ApplyFixesOnSchedule": s.ApplyFixesOnSchedule = val != "0"; break;
                    case "RemoveLabDrivers": s.RemoveLabDrivers = val != "0"; break;
                    case "UseDelayMode": s.UseDelayMode = val != "0"; break;
                    case "DelayHours": s.DelayHours = ParseInt(val); break;
                    case "DelayMinutes": s.DelayMinutes = ParseInt(val); break;
                    case "DelaySeconds": s.DelaySeconds = ParseInt(val); break;
                    case "ScheduleHour": s.ScheduleHour = ParseInt(val); break;
                    case "ScheduleMinute": s.ScheduleMinute = ParseInt(val); break;
                }
            }
            return s;
        }

        public static void Save(WidgetSettings s)
        {
            var dir = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var lines = new[]
            {
                "# PowerOffFix widget settings",
                "Left=" + F(s.Left),
                "Top=" + F(s.Top),
                "Opacity=" + F(s.Opacity),
                "AlwaysOnTop=" + (s.AlwaysOnTop ? "1" : "0"),
                "ClickThrough=" + (s.ClickThrough ? "1" : "0"),
                "RunAtStartup=" + (s.RunAtStartup ? "1" : "0"),
                "IsCollapsed=" + (s.IsCollapsed ? "1" : "0"),
                "ApplyFixesOnSchedule=" + (s.ApplyFixesOnSchedule ? "1" : "0"),
                "RemoveLabDrivers=" + (s.RemoveLabDrivers ? "1" : "0"),
                "UseDelayMode=" + (s.UseDelayMode ? "1" : "0"),
                "DelayHours=" + s.DelayHours,
                "DelayMinutes=" + s.DelayMinutes,
                "DelaySeconds=" + s.DelaySeconds,
                "ScheduleHour=" + s.ScheduleHour,
                "ScheduleMinute=" + s.ScheduleMinute
            };
            File.WriteAllLines(Path, lines);
        }

        private static double ParseDouble(string v, double fallback)
            => double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : fallback;

        private static int ParseInt(string v) => int.TryParse(v, out var n) ? n : 0;
        private static string F(double d) => d.ToString(CultureInfo.InvariantCulture);
    }
}
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using PowerOffFix.Services;

namespace PowerOffFix.ViewModels
{
    internal sealed class MainViewModel : INotifyPropertyChanged
    {
        private readonly PowerFixService _power = new PowerFixService();
        private readonly ShutdownScheduler _scheduler = new ShutdownScheduler();
        private readonly WidgetSettings _settings;
        private string _countdownText = "00:00:00";
        private string _statusText = "พร้อมใช้งาน";
        private string _targetText = "";
        private bool _isCountingDown;
        private bool _useDelayMode = true;
        private bool _removeLabDrivers = true;
        private bool _applyFixesOnSchedule = true;
        private bool _alwaysOnTop = true;
        private bool _isCollapsed;
        private double _opacity = 0.92;
        private bool _clickThrough;
        private bool _runAtStartup;
        private int _delayHours;
        private int _delayMinutes = 5;
        private int _delaySeconds;
        private int _scheduleHour = DateTime.Now.Hour;
        private int _scheduleMinute = (DateTime.Now.Minute + 5) % 60;

        public MainViewModel()
        {
            _settings = WidgetSettingsStore.Load();
            ApplySettings(_settings);

            LogLines = new ObservableCollection<string>();
            _scheduler.Tick += (_, left) =>
            {
                CountdownText = Format(left);
                TargetText = $"ปิดเครื่องเวลา {_scheduler.TargetLocal:HH:mm:ss}";
                StatusText = "กำลังนับถอยหลัง...";
            };
            _scheduler.Completed += (_, __) =>
            {
                try { StatusText = "กำลังปิดเครื่อง..."; _power.ForceShutdown(0); }
                catch (Exception ex) { StatusText = "ปิดเครื่องไม่สำเร็จ"; AppendLog($"[FAIL] shutdown: {ex.Message}"); }
                finally { IsCountingDown = false; }
            };
            _scheduler.Cancelled += (_, __) =>
            {
                IsCountingDown = false;
                CountdownText = "00:00:00";
                TargetText = "";
                StatusText = "ยกเลิกแล้ว";
            };

            StartCommand = new RelayCommand(StartCountdown, () => !IsCountingDown);
            CancelCommand = new RelayCommand(CancelCountdown, () => IsCountingDown);
            FixNowCommand = new RelayCommand(ApplyFixesOnly);
            ShutdownNowCommand = new RelayCommand(ShutdownNow, () => !IsCountingDown);
            RefreshCommand = new RelayCommand(RefreshDiagnostics);
            ExpandCommand = new RelayCommand(() => IsCollapsed = false);

            RefreshDiagnostics();
        }

        public ObservableCollection<string> LogLines { get; }

        public string CountdownText { get => _countdownText; private set { _countdownText = value; OnPropertyChanged(); } }
        public string StatusText { get => _statusText; private set { _statusText = value; OnPropertyChanged(); } }
        public string TargetText { get => _targetText; private set { _targetText = value; OnPropertyChanged(); } }

        public bool IsCountingDown
        {
            get => _isCountingDown;
            private set { _isCountingDown = value; OnPropertyChanged(); OnPropertyChanged(nameof(CanEditSchedule)); CommandManager.InvalidateRequerySuggested(); }
        }

        public bool CanEditSchedule => !IsCountingDown;

        public bool IsCollapsed
        {
            get => _isCollapsed;
            set { _isCollapsed = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsExpanded)); }
        }

        public bool IsExpanded => !IsCollapsed;

        public double Opacity
        {
            get => _opacity;
            set { _opacity = Math.Max(0.25, Math.Min(1.0, value)); OnPropertyChanged(); }
        }

        public bool ClickThrough
        {
            get => _clickThrough;
            set { _clickThrough = value; OnPropertyChanged(); ClickThroughChanged?.Invoke(value); }
        }

        public bool RunAtStartup
        {
            get => _runAtStartup;
            set
            {
                _runAtStartup = value;
                OnPropertyChanged();
                try { StartupService.SetEnabled(value); }
                catch (Exception ex) { AppendLog($"[FAIL] startup: {ex.Message}"); }
            }
        }

        public bool UseDelayMode
        {
            get => _useDelayMode;
            set { _useDelayMode = value; OnPropertyChanged(); OnPropertyChanged(nameof(UseTimeMode)); }
        }

        public bool UseTimeMode { get => !UseDelayMode; set => UseDelayMode = !value; }
        public bool RemoveLabDrivers { get => _removeLabDrivers; set { _removeLabDrivers = value; OnPropertyChanged(); } }
        public bool ApplyFixesOnSchedule { get => _applyFixesOnSchedule; set { _applyFixesOnSchedule = value; OnPropertyChanged(); } }
        public bool AlwaysOnTop { get => _alwaysOnTop; set { _alwaysOnTop = value; OnPropertyChanged(); } }

        public int DelayHours { get => _delayHours; set { _delayHours = Math.Max(0, Math.Min(99, value)); OnPropertyChanged(); } }
        public int DelayMinutes { get => _delayMinutes; set { _delayMinutes = Math.Max(0, Math.Min(59, value)); OnPropertyChanged(); } }
        public int DelaySeconds { get => _delaySeconds; set { _delaySeconds = Math.Max(0, Math.Min(59, value)); OnPropertyChanged(); } }
        public int ScheduleHour { get => _scheduleHour; set { _scheduleHour = Math.Max(0, Math.Min(23, value)); OnPropertyChanged(); } }
        public int ScheduleMinute { get => _scheduleMinute; set { _scheduleMinute = Math.Max(0, Math.Min(59, value)); OnPropertyChanged(); } }

        public ICommand StartCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand FixNowCommand { get; }
        public ICommand ShutdownNowCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand ExpandCommand { get; }

        public event PropertyChangedEventHandler PropertyChanged;
        public event Action<bool> ClickThroughChanged;

        public void SaveSettings(double left, double top)
        {
            _settings.Left = left;
            _settings.Top = top;
            _settings.Opacity = Opacity;
            _settings.AlwaysOnTop = AlwaysOnTop;
            _settings.ClickThrough = ClickThrough;
            _settings.RunAtStartup = RunAtStartup;
            _settings.IsCollapsed = IsCollapsed;
            _settings.ApplyFixesOnSchedule = ApplyFixesOnSchedule;
            _settings.RemoveLabDrivers = RemoveLabDrivers;
            _settings.UseDelayMode = UseDelayMode;
            _settings.DelayHours = DelayHours;
            _settings.DelayMinutes = DelayMinutes;
            _settings.DelaySeconds = DelaySeconds;
            _settings.ScheduleHour = ScheduleHour;
            _settings.ScheduleMinute = ScheduleMinute;
            WidgetSettingsStore.Save(_settings);
        }

        private void ApplySettings(WidgetSettings s)
        {
            Opacity = s.Opacity;
            AlwaysOnTop = s.AlwaysOnTop;
            _clickThrough = s.ClickThrough;
            OnPropertyChanged(nameof(ClickThrough));
            _runAtStartup = StartupService.IsEnabled(); OnPropertyChanged(nameof(RunAtStartup));
            IsCollapsed = s.IsCollapsed;
            ApplyFixesOnSchedule = s.ApplyFixesOnSchedule;
            RemoveLabDrivers = s.RemoveLabDrivers;
            UseDelayMode = s.UseDelayMode;
            DelayHours = s.DelayHours;
            DelayMinutes = s.DelayMinutes;
            DelaySeconds = s.DelaySeconds;
            ScheduleHour = s.ScheduleHour;
            ScheduleMinute = s.ScheduleMinute;
        }

        private void StartCountdown()
        {
            try
            {
                TimeSpan remaining;
                if (UseDelayMode)
                {
                    if (DelayHours == 0 && DelayMinutes == 0 && DelaySeconds == 0) DelaySeconds = 30;
                    remaining = _scheduler.StartDelay(DelayHours, DelayMinutes, DelaySeconds);
                }
                else remaining = _scheduler.StartAtLocalTime(ScheduleHour, ScheduleMinute);

                if (ApplyFixesOnSchedule)
                {
                    AppendLog("=== แก้ไขก่อนตั้งเวลา ===");
                    foreach (var line in _power.ApplyAllFixes(RemoveLabDrivers)) AppendLog(line);
                }

                _power.ForceShutdown((int)Math.Ceiling(remaining.TotalSeconds));
                IsCountingDown = true;
                StatusText = "ตั้งเวลาแล้ว";
                CountdownText = Format(remaining);
                TargetText = $"ปิดเครื่องเวลา {_scheduler.TargetLocal:HH:mm:ss}";
                AppendLog($"[OK] ตั้งเวลา {Format(remaining)}");
            }
            catch (Exception ex) { StatusText = "ตั้งเวลาไม่สำเร็จ"; AppendLog($"[FAIL] {ex.Message}"); }
        }

        private void CancelCountdown()
        {
            try { _power.AbortShutdown(); _scheduler.Cancel(); AppendLog("[OK] ยกเลิก"); }
            catch (Exception ex) { _scheduler.Cancel(); AppendLog($"[WARN] {ex.Message}"); }
        }

        private void ApplyFixesOnly()
        {
            AppendLog("=== แก้ไข ===");
            foreach (var line in _power.ApplyAllFixes(RemoveLabDrivers)) AppendLog(line);
            StatusText = "แก้ไขเสร็จแล้ว";
        }

        private void ShutdownNow()
        {
            try
            {
                if (ApplyFixesOnSchedule) foreach (var line in _power.ApplyAllFixes(RemoveLabDrivers)) AppendLog(line);
                _power.ForceShutdown(0);
            }
            catch (Exception ex) { AppendLog($"[FAIL] {ex.Message}"); }
        }

        private void RefreshDiagnostics()
        {
            LogLines.Clear();
            foreach (var line in _power.GetDiagnostics().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)) LogLines.Add(line);
            if (!PowerFixService.IsAdministrator()) LogLines.Add("[WARN] ต้องรันแบบ Administrator");
        }

        private void AppendLog(string line) => LogLines.Insert(0, $"{DateTime.Now:HH:mm:ss} {line}");
        private static string Format(TimeSpan t) => $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
        private void OnPropertyChanged([CallerMemberName] string name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    internal sealed class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;
        public RelayCommand(Action execute, Func<bool> canExecute = null) { _execute = execute; _canExecute = canExecute; }
        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;
        public void Execute(object parameter) => _execute();
        public event EventHandler CanExecuteChanged { add { CommandManager.RequerySuggested += value; } remove { CommandManager.RequerySuggested -= value; } }
    }
}
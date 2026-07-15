using System;
using System.Windows.Threading;

namespace PowerOffFix.Services
{
    internal enum ScheduleMode { Delay, AtTime }

    internal sealed class ShutdownScheduler : IDisposable
    {
        private readonly DispatcherTimer _timer;
        private DateTime _targetUtc;
        private bool _active;

        public event EventHandler<TimeSpan> Tick;
        public event EventHandler Completed;
        public event EventHandler Cancelled;

        public bool IsActive => _active;
        public DateTime TargetLocal => _targetUtc.ToLocalTime();

        public ShutdownScheduler()
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += OnTimerTick;
        }

        public TimeSpan StartDelay(int hours, int minutes, int seconds)
        {
            var total = Math.Max(1, hours * 3600 + minutes * 60 + seconds);
            return StartAt(DateTime.UtcNow.AddSeconds(total));
        }

        public TimeSpan StartAtLocalTime(int hour, int minute)
        {
            var now = DateTime.Now;
            var target = new DateTime(now.Year, now.Month, now.Day, hour, minute, 0);
            if (target <= now) target = target.AddDays(1);
            return StartAt(target.ToUniversalTime());
        }

        public TimeSpan StartAt(DateTime targetUtc)
        {
            StopInternal(raiseCancelled: false);
            _targetUtc = targetUtc;
            _active = true;
            _timer.Start();
            OnTimerTick(null, EventArgs.Empty);
            return Remaining;
        }

        public void Cancel()
        {
            if (!_active) return;
            StopInternal(raiseCancelled: true);
        }

        public TimeSpan Remaining
        {
            get
            {
                if (!_active) return TimeSpan.Zero;
                var left = _targetUtc - DateTime.UtcNow;
                return left < TimeSpan.Zero ? TimeSpan.Zero : left;
            }
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            var left = Remaining;
            Tick?.Invoke(this, left);
            if (left <= TimeSpan.Zero)
            {
                _active = false;
                _timer.Stop();
                Completed?.Invoke(this, EventArgs.Empty);
            }
        }

        private void StopInternal(bool raiseCancelled)
        {
            var wasActive = _active;
            _active = false;
            _timer.Stop();
            if (wasActive && raiseCancelled) Cancelled?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose() => _timer.Stop();
    }
}
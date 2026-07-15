using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using PowerOffFix.Interop;
using PowerOffFix.Services;
using PowerOffFix.ViewModels;

namespace PowerOffFix
{
    public partial class MainWindow : Window
    {
        private const double ExpandedWidth = 340;
        private const double ExpandedHeight = 540;
        private const double CollapsedWidth = 300;
        private const double CollapsedHeight = 72;
        private readonly MainViewModel _vm;
        private bool _loaded;

        public MainWindow()
        {
            InitializeComponent();
            _vm = new MainViewModel();
            DataContext = _vm;
            _vm.PropertyChanged += ViewModel_PropertyChanged;
            _vm.ClickThroughChanged += ApplyClickThrough;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var settings = WidgetSettingsStore.Load();
            if (!double.IsNaN(settings.Left) && !double.IsNaN(settings.Top))
            {
                Left = settings.Left;
                Top = settings.Top;
                EnsureOnScreen();
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            ApplyCollapsedSize(_vm.IsCollapsed);
            ApplyClickThrough(_vm.ClickThrough);
            RegisterHotkey();
            _loaded = true;
        }

        private void Window_Closing(object sender, CancelEventArgs e) => SaveNow();

        private void Window_LocationChanged(object sender, EventArgs e)
        {
            if (_loaded) SaveNow();
        }

        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.IsCollapsed))
                ApplyCollapsedSize(_vm.IsCollapsed);
        }

        private void ApplyCollapsedSize(bool collapsed)
        {
            Width = collapsed ? CollapsedWidth : ExpandedWidth;
            Height = collapsed ? CollapsedHeight : ExpandedHeight;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                _vm.IsCollapsed = !_vm.IsCollapsed;
                return;
            }
            try { DragMove(); } catch { }
        }

        private void CollapseButton_Click(object sender, RoutedEventArgs e) => _vm.IsCollapsed = true;
        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        private void ApplyClickThrough(bool enabled)
        {
            if (!IsLoaded) return;
            NativeMethods.SetClickThrough(this, enabled);
            if (!enabled)
            {
                Topmost = _vm.AlwaysOnTop;
                Activate();
            }
        }

        private void RegisterHotkey()
        {
            var src = (HwndSource)PresentationSource.FromVisual(this);
            if (src == null) return;
            src.AddHook(WndProc);
            NativeMethods.RegisterHotKey(src.Handle, NativeMethods.HotkeyIdToggleClickThrough, 0x0002 | 0x0004, 0x7B);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WmHotkey && wParam.ToInt32() == NativeMethods.HotkeyIdToggleClickThrough)
            {
                _vm.ClickThrough = false;
                _vm.IsCollapsed = false;
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void EnsureOnScreen()
        {
            var work = SystemParameters.WorkArea;
            if (Left < work.Left) Left = work.Left;
            if (Top < work.Top) Top = work.Top;
            if (Left + Width > work.Right) Left = work.Right - Width;
            if (Top + Height > work.Bottom) Top = work.Bottom - Height;
        }

        private void SaveNow() => _vm.SaveSettings(Left, Top);

        protected override void OnClosed(EventArgs e)
        {
            var src = (HwndSource)PresentationSource.FromVisual(this);
            if (src != null) NativeMethods.UnregisterHotKey(src.Handle, NativeMethods.HotkeyIdToggleClickThrough);
            base.OnClosed(e);
        }
    }
}
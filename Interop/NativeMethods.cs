using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace PowerOffFix.Interop
{
    internal static class NativeMethods
    {
        public const int GwlExstyle = -20;
        public const int WsExTransparent = 0x00000020;
        public const int WsExLayered = 0x00080000;
        public const int WmHotkey = 0x0312;
        public const int HotkeyIdToggleClickThrough = 9001;

        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public static void SetClickThrough(Window window, bool enabled)
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            var style = GetWindowLong(hwnd, GwlExstyle);
            if (enabled)
                SetWindowLong(hwnd, GwlExstyle, style | WsExTransparent | WsExLayered);
            else
                SetWindowLong(hwnd, GwlExstyle, (style | WsExLayered) & ~WsExTransparent);
        }
    }
}
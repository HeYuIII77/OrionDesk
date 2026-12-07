using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace OrionDesk.UI.Theme
{
    /// <summary>
    /// 窗口主题辅助：让系统标题栏跟随暗色（Win10 1809+ / Win11）
    /// </summary>
    public static class WindowTheme
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        /// <summary>
        /// 将窗口标题栏设为暗色。在 SourceInitialized 前调用即可，重复调用无副作用。
        /// </summary>
        public static void ApplyDarkTitleBar(Window window)
        {
            if (window == null) return;

            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd != IntPtr.Zero)
                Apply(window);
            else
                window.SourceInitialized += (s, e) => Apply(window);
        }

        private static void Apply(Window window)
        {
            try
            {
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;

                int on = 1;
                if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref on, sizeof(int));
                }
            }
            catch
            {
                // 旧系统不支持时忽略，保持默认标题栏
            }
        }
    }
}

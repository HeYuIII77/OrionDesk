using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using OrionDesk.BLL.Models;
using OrionDesk.BLL.Services;

namespace OrionDesk.UI.Windows
{
    /// <summary>
    /// 组件窗口基类
    /// 处理桌面层级、拖拽移动、悬浮效果等通用逻辑
    /// </summary>
    public abstract class BaseWidgetWindow : Window
    {
        #region Win32 API

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string? className, string? windowTitle);

        [DllImport("user32.dll")]
        private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        private const int SM_CXVIRTUALSCREEN = 78;
        private const int SM_CYVIRTUALSCREEN = 79;

        [DllImport("user32.dll")]
        private static extern int SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS pMarInset);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessage(string lpString);

        [DllImport("shell32.dll")]
        private static extern void DragAcceptFiles(IntPtr hWnd, bool fAccept);

        [DllImport("shell32.dll")]
        private static extern uint DragQueryFile(IntPtr hDrop, uint iFile, System.Text.StringBuilder? lpszFile, uint cch);

        [DllImport("shell32.dll")]
        private static extern void DragFinish(IntPtr hDrop);

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int leftWidth;
            public int rightWidth;
            public int topHeight;
            public int bottomHeight;
        }

        private const int GWL_EXSTYLE = -20;
        private const int GWL_STYLE = -16;
        private const int WS_CHILD = 0x40000000;
        private const int WS_POPUP = unchecked((int)0x80000000);
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const uint WM_MOUSEACTIVATE = 0x0021;
        private const int MA_NOACTIVATE = 3;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        private static readonly IntPtr HWND_TOP = IntPtr.Zero;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private const uint WM_SPAWN_WORKERW = 0x052C;
        private const uint WM_DROPFILES = 0x0233;
        private const uint WM_WINDOWPOSCHANGING = 0x0046;
        private const uint WM_SYSCOMMAND = 0x0112;
        private const uint WM_SIZE = 0x0005;
        private const uint WM_ACTIVATEAPP = 0x001C;
        private const long SC_MINIMIZE = 0xF020;
        private const long SIZE_MINIMIZED = 1;
        // 最小化时窗口被移到的停泊位置
        private const int MinimizedParkingCoord = -32000;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        // 系统前台窗口监听（本应用几乎不进前台，WM_ACTIVATEAPP 收不到，必须挂全局钩子）
        private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private static WinEventDelegate? _fgHookProc;   // 防止被 GC 回收
        private static IntPtr _fgHook = IntPtr.Zero;
        private const int SW_SHOWNOACTIVATE = 4;
        private const int SW_RESTORE = 9;
        private const int SW_HIDE = 0;
        private const uint GW_HWNDNEXT = 2;
        private const uint GW_HWNDPREV = 3;
        private const uint SWP_HIDEWINDOW = 0x0080;

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        // Explorer 重启检测
        private static uint _taskbarCreatedMsg;
        private static readonly List<Action> _explorerRestartCallbacks = new();
        private static bool _hookRegistered = false;

        #endregion

        #region 字段和属性

        // 全局组件注册表（用于吸附对齐）
        private static readonly List<BaseWidgetWindow> _allWidgets = new();
        private static readonly object _allWidgetsLock = new();
        private const int SnapThreshold = 8; // 吸附距离（像素）

        /// <summary>
        /// 注册组件到全局列表（MainWindow 调用）
        /// </summary>
        public static void RegisterWidget(BaseWidgetWindow widget)
        {
            lock (_allWidgetsLock)
            {
                if (!_allWidgets.Contains(widget))
                    _allWidgets.Add(widget);
            }
        }

        /// <summary>
        /// 从全局列表注销组件
        /// </summary>
        public static void UnregisterWidget(BaseWidgetWindow widget)
        {
            lock (_allWidgetsLock)
            {
                _allWidgets.Remove(widget);
            }
        }

        // 组件配置
        protected WidgetConfig _config;
        protected WidgetManager _widgetManager;

        // 窗口状态
        private bool _isMouseOver = false;
        private bool _isDragging = false;
        private System.Windows.Point _dragStartPoint;
        private double _normalOpacity;
        private double _hoverOpacity;

        // 锁定状态
        private bool _isLocked = false;
        public bool IsLocked
        {
            get => _isLocked;
            set
            {
                _isLocked = value;
                _config.Settings["isLocked"] = value;
                UpdateLockState();
                SavePosition();
            }
        }

        // 桌面窗口句柄
        private IntPtr _workerWHandle = IntPtr.Zero;
        private IntPtr _desktopHandle = IntPtr.Zero;
        // 挂载目标是否为 Progman（无 WorkerW 时的回退；HWND 顺序与 WorkerW 不同）
        private bool _attachedToProgman = false;
        private DateTime _lastWorkerWMissLog = DateTime.MinValue;

        // 防抖定时器
        private DispatcherTimer? _saveTimer;

        // WorkerW 有效性检查定时器
        private DispatcherTimer? _workerWCheckTimer;

        // 调整大小吸附防重入
        private bool _isResizing = false;

        // 用户主动隐藏（区别于 Win+D 等系统隐藏：主动隐藏时不拦截、不自动恢复）
        private bool _intentionallyHidden = false;

        // 应用退出标志（MainWindow 关闭前设置，允许组件关闭）
        internal static bool IsAppClosing { get; set; } = false;

        // 置顶模式标志（桌面球切换为 true 时，WM_ACTIVATE 不推回底层，定时器也不强制拉回）
        internal bool KeepTopmost { get; private set; } = false;
        private System.Windows.Media.Brush? _originalBackground;

        /// <summary>
        /// 任意组件被强制拉回桌面层时触发（置顶状态被系统/定时器/Explorer 重启打断）。
        /// 桌面球订阅此事件以同步 _widgetsOnTop，避免状态失步。
        /// </summary>
        internal static event Action? TopmostModeBroken;

        // 单个组件主动关闭标志
        private bool _requestingClose = false;

        // Win32 文件拖放（不受窗口 z-order 限制）
        /// <summary>
        /// 子类设为 true 以启用 Win32 WM_DROPFILES 拖放支持。
        /// 解决 WorkerW 子窗口无法接收 OLE DragDrop 的问题。
        /// </summary>
        protected bool AcceptFileDrop { get; set; } = false;

        /// <summary>
        /// 子类重写此方法接收文件拖放。参数为拖入的文件路径列表。
        /// </summary>
        protected virtual void OnFileDrop(string[] files) { }

        #endregion

        #region 构造函数

        protected BaseWidgetWindow(WidgetConfig config, WidgetManager widgetManager)
        {
            _config = config;
            _widgetManager = widgetManager;

            // 注册 Explorer 重启检测（只需注册一次）
            if (!_hookRegistered)
            {
                _taskbarCreatedMsg = RegisterWindowMessage("TaskbarCreated");
                _hookRegistered = true;
            }

            // 设置窗口属性
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.CanResizeWithGrip;
            Topmost = false; // 我们自己控制层级

            // 不使用 DropShadowEffect（会导致窗口视觉偏移）
            // 阴影由各组件 XAML 中的 Border 自行处理

            // 初始位置和大小（钳回可见区域：坏配置也不能把组件放到屏幕外）
            double vsLeft = SystemParameters.VirtualScreenLeft;
            double vsTop = SystemParameters.VirtualScreenTop;
            double vsRight = vsLeft + SystemParameters.VirtualScreenWidth;
            double vsBottom = vsTop + SystemParameters.VirtualScreenHeight;
            Left = Math.Min(Math.Max(config.Position.X, vsLeft - config.Position.Width + 80), vsRight - 80);
            Top = Math.Min(Math.Max(config.Position.Y, vsTop - config.Position.Height + 80), vsBottom - 80);
            Width = config.Position.Width;
            Height = config.Position.Height;

            // 透明度
            _normalOpacity = config.NormalOpacity;
            _hoverOpacity = config.HoverOpacity;
            Opacity = _normalOpacity;

            // 事件处理
            Loaded += OnWindowLoaded;
            LocationChanged += OnLocationChanged;
            SizeChanged += OnSizeChanged;
            MouseEnter += OnMouseEnter;
            MouseLeave += OnMouseLeave;
            MouseLeftButtonDown += OnMouseLeftButtonDown;
            MouseLeftButtonUp += OnMouseLeftButtonUp;
            MouseMove += OnMouseMove;

            // 防抖保存定时器
            _saveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _saveTimer.Tick += (s, e) =>
            {
                _saveTimer.Stop();
                SavePosition();
            };

            // WorkerW 有效性检查定时器（每 30 秒检查一次）
            _workerWCheckTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30)
            };
            EnsureForegroundHook();
            _workerWCheckTimer.Tick += (s, e) =>
            {
                // 置顶模式下不检查、不拉回桌面层（桌面球主动提升的状态）
                // 用户主动隐藏的组件同样跳过，不强制恢复可见
                if (KeepTopmost || _intentionallyHidden) return;

                bool needRestore = false;
                var hwnd = new WindowInteropHelper(this).Handle;

                // 检查1：WPF 层面是否可见（Visibility != Hidden 且 Opacity > 0）
                if (Visibility != Visibility.Visible || Opacity <= 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[WorkerW 检查] WPF 窗口不可见 (Vis={Visibility}, Opacity={Opacity})，尝试恢复");
                    needRestore = true;
                }
                // 检查2：Win32 层面是否可见
                else if (hwnd != IntPtr.Zero && !IsWindowVisible(hwnd))
                {
                    System.Diagnostics.Debug.WriteLine("[WorkerW 检查] Win32 窗口不可见，尝试恢复");
                    needRestore = true;
                }
                // 检查3：WorkerW 句柄是否有效
                else if (_workerWHandle == IntPtr.Zero)
                {
                    needRestore = true;
                }
                else if (!IsWindow(_workerWHandle))
                {
                    System.Diagnostics.Debug.WriteLine("[WorkerW 检查] 句柄已失效，重新设置桌面层级");
                    _workerWHandle = IntPtr.Zero;
                    needRestore = true;
                }
                // 检查4：父子关系是否还在
                else if (hwnd != IntPtr.Zero)
                {
                    var parent = GetParent(hwnd);
                    if (parent != _workerWHandle)
                    {
                        System.Diagnostics.Debug.WriteLine($"[WorkerW 检查] 父子关系断开 (parent={parent}, expected={_workerWHandle})，重新设置桌面层级");
                        needRestore = true;
                    }
                }

                if (needRestore)
                {
                    // 确保 WPF 层面可见
                    Visibility = Visibility.Visible;
                    if (Opacity <= 0) Opacity = _normalOpacity;
                    SetDesktopLevel();
                }
            };
            _workerWCheckTimer.Start();
        }

        #endregion

        #region 窗口生命周期

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // 隐藏任务栏图标
                HideFromTaskbar();

                // 注册消息钩子（文件拖放 + Explorer 重启检测）
                var hwnd = new WindowInteropHelper(this).Handle;
                var source = HwndSource.FromHwnd(hwnd);
                source?.AddHook(WndProc);

                // 注册 Win32 文件拖放
                if (AcceptFileDrop)
                {
                    DragAcceptFiles(hwnd, true);
                }

                // 延迟设置桌面层级，确保窗口已完全初始化
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        SetDesktopLevel();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[桌面层级] 延迟设置失败: {ex.Message}");
                    }
                }), System.Windows.Threading.DispatcherPriority.Loaded);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[桌面层级] 初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// Win32 消息钩子，处理 WM_DROPFILES 和 Explorer 重启
        /// </summary>
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // Explorer 重启检测
            if (_taskbarCreatedMsg != 0 && (uint)msg == _taskbarCreatedMsg)
            {
                System.Diagnostics.Debug.WriteLine("[Explorer 重启] 检测到 Explorer 重启，刷新桌面层级");
                // WorkerW 句柄已失效，重置后重新设置桌面层级
                _workerWHandle = IntPtr.Zero;
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        SetDesktopLevel();
                        Show(); // 确保窗口可见
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[Explorer 重启] 刷新失败: {ex.Message}");
                    }
                }), System.Windows.Threading.DispatcherPriority.Loaded);
                return IntPtr.Zero;
            }

            // 点击组件后立刻推回桌面层（置顶模式下跳过）
            if ((uint)msg == 0x0006 && !KeepTopmost) // WM_ACTIVATE
            {
                var hwnd2 = new WindowInteropHelper(this).Handle;
                PushToDesktopZOrder(hwnd2);
            }

            // 拦截 Win+D "显示桌面"：检测窗口被隐藏时立即恢复（用户主动隐藏时不拦截）
            if ((uint)msg == WM_WINDOWPOSCHANGING && !_intentionallyHidden)
            {
                var wp = Marshal.PtrToStructure<WINDOWPOS>(lParam);
                if ((wp.flags & SWP_HIDEWINDOW) != 0)
                {
                    // 取消隐藏，强制显示
                    wp.flags &= ~SWP_HIDEWINDOW;
                    wp.flags |= 0x0040; // SWP_SHOWWINDOW
                    Marshal.StructureToPtr(wp, lParam, true);
                    handled = true;
                    return IntPtr.Zero;
                }

                // 取消最小化：最小化会把窗口移到停泊位 (-32000,-32000)，强制原地不动
                if (wp.x <= MinimizedParkingCoord && wp.y <= MinimizedParkingCoord)
                {
                    wp.flags |= SWP_NOMOVE | SWP_NOSIZE;
                    wp.flags |= 0x0040; // SWP_SHOWWINDOW
                    Marshal.StructureToPtr(wp, lParam, true);
                    handled = true;
                    return IntPtr.Zero;
                }
            }

            // 吞掉最小化命令（Win+D / 系统菜单 / 任务栏）
            if ((uint)msg == WM_SYSCOMMAND && !_intentionallyHidden &&
                (wParam.ToInt64() & 0xFFF0) == SC_MINIMIZE)
            {
                handled = true;
                return IntPtr.Zero;
            }

            // 兜底：仍被最小化（如资源管理器重启时的批量操作），立即恢复
            if ((uint)msg == WM_SIZE && wParam.ToInt64() == SIZE_MINIMIZED && !_intentionallyHidden)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try { ShowWindow(new WindowInteropHelper(this).Handle, SW_RESTORE); } catch { }
                }));
            }

            // 前台应用切换：重排组件层级（看桌面时置顶显示，应用激活时退到其下）
            if ((uint)msg == WM_ACTIVATEAPP && !_intentionallyHidden)
            {
                ScheduleZOrderReconcile();
            }

            // 文件拖放处理
            if ((uint)msg == WM_DROPFILES && AcceptFileDrop)
            {
                var hDrop = wParam;
                var fileCount = DragQueryFile(hDrop, 0xFFFFFFFF, null, 0);
                var files = new List<string>();

                for (uint i = 0; i < fileCount; i++)
                {
                    var sb = new System.Text.StringBuilder(260);
                    DragQueryFile(hDrop, i, sb, (uint)sb.Capacity);
                    files.Add(sb.ToString());
                }

                DragFinish(hDrop);

                if (files.Count > 0)
                {
                    OnFileDrop(files.ToArray());
                }

                handled = true;
            }

            return IntPtr.Zero;
        }


        /// <summary>
        /// 隐藏任务栏图标
        /// </summary>
        private void HideFromTaskbar()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var extendedStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, extendedStyle | WS_EX_TOOLWINDOW);
        }

        /// <summary>
        /// 设置窗口到桌面层级（在图标之上、应用程序之下）
        /// </summary>
        private void SetDesktopLevel()
        {
            try
            {
                bool wasKeepTopmost = KeepTopmost;
                KeepTopmost = false;

                var hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero)
                {
                    if (wasKeepTopmost) TopmostModeBroken?.Invoke();
                    return;
                }

                AttachToDesktopLayer(hwnd);

                // 延迟多次校正：激活/布局/DWM 可能把窗口重新提到前面
                Dispatcher.BeginInvoke(new Action(() => EnsureDesktopLayer()), System.Windows.Threading.DispatcherPriority.Background);
                Dispatcher.BeginInvoke(new Action(() => EnsureDesktopLayer()), System.Windows.Threading.DispatcherPriority.ContextIdle);

                if (wasKeepTopmost)
                {
                    TopmostModeBroken?.Invoke();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"设置桌面层级失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 把窗口挂到桌面层。从置顶恢复时先 Hide 再挂，强制 Windows 重建 z-order。
        /// </summary>
        private void AttachToDesktopLayer(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;

            // 1. 彻底清掉 Topmost（Win32 扩展样式 + 系统 z-order，不碰 WPF Topmost 属性）
            ClearTopmostStyle(hwnd);

            // 2. 从置顶恢复时，先隐藏再挂载，强制重建窗口 z-order 归属
            bool needHideShow = GetParent(hwnd) == IntPtr.Zero;
            if (needHideShow)
            {
                ShowWindow(hwnd, SW_HIDE);
            }

            // 3. 确保 WorkerW 有效
            if (_workerWHandle == IntPtr.Zero || !IsWindow(_workerWHandle))
            {
                _workerWHandle = IntPtr.Zero;
                FindDesktopWindows();
            }
            if (_workerWHandle == IntPtr.Zero)
            {
                System.Diagnostics.Debug.WriteLine("[桌面层级] WorkerW未找到");
                if (needHideShow) ShowWindow(hwnd, SW_SHOWNOACTIVATE);
                return;
            }

            // 4. SetParent：先试当前目标，失败则试 WS_CHILD / Progman
            if (!TrySetParent(hwnd, _workerWHandle))
            {
                var progman = FindWindow("Progman", null);
                if (progman != IntPtr.Zero && progman != _workerWHandle && TrySetParent(hwnd, progman))
                {
                    _workerWHandle = progman;
                    _attachedToProgman = true;
                    System.Diagnostics.Debug.WriteLine("[桌面层级] WorkerW SetParent 失败，已改挂 Progman");
                }
            }

            // 挂载只调整父子关系和 z-order，绝不改写窗口坐标。
            // GetWindowRect→坐标换算→SetWindowPos→WPF Left 每轮在高 DPI 下都会产生
            // 截断/语义偏差，被保存回配置后逐次放大，组件最终漂出屏幕外。
            // WorkerW/Progman 原点都是 (0,0)，SetParent 保持数值坐标即保持屏幕位置。
            if (GetParent(hwnd) == _workerWHandle && _workerWHandle != IntPtr.Zero)
            {
                ClearTopmostStyle(hwnd);
                // WorkerW 壁纸层：压到底；Progman 回退：放到顶（图标之上），仍随 Progman 在应用之下
                var insertAfter = _attachedToProgman ? HWND_TOP : HWND_BOTTOM;
                SetWindowPos(hwnd, insertAfter, 0, 0, 0, 0,
                    SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);
            }
            else
            {
                // 最后手段：保持顶层窗口（同样不改坐标），层级交给动态调和
                ClearTopmostStyle(hwnd);
                ReconcileZOrder();
                LogAttachFail($"SetParent 失败 parent={GetParent(hwnd)} target={_workerWHandle}");
            }
        }

        // Z 序调和防抖（前台切换事件可能连发）
        private static bool _zReconcileQueued;
        private static readonly object _zReconcileLock = new object();

        /// <summary>
        /// 挂系统前台监听：任何前台窗口变化（含 Win+D 切到桌面）都会触发层级调和
        /// </summary>
        private static void EnsureForegroundHook()
        {
            if (_fgHook != IntPtr.Zero) return;
            _fgHookProc = (hook, type, hwnd, idObj, idChild, thread, time) =>
            {
                var app = System.Windows.Application.Current;
                if (app == null) return;
                app.Dispatcher.BeginInvoke(new Action(ReconcileWidgetsZOrder),
                    System.Windows.Threading.DispatcherPriority.Background);
            };
            _fgHook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero, _fgHookProc, 0, 0, 0 /*WINEVENT_OUTOFCONTEXT*/);
        }

        /// <summary>
        /// 合并一批前台切换事件，统一调和一次层级
        /// </summary>
        private void ScheduleZOrderReconcile()
        {
            lock (_zReconcileLock)
            {
                if (_zReconcileQueued) return;
                _zReconcileQueued = true;
            }
            Dispatcher.BeginInvoke(new Action(() =>
            {
                lock (_zReconcileLock) { _zReconcileQueued = false; }
                ReconcileWidgetsZOrder();
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private static void ReconcileWidgetsZOrder()
        {
            BaseWidgetWindow[] snapshot;
            lock (_allWidgetsLock) { snapshot = _allWidgets.ToArray(); }
            foreach (var w in snapshot) w.ReconcileZOrder();
        }

        /// <summary>
        /// 组件层级动态调和：
        /// 桌面前台（Win+D/看桌面）→ 组件置顶（TOPMOST），保证"组件留在桌面之上"；
        /// 应用前台 → 组件退到该应用之下，不遮挡工作窗口。
        /// 本系统禁止跨进程 SetParent（无法挂入 Progman/WorkerW），这是可行的等效行为。
        /// </summary>
        private void ReconcileZOrder()
        {
            if (KeepTopmost || IsAppClosing) return;
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            var fg = GetForegroundWindow();
            bool desktopInFront = fg == IntPtr.Zero
                || fg == hwnd
                || IsShellWindow(fg)
                || GetParent(fg) == _workerWHandle;

            if (desktopInFront)
            {
                // 置顶才能稳定压过壁纸合成层（普通 HWND_TOP 仍会被壁纸盖住）
                var ex = GetWindowLong(hwnd, GWL_EXSTYLE);
                SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TOPMOST);
                SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0,
                    SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE);
            }
            else
            {
                ClearTopmostStyle(hwnd);
                SetWindowPos(hwnd, fg, 0, 0, 0, 0,
                    SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE);
            }
        }

        private static bool IsShellWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            var cls = new System.Text.StringBuilder(64);
            GetClassName(hwnd, cls, cls.Capacity);
            var c = cls.ToString();
            return c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd";
        }

        /// <summary>
        /// 尝试把 hwnd 挂到 parent；失败则改 WS_CHILD 再试。返回是否成功。
        /// </summary>
        private static bool TrySetParent(IntPtr hwnd, IntPtr parent)
        {
            if (parent == IntPtr.Zero) return false;

            SetParent(hwnd, parent);
            if (GetParent(hwnd) == parent) return true;

            int style = GetWindowLong(hwnd, GWL_STYLE);
            SetWindowLong(hwnd, GWL_STYLE, (style & ~WS_POPUP) | WS_CHILD);
            SetParent(hwnd, parent);
            if (GetParent(hwnd) == parent) return true;

            SetWindowLong(hwnd, GWL_STYLE, style);
            return false;
        }

        private void LogAttachFail(string msg)
        {
            var now = DateTime.UtcNow;
            if ((now - _lastWorkerWMissLog).TotalSeconds < 5) return;
            _lastWorkerWMissLog = now;
            System.Diagnostics.Debug.WriteLine($"[桌面层级] {msg}");
        }

        private void SyncWpfPosition(IntPtr hwnd, int pixelX, int pixelY)
        {
            var source = PresentationSource.FromVisual(this);
            double dpiX = 1.0, dpiY = 1.0;
            if (source?.CompositionTarget != null)
            {
                dpiX = source.CompositionTarget.TransformToDevice.M11;
                dpiY = source.CompositionTarget.TransformToDevice.M22;
            }
            if (dpiX > 0) Left = pixelX / dpiX;
            if (dpiY > 0) Top = pixelY / dpiY;
        }

        /// <summary>
        /// 确保当前仍在桌面层（延迟校正 / 定时器 / 激活 共用）
        /// </summary>
        private void EnsureDesktopLayer()
        {
            if (KeepTopmost || IsAppClosing) return;

            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            ClearTopmostStyle(hwnd);

            if (_workerWHandle == IntPtr.Zero || !IsWindow(_workerWHandle))
            {
                _workerWHandle = IntPtr.Zero;
                FindDesktopWindows();
            }
            if (_workerWHandle == IntPtr.Zero) return;

            if (GetParent(hwnd) == _workerWHandle)
            {
                var insertAfter = _attachedToProgman ? HWND_TOP : HWND_BOTTOM;
                SetWindowPos(hwnd, insertAfter, 0, 0, 0, 0,
                    SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE);
                return;
            }

            // 父子关系断开，重新挂载
            AttachToDesktopLayer(hwnd);
        }

        /// <summary>
        /// 在 z-order 中把窗口压回桌面层（激活/点击后调用）
        /// </summary>
        private void PushToDesktopZOrder(IntPtr hwnd)
        {
            if (KeepTopmost || hwnd == IntPtr.Zero) return;

            ClearTopmostStyle(hwnd);

            // 统一交给动态层级调和（桌面前景→置顶可见；应用前景→退到其下）
            ReconcileZOrder();
        }

        /// <summary>
        /// 强制清除 WS_EX_TOPMOST
        /// </summary>
        private static void ClearTopmostStyle(IntPtr hwnd)
        {
            var ex = GetWindowLong(hwnd, GWL_EXSTYLE);
            if ((ex & WS_EX_TOPMOST) != 0)
            {
                SetWindowLong(hwnd, GWL_EXSTYLE, ex & ~WS_EX_TOPMOST);
            }
            SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        /// <summary>
        /// 查找桌面挂载点。优先壁纸层 WorkerW；找不到则回退 Progman（在应用之下）。
        /// </summary>
        // 桌面挂载点全局缓存：所有组件共用同一个 WorkerW，只解析一次；
        // 避免每个组件各自发送 0x052C（每次都会堆积一个陈旧 WorkerW）导致挂载目标漂移
        private static IntPtr _sharedWorkerW = IntPtr.Zero;
        private static bool _sharedAttachedToProgman = false;
        private static readonly object _resolveLock = new object();

        private void FindDesktopWindows()
        {
            lock (_resolveLock)
            {
                // 已有有效缓存则直接复用
                if (_sharedWorkerW != IntPtr.Zero && IsWindow(_sharedWorkerW))
                {
                    _workerWHandle = _sharedWorkerW;
                    _attachedToProgman = _sharedAttachedToProgman;
                    return;
                }

                _sharedWorkerW = IntPtr.Zero;
                _sharedAttachedToProgman = false;
                _workerWHandle = IntPtr.Zero;
                _attachedToProgman = false;

                // 只按类名匹配，非英文系统 Progman 标题不是 "Program Manager"
                var progman = FindWindow("Progman", null);
                if (progman == IntPtr.Zero)
                {
                    LogWorkerWMiss("Progman 未找到");
                    return;
                }

                // 触发 WorkerW 创建（不同 Win10/11 版本参数不同）。
                // 每组参数最多发一次、找到即停，避免反复触发堆积陈旧 WorkerW
                foreach (var (wParam, lParam) in new[] { (IntPtr.Zero, IntPtr.Zero), ((IntPtr)0xD, (IntPtr)0x1) })
                {
                    SendMessageTimeout(progman, WM_SPAWN_WORKERW, wParam, lParam, 0, 1000, out _);
                    if (TryResolveWallpaperWorkerW(progman, out var spawned))
                    {
                        _sharedWorkerW = spawned;
                        _workerWHandle = spawned;
                        System.Diagnostics.Debug.WriteLine($"[桌面层级] WorkerW (DefView 兄弟)={spawned}");
                        return;
                    }
                }

                // 策略2：枚举所有顶层 WorkerW，选「无 DefView」且面积最大的
                IntPtr bestWorkerW = IntPtr.Zero;
                long bestArea = 0;
                EnumWindows((hWnd, lParam) =>
                {
                    var cls = new System.Text.StringBuilder(256);
                    GetClassName(hWnd, cls, cls.Capacity);
                    if (cls.ToString() != "WorkerW" || !IsWallpaperWorkerW(hWnd))
                        return true;

                    if (GetWindowRect(hWnd, out var r))
                    {
                        long area = (long)(r.Right - r.Left) * (r.Bottom - r.Top);
                        if (area > bestArea)
                        {
                            bestArea = area;
                            bestWorkerW = hWnd;
                        }
                    }
                    else if (bestWorkerW == IntPtr.Zero)
                    {
                        bestWorkerW = hWnd;
                    }
                    return true;
                }, IntPtr.Zero);

                if (bestWorkerW != IntPtr.Zero)
                {
                    _sharedWorkerW = bestWorkerW;
                    _workerWHandle = bestWorkerW;
                    System.Diagnostics.Debug.WriteLine($"[桌面层级] WorkerW (顶层优选)={bestWorkerW} area={bestArea}");
                    return;
                }

                // 策略3：回退 Progman（顶层窗口，可 SetParent；子窗口随 Progman 在应用之下）
                _sharedWorkerW = progman;
                _sharedAttachedToProgman = true;
                _workerWHandle = progman;
                _attachedToProgman = true;
                System.Diagnostics.Debug.WriteLine($"[桌面层级] 回退 Progman={progman}");
            }
        }

        /// <summary>
        /// 解析壁纸层 WorkerW：桌面图标视图所在窗口之后的顶层 WorkerW。
        /// 锚点必须是 Progman 或 WorkerW——资源管理器文件夹窗口同样含
        /// SHELLDLL_DefView，若按“任意含 DefView 的窗口”锚定，会挂到错误的层
        /// （表现为组件错位或藏在壁纸后面）。
        /// </summary>
        private static bool TryResolveWallpaperWorkerW(IntPtr progman, out IntPtr workerW)
        {
            workerW = IntPtr.Zero;

            var found = IntPtr.Zero;
            EnumWindows((hWnd, lParam) =>
            {
                var shellWnd = FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (shellWnd == IntPtr.Zero)
                    return true;

                var cls = new System.Text.StringBuilder(256);
                GetClassName(hWnd, cls, cls.Capacity);
                var className = cls.ToString();
                if (className != "Progman" && className != "WorkerW")
                    return true; // 排除资源管理器文件夹窗口等

                var w = FindWindowEx(IntPtr.Zero, hWnd, "WorkerW", null);
                if (w != IntPtr.Zero && IsWallpaperWorkerW(w))
                {
                    found = w;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            workerW = found;
            return found != IntPtr.Zero;
        }

        /// <summary>
        /// 壁纸层 WorkerW：顶层窗口、不含 SHELLDLL_DefView、且接近全屏。
        /// Progman 的子 WorkerW 通常无法 SetParent，必须排除；
        /// 0x052C 残留的陈旧小 WorkerW（百来像素）也必须排除——
        /// 挂到/排在它们下面会让组件位于壁纸层之下，可见标志为真却看不见。
        /// </summary>
        private static bool IsWallpaperWorkerW(IntPtr workerW)
        {
            if (workerW == IntPtr.Zero || !IsWindow(workerW)) return false;
            // 必须是顶层窗口
            if (GetParent(workerW) != IntPtr.Zero) return false;
            // 含 DefView 的是图标层
            var defView = FindWindowEx(workerW, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (defView != IntPtr.Zero) return false;
            // 面积必须接近虚拟屏幕（排除陈旧小窗口）
            if (!GetWindowRect(workerW, out var r)) return false;
            long w = r.Right - r.Left;
            long h = r.Bottom - r.Top;
            long sw = GetSystemMetrics(SM_CXVIRTUALSCREEN);
            long sh = GetSystemMetrics(SM_CYVIRTUALSCREEN);
            return sw > 0 && sh > 0 && w * h >= sw * sh / 2;
        }

        private void LogWorkerWMiss(string reason)
        {
            var now = DateTime.UtcNow;
            if ((now - _lastWorkerWMissLog).TotalSeconds < 10) return;
            _lastWorkerWMissLog = now;
            System.Diagnostics.Debug.WriteLine($"[桌面层级] {reason}");
        }

        #endregion

        #region 鼠标交互

        private void OnMouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            _isMouseOver = true;
            AnimateOpacity(_hoverOpacity);
        }

        private void OnMouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            var position = System.Windows.Input.Mouse.GetPosition(this);
            if (position.X < 0 || position.Y < 0 || position.X > ActualWidth || position.Y > ActualHeight)
            {
                _isMouseOver = false;
                AnimateOpacity(_normalOpacity);
            }
        }

        private void OnMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // 锁定时不允许拖拽
            if (_isLocked) return;

            if (e.ClickCount == 1)
            {
                _isDragging = true;
                _dragStartPoint = e.GetPosition(this);
                CaptureMouse();
                e.Handled = true;
            }
        }

        private void OnMouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                ReleaseMouseCapture();
                e.Handled = true;
            }
        }

        private void OnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_isDragging && e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                var currentPoint = e.GetPosition(this);
                var offset = currentPoint - _dragStartPoint;

                var newLeft = Left + offset.X;
                var newTop = Top + offset.Y;

                // 吸附对齐
                var snap = CalculateSnap(newLeft, newTop);
                Left = snap.X;
                Top = snap.Y;

                // 触发防抖保存
                _saveTimer?.Stop();
                _saveTimer?.Start();

                e.Handled = true;
            }
        }

        /// <summary>
        /// 计算吸附位置
        /// </summary>
        private (double X, double Y) CalculateSnap(double left, double top)
        {
            double snapX = left, snapY = top;
            double bestDx = SnapThreshold, bestDy = SnapThreshold;

            var myRight = left + Width;
            var myBottom = top + Height;
            var myCenterX = left + Width / 2;
            var myCenterY = top + Height / 2;

            BaseWidgetWindow[] snapshot;
            lock (_allWidgetsLock) { snapshot = _allWidgets.ToArray(); }
            foreach (var other in snapshot)
            {
                if (other == this || !other.IsVisible) continue;

                var oLeft = other.Left;
                var oTop = other.Top;
                var oRight = oLeft + other.Width;
                var oBottom = oTop + other.Height;
                var oCenterX = oLeft + other.Width / 2;
                var oCenterY = oTop + other.Height / 2;

                // 水平吸附：我的左/右/中 对齐 其他左/右/中
                TrySnap(left, oLeft, ref snapX, ref bestDx, 0);
                TrySnap(left, oRight, ref snapX, ref bestDx, 0);
                TrySnap(myRight, oLeft, ref snapX, ref bestDx, -Width);
                TrySnap(myRight, oRight, ref snapX, ref bestDx, -Width);
                TrySnap(myCenterX, oCenterX, ref snapX, ref bestDx, -Width / 2);

                // 垂直吸附：我的上/下/中 对齐 其他上/下/中
                TrySnap(top, oTop, ref snapY, ref bestDy, 0);
                TrySnap(top, oBottom, ref snapY, ref bestDy, 0);
                TrySnap(myBottom, oTop, ref snapY, ref bestDy, -Height);
                TrySnap(myBottom, oBottom, ref snapY, ref bestDy, -Height);
                TrySnap(myCenterY, oCenterY, ref snapY, ref bestDy, -Height / 2);
            }

            return (snapX, snapY);
        }

        /// <summary>
        /// 尝试吸附到目标位置
        /// </summary>
        private static void TrySnap(double myEdge, double otherEdge, ref double snapPos, ref double bestDist, double offset)
        {
            var dist = Math.Abs(myEdge - otherEdge);
            if (dist < bestDist)
            {
                bestDist = dist;
                snapPos = otherEdge + offset;
            }
        }

        #endregion

        #region 位置和大小保存

        private void OnLocationChanged(object? sender, EventArgs e)
        {
            if (!_isDragging)
            {
                // 非拖拽导致的位置变化（如窗口吸附），也保存
                _saveTimer?.Stop();
                _saveTimer?.Start();
            }
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            // 防重入（吸附调整大小会再次触发 SizeChanged）
            if (_isResizing) return;

            // 调整大小时，右/下边缘自动吸附到其他组件
            if (ResizeMode == ResizeMode.CanResizeWithGrip &&
                (e.PreviousSize.Width != e.NewSize.Width || e.PreviousSize.Height != e.NewSize.Height))
            {
                _isResizing = true;
                try
                {
                    var (newWidth, newHeight) = CalculateResizeSnap(e.NewSize.Width, e.NewSize.Height);
                    if (Math.Abs(newWidth - e.NewSize.Width) > 0.5 || Math.Abs(newHeight - e.NewSize.Height) > 0.5)
                    {
                        Width = newWidth;
                        Height = newHeight;
                    }
                }
                finally
                {
                    _isResizing = false;
                }
            }

            // 防抖保存，避免 resize 过程中每像素同步写盘
            _saveTimer?.Stop();
            _saveTimer?.Start();
        }

        /// <summary>
        /// 计算调整大小时的吸附值（右/下边缘对齐）
        /// </summary>
        private (double Width, double Height) CalculateResizeSnap(double newWidth, double newHeight)
        {
            var right = Left + newWidth;
            var bottom = Top + newHeight;
            var bestDw = (double)SnapThreshold;
            var bestDh = (double)SnapThreshold;
            var snapW = newWidth;
            var snapH = newHeight;

            BaseWidgetWindow[] snapshot2;
            lock (_allWidgetsLock) { snapshot2 = _allWidgets.ToArray(); }
            foreach (var other in snapshot2)
            {
                if (other == this || !other.IsVisible) continue;

                var oLeft = other.Left;
                var oTop = other.Top;
                var oRight = oLeft + other.Width;
                var oBottom = oTop + other.Height;

                // 右边缘对齐：我的右 → 其他左/右
                TryResizeSnap(right, oLeft, newWidth, ref snapW, ref bestDw);
                TryResizeSnap(right, oRight, newWidth, ref snapW, ref bestDw);

                // 下边缘对齐：我的下 → 其他上/下
                TryResizeSnap(bottom, oTop, newHeight, ref snapH, ref bestDh);
                TryResizeSnap(bottom, oBottom, newHeight, ref snapH, ref bestDh);
            }

            // 吸附后不能小于最小尺寸
            snapW = Math.Max(snapW, MinWidth > 0 ? MinWidth : 50);
            snapH = Math.Max(snapH, MinHeight > 0 ? MinHeight : 50);
            return (snapW, snapH);
        }

        /// <summary>
        /// 尝试调整大小吸附
        /// </summary>
        private static void TryResizeSnap(double myEdge, double otherEdge, double currentSize, ref double snapSize, ref double bestDist)
        {
            var dist = Math.Abs(myEdge - otherEdge);
            if (dist < bestDist)
            {
                bestDist = dist;
                // 调整宽度/高度使右/下边缘对齐到目标
                snapSize = currentSize + (otherEdge - myEdge);
            }
        }

        /// <summary>
        /// 保存位置到配置
        /// </summary>
        protected virtual void SavePosition()
        {
            // 恢复期间不保存，防止覆盖不完整配置
            if (_widgetManager.IsRestoring) return;

            // 钳回可见区域再持久化：屏幕外坐标一旦落盘会随每次启动继续放大，
            // 导致组件越漂越远直至完全不可见
            double vsLeft = SystemParameters.VirtualScreenLeft;
            double vsTop = SystemParameters.VirtualScreenTop;
            double vsRight = vsLeft + SystemParameters.VirtualScreenWidth;
            double vsBottom = vsTop + SystemParameters.VirtualScreenHeight;
            _config.Position.X = Math.Min(Math.Max(Left, vsLeft - Width + 80), vsRight - 80);
            _config.Position.Y = Math.Min(Math.Max(Top, vsTop - Height + 80), vsBottom - 80);
            _config.Position.Width = Width;
            _config.Position.Height = Height;

            try
            {
                _widgetManager.Save();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存位置失败: {ex.Message}");
            }
        }

        #endregion

        #region 透明度动画

        /// <summary>
        /// 平滑过渡透明度
        /// </summary>
        private void AnimateOpacity(double targetOpacity)
        {
            var animation = new System.Windows.Media.Animation.DoubleAnimation
            {
                To = targetOpacity,
                Duration = TimeSpan.FromMilliseconds(200),
                EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut }
            };
            BeginAnimation(OpacityProperty, animation);
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 更新配置中的透明度设置
        /// </summary>
        public void UpdateOpacitySettings(double normalOpacity, double hoverOpacity)
        {
            _normalOpacity = normalOpacity;
            _hoverOpacity = hoverOpacity;
            _config.NormalOpacity = normalOpacity;
            _config.HoverOpacity = hoverOpacity;

            // 立即应用当前状态的透明度
            Opacity = _isMouseOver ? _hoverOpacity : _normalOpacity;
        }

        /// <summary>
        /// 显示或隐藏组件
        /// </summary>
        public void SetVisible(bool visible)
        {
            _intentionallyHidden = !visible;
            if (visible)
            {
                Show();
                // 重新挂到 WorkerW 并放到最底层
                SetDesktopLevel();
            }
            else
            {
                Hide();
            }
        }

        /// <summary>
        /// 切换锁定状态
        /// </summary>
        public void ToggleLock()
        {
            IsLocked = !IsLocked;
        }

        /// <summary>
        /// 切换组件层级：true=置顶（在所有应用上面），false=恢复桌面层（在应用下面）
        /// </summary>
        public void SetTopmost(bool topmost)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            if (topmost)
            {
                // 1. 从 WorkerW 解绑，恢复为顶层窗口
                GetWindowRect(hwnd, out var rect);
                SetParent(hwnd, IntPtr.Zero);

                // 2. 设为 Topmost —— 只用 Win32，不设置 WPF Topmost 属性
                //    （WPF Topmost 会在布局/激活时重新断言，和 SetParent 打架）
                KeepTopmost = true;
                if (Topmost) Topmost = false;
                var ex = GetWindowLong(hwnd, GWL_EXSTYLE);
                SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TOPMOST);
                SetWindowPos(hwnd, HWND_TOPMOST, rect.Left, rect.Top, 0, 0,
                    SWP_NOACTIVATE | SWP_NOSIZE | SWP_SHOWWINDOW);

                SyncWpfPosition(hwnd, rect.Left, rect.Top);

                // 3. 置顶时背景改为不透明（保留原色，只改 alpha）
                if (Content is System.Windows.Controls.Border border)
                {
                    _originalBackground = border.Background;
                    if (border.Background is System.Windows.Media.SolidColorBrush brush)
                    {
                        var c = brush.Color;
                        border.Background = new System.Windows.Media.SolidColorBrush(
                            System.Windows.Media.Color.FromArgb(255, c.R, c.G, c.B));
                    }
                }
            }
            else
            {
                KeepTopmost = false;
                ClearTopmostStyle(hwnd);

                // 恢复原始背景
                if (Content is System.Windows.Controls.Border border && _originalBackground != null)
                    border.Background = _originalBackground;

                // Hide → SetParent(WorkerW) → Show，强制重建 z-order
                SetDesktopLevel();
            }
        }

        /// <summary>
        /// 更新锁定状态
        /// </summary>
        private void UpdateLockState()
        {
            if (_isLocked)
            {
                // 锁定时禁用调整大小
                ResizeMode = ResizeMode.NoResize;
            }
            else
            {
                // 解锁时允许调整大小
                ResizeMode = ResizeMode.CanResizeWithGrip;
            }
        }

        /// <summary>
        /// 加载锁定状态
        /// </summary>
        protected void LoadLockState()
        {
            if (_config.Settings.TryGetValue("isLocked", out var locked))
            {
                _isLocked = ToBool(locked);
                UpdateLockState();
            }
        }

        /// <summary>
        /// 安全类型转换（兼容 JsonElement 和原始类型）
        /// </summary>
        protected static bool ToBool(object? value, bool defaultValue = false)
        {
            if (value is System.Text.Json.JsonElement je)
                return je.ValueKind == System.Text.Json.JsonValueKind.True;
            try { return Convert.ToBoolean(value); }
            catch { return defaultValue; }
        }

        protected static int ToInt(object? value, int defaultValue = 0)
        {
            if (value is System.Text.Json.JsonElement je && je.ValueKind == System.Text.Json.JsonValueKind.Number)
                return je.GetInt32();
            try { return Convert.ToInt32(value); }
            catch { return defaultValue; }
        }

        protected static double ToDouble(object? value, double defaultValue = 0)
        {
            if (value is System.Text.Json.JsonElement je && je.ValueKind == System.Text.Json.JsonValueKind.Number)
                return je.GetDouble();
            try { return Convert.ToDouble(value); }
            catch { return defaultValue; }
        }

        protected static string ToStr(object? value, string defaultValue = "")
        {
            if (value is System.Text.Json.JsonElement je && je.ValueKind == System.Text.Json.JsonValueKind.String)
                return je.GetString() ?? defaultValue;
            return value?.ToString() ?? defaultValue;
        }

        #endregion

        #region 关闭控制

        /// <summary>
        /// 程序主动关闭组件（右键菜单"关闭组件"调用）
        /// </summary>
        public void RequestClose()
        {
            _requestingClose = true;
            Close();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // 允许关闭：应用退出 或 组件自身调用 RequestClose
            if (!IsAppClosing && !_requestingClose)
            {
                e.Cancel = true; // 拦截 Alt+F4
                return;
            }
            base.OnClosing(e);
        }

        protected override void OnClosed(EventArgs e)
        {
            // 冲刷防抖中的保存，避免关闭前 500ms 内的位置/尺寸变更丢失
            if (_saveTimer is { IsEnabled: true })
            {
                _saveTimer.Stop();
                SavePosition();
            }
            _saveTimer = null;
            _workerWCheckTimer?.Stop();
            _workerWCheckTimer = null;
            base.OnClosed(e);
        }

        #endregion
    }
}

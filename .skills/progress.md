# Development Progress

## 2026-08-06

### Completed
- 项目骨架搭建（三层架构：UI/BLL/DAL）
- 时钟组件（数字/模拟样式、农历节气、锁定功能）
- 系统监控组件（CPU/内存/硬盘使用率、GB显示、锁定功能）
- 启动器组件（拖拽添加、图标显示、重命名、多个实例、锁定功能）
- 便签组件（多颜色、防抖保存、锁定功能）
- 托盘图标管理系统
- 单例模式实现
- 桌面层级控制（WorkerW 窗口技术）
- 内存监控修复（使用 Win32 API GlobalMemoryStatusEx）
- 图标清晰度优化（32x32 大图标 + 高质量渲染）

### Added
- LunarCalendarService - 农历和节气计算服务
- BaseWidgetWindow - 组件基类（桌面层级、拖拽、锁定）
- WidgetManager - 组件管理器
- SystemMonitorService - 系统监控服务
- ConfigRepository - JSON 配置仓库

### Modified
- 时钟组件 - 添加农历节气显示
- 系统监控组件 - 修复内存显示、GB格式、锁按钮位置
- 启动器组件 - 添加重命名、多个实例支持、图标优化
- 所有组件 - 添加锁定功能

### 下午 Session

### Completed
- 天气 API 集成（和风天气 QWeather，IP 定位 + 实时天气 + 设置页面）
- 组件持久化修复（SaveSync 同步保存 + .bak 备份机制 + 原子写入）
- 桌面图标智能隐藏（OrionDesk 启动时隐藏名单图标，退出时恢复）
- 文件夹映射组件（TreeView 树形结构、懒加载、拖入文件夹路径）
- 所有组件 JsonElement 类型兼容（ToBool/ToInt/ToDouble/ToStr）
- 所有组件 OnClosed null 检查
- 隐藏窗口初始化修复（Loaded → 构造函数直接初始化）
- HttpClient gzip 解压支持
- WorkerW fallback（Topmost 降级）
- LauncherItem.ShortcutName 支持桌面图标恢复

### Added
- WeatherSettings - 天气设置模型（ApiKey、ApiHost、RefreshMinutes）
- WeatherService - 天气服务（IP 定位 via ip-api.com + QWeather 实时天气）
- SettingsWindow - 设置窗口（托盘菜单 → 设置）
- FolderWidget - 文件夹映射组件（TreeView 树形结构）

### Modified
- AppSettings - 添加 WeatherSettings 属性（永不为 null）
- MainWindow - 添加 WeatherService、设置菜单、SaveSync 同步保存
- ClockWidget - 集成天气显示、构造函数直接初始化
- BaseWidgetWindow - LoadLockState JsonElement 兼容、ToBool/ToInt 等辅助方法、WorkerW fallback
- LauncherWidget - 桌面图标智能隐藏/恢复、ShortcutName 存储
- LauncherItem - 添加 ShortcutName 属性
- StickyNoteWidget - OnClosed null 检查
- MonitorWidget - OnClosed null 检查
- ConfigRepository - SaveSync 同步保存、原子写入（tmp+rename+bak）、备份恢复

### 晚间 Session

### Completed
- 组件桌面层级统一（移除 Topmost 降级，固定 WorkerW + HWND_BOTTOM）
- 组件大小持久化（移除 XAML 硬编码 Width/Height，基类从配置读取）
- 文件夹映射树节点文字颜色修复（CreateDirectoryNode/CreateFileNode 设白色）
- 开机启动修复（Environment.ProcessPath 替代 Assembly.Location，路径加引号）
- 配置持久化全面重构（同步写入、IsRestoring 保护、.gold 黄金备份）
- Windows 关机不丢失组件（Closing 事件设 _isClosingAll，防止 Closed 删除配置）

### Modified
- BaseWidgetWindow - 移除 Topmost 降级、移除鼠标悬浮层级变化、SavePosition 改同步、IsRestoring 检查
- ConfigRepository - 全面重写：Load/Save/CreateGoldSnapshot，.gold 首次创建永不覆盖，.bak 仅主文件有效时覆盖
- WidgetManager - 简化为 Load/Save，添加 IsRestoring 标志
- MainWindow - 同步恢复、Closing 统一处理关机/退出、移除 SaveAndCleanupAsync
- ClockWidget.xaml / MonitorWidget.xaml / LauncherWidget.xaml / StickyNoteWidget.xaml / FolderWidget.xaml - 移除硬编码 Width/Height
- FolderWidget.xaml.cs - CreateDirectoryNode/CreateFileNode 添加 Foreground=White
- ClockWidget.xaml.cs / StickyNoteWidget.xaml.cs / LauncherWidget.xaml.cs / FolderWidget.xaml.cs - Save 改同步 + IsRestoring 检查

### 天气城市选择

### Completed
- 天气设置支持手动选择城市（VPN 场景下 IP 定位不准）
- 内置中国 130+ 主要城市数据库（省会 + 地级市 + 特别行政区）
- 设置页面添加城市搜索 UI（输入框 + 搜索按钮 + 结果列表 + 清除按钮）
- WeatherSettings 新增 CityName/CityLat/CityLon
- WeatherService 新增 SearchCityAsync（本地模糊匹配）
- GetWeatherAsync 优先使用配置城市，未配置时回退 IP 定位
- 设置保存后自动清除天气缓存
- 注：和风天气 GeoAPI 被安全限制（403），外部地理编码 API 不可用，改用内置数据库

### Modified
- WeatherSettings - 添加 CityName、CityLat、CityLon 属性
- WeatherService - 添加 SearchCityAsync（内置城市数据库模糊匹配）、GetWeatherAsync 支持城市参数
- SettingsWindow - 添加城市搜索 UI、WeatherService 依赖注入
- ClockWidget - UpdateWeather 传入城市配置、添加 RefreshWeather 公开方法
- MainWindow - SettingsWindow 构造函数更新、保存后清除天气缓存并立刻刷新所有时钟组件

### 天气立刻刷新

### Completed
- 设置保存后立刻刷新天气（不需要等定时器）
- ClockWidget 添加 RefreshWeather 公开方法（停止定时器→刷新→重启定时器）
- MainWindow 遍历 _activeWidgets 调用所有 ClockWidget.RefreshWeather()

## 2026-08-07

### Completed
- 启动器快捷方式名称修复（优先使用 .lnk 快捷方式名称，不再用目标 exe 文件名）
- 启动器列表视图（类似资源管理器，每行：16x16 图标 + 名称 + 路径）
- 启动器图标/列表视图切换（右键菜单，持久化 ViewMode）
- 启动器滚动条支持（ScrollViewer 包裹，内容超长自动显示）
- 移除节气功能（SolarTerms 数组、GetCurrentSolarTerm 方法、时钟组件节气显示）
- 自定义 logo.ico（嵌入 exe 图标，托盘图标从 exe 提取）

### 稳定性改进
- 全局异常处理（DispatcherUnhandledException、AppDomain.UnhandledException、TaskScheduler.UnobservedTaskException）
- GDI 句柄泄漏修复（LauncherWidget ExtractIcon 统一处理 bitmap/hBitmap 释放）
- COM 对象泄漏修复（LauncherWidget AddApplication finally 释放）
- WeatherService 退出时释放
- ConfigRepository 保存加 lock 防并发 + 文件操作重试 3 次
- StickyNoteWidget 移除冲突拖拽逻辑，复用 BaseWidgetWindow
- LauncherWidget RefreshView 空引用保护

### UI 美化
- App.xaml 集中配色系统（BgColor/SurfaceColor/BorderColor/AccentColor 等）
- App.xaml 统一 GlassBackground、ButtonStyle、SecondaryButtonStyle、InputStyle、LockButtonStyle
- App.xaml 统一 ProgressBarStyle（渐变色：绿→黄→红）
- App.xaml 添加 BooleanToVisibilityConverter（BoolToVis）
- BaseWidgetWindow 添加 DropShadowEffect 投影效果
- ClockWidget 优化（Segoe UI Light 字体、增加刻度线、更柔和配色）
- MonitorWidget 进度条改用渐变色样式
- FolderWidget TreeView 自定义展开/折叠箭头（▶/▼）、选中/悬停高亮
- LauncherWidget 使用统一 LockButtonStyle
- SettingsWindow 分组标题、分隔线、聚焦高亮输入框
- StickyNoteWidget 圆角统一、按钮透明度优化

### 吸附对齐
- BaseWidgetWindow 添加静态组件注册表（_allWidgets）
- 拖拽时自动吸附到其他组件的边缘（左/右/上/下/中，8px 阈值）
- MainWindow 创建/关闭组件时注册/注销

### Modified
- LauncherWidget.xaml - 添加 ScrollViewer、ListItemButtonStyle、视图切换菜单
- LauncherWidget.xaml.cs - 新增 RefreshView/AddAppListItem/GetSmallIcon/LaunchItem/DeleteItem，视图模式切换逻辑
- LauncherSettings - 添加 ViewMode 属性
- LunarCalendarService - 移除 SolarTerms 数组和 GetCurrentSolarTerm 方法
- ClockWidget.xaml.cs - UpdateLunarInfo 移除节气调用
- OrionDesk.UI.csproj - 添加 ApplicationIcon 指向 logo.ico
- MainWindow.xaml.cs - GetAppIcon 从 exe 提取嵌入图标、RegisterWidget/UnregisterWidget
- App.xaml - 配色系统、统一样式、BoolToVis 转换器
- BaseWidgetWindow.cs - 吸附对齐逻辑（CalculateSnap/TrySnap）

### 天气功能扩展

### Completed
- 天气 API 全面集成（5 个新 API：空气质量、3天预报、天气预警、生活指数、日出日落）
- WeatherService 扩展（新增 GetAirNowAsync/GetForecast3dAsync/GetWarningNowAsync/GetIndices1dAsync/GetSunriseSunsetAsync）
- 智能缓存策略（实时天气跟随刷新间隔、每日数据按日期缓存、预警 15 分钟独立缓存）
- WeatherInfo 扩展（新增 Aqi/AirLevel/AirCategory/Pm2p5/Pm10/Forecast/Warnings/Indices/Sunrise/Sunset）
- 新增数据模型（ForecastDay、WeatherWarning、WeatherIndex）
- WeatherDetailWindow 天气详情弹窗（分组展示：实时天气/空气质量/预警/3天预报/生活指数/天文）
- ClockWidget 天气摘要行优化（城市 天气 温度 空气等级）
- ClockWidget ToolTip 详细信息（悬停显示完整天气数据）
- ClockWidget 右键菜单添加"天气详情"入口

### Modified
- WeatherService.cs - 新增 5 个 API 调用方法、3 组缓存字段、ClearCache 扩展、WeatherInfo 扩展
- ClockWidget.xaml - 添加"天气详情"右键菜单项
- ClockWidget.xaml.cs - UpdateWeather 重写（摘要+ToolTip）、新增 BuildWeatherToolTip/FormatForecastDate/ShowWeatherDetail_Click、_lastWeatherInfo 字段
- WeatherDetailWindow.xaml - 新建天气详情弹窗 XAML
- WeatherDetailWindow.xaml.cs - 新建动态构建天气详情 UI

### 暗色滚动条

### Completed
- App.xaml 新增暗色滚动条样式（DarkScrollBarVertical/Horizontal、DarkScrollViewerStyle）
- 滑块半透明白色圆角条，悬停/拖拽变亮，轨道透明，无箭头按钮
- 应用到 SettingsWindow、WeatherDetailWindow、LauncherWidget、FolderWidget TreeView

### Modified
- App.xaml - 新增 ScrollBarLineButtonStyle、ScrollBarTrackStyle、VerticalThumbStyle、HorizontalThumbStyle、DarkScrollBarVertical、DarkScrollBarHorizontal、DarkScrollViewerStyle
- SettingsWindow.xaml - ScrollViewer 应用 DarkScrollViewerStyle
- WeatherDetailWindow.xaml - ScrollViewer 应用 DarkScrollViewerStyle
- LauncherWidget.xaml - ScrollViewer 应用 DarkScrollViewerStyle
- FolderWidget.xaml - TreeView 样式禁用内置滚动，外层 ScrollViewer 应用 DarkScrollViewerStyle

### 设置窗口布局修复

### Completed
- SettingsWindow 改为 ScrollViewer 包裹内容 + 按钮固定底部
- 窗口改为可调整大小（ResizeMode=CanResizeWithGrip），最小高度 480
- 修复刷新频率和按钮被窗口底部遮挡的问题

### Modified
- SettingsWindow.xaml - Grid 重构为 3 行（标题/ScrollViewer/按钮），移除固定 Height=540

### 文件夹映射简化

### Completed
- 文件仅显示名称.扩展名（移除大小和修改时间）
- 移除不再使用的 FormatSize 方法

### Modified
- FolderWidget.xaml.cs - CreateFileNode 简化 Header、移除 FormatSize 方法

### 便携版发布

### Completed
- OrionDesk.UI.csproj 添加发布配置（PublishSingleFile/SelfContained/win-x64）
- dotnet publish 生成 72MB 自包含单文件 exe（.NET 运行时内置）
- 便携版路径：publish\OrionDesk.UI.exe，双击即用无需安装

### Modified
- OrionDesk.UI.csproj - 添加 PublishSingleFile、SelfContained、RuntimeIdentifier、EnableCompressionInSingleFile 等发布属性

### Git 同步监控组件

### Completed
- Git 同步监控组件（自动扫描指定目录下所有 git 仓库，显示与远程的同步状态）
- GitSyncService（git CLI 调用、仓库发现、状态解析、批量检查）
- 智能扫描：扫描目录下所有子目录，标记是否为 git 仓库
- 非 git 目录灰色显示（"无仓库"标识），排在最后
- 状态显示：✅已同步 / ⬆N待推 / ⬇N待拉 / ⚠分歧 / 🔗无远程 / ❌错误
- 按状态排序：异常 > 分歧 > 待拉 > 待推 > 已同步 > 无远程
- 点击仓库名/目录名用资源管理器打开对应文件夹
- 拖入文件夹：git 仓库→添加到额外列表，非 git 目录→设为扫描路径
- UTF-8 编码修复（LANG=en_US.UTF-8 + StandardOutputEncoding，解决中文乱码）
- GIT_TERMINAL_PROMPT=0 防止弹出认证提示
- GitSyncWidget（定时刷新、状态排序、右键刷新/设置扫描路径）
- AppSettings 添加 GitSyncRefreshMinutes 全局属性
- SettingsWindow 添加 Git 同步刷新频率配置
- 防呆：非 git 目录跳过、空仓库、无权限、git 未安装、网络超时

### Added
- GitSyncSettings - 设置模型（ScanPath、ExtraRepos、RefreshMinutes）
- GitSyncService - git 命令调用服务（DiscoverDirs/CheckRepoAsync/CheckAllAsync）
- GitRepoStatus - 仓库状态信息（Branch/Status/Ahead/Behind/LastCommit 等）
- DiscoveredDir - 扫描目录信息（Name/Path/IsGitRepo）
- GitSyncStatus - 同步状态枚举（Synced/Ahead/Behind/Diverged/NoRemote/Error）
- GitSyncWidget - Git 同步监控组件

### Modified
- AppSettings.cs - 添加 GitSyncRefreshMinutes 属性
- SettingsWindow.xaml - 添加 Git 同步刷新频率输入框
- SettingsWindow.xaml.cs - 构造函数接收 gitSyncRefreshMinutes、ApplySettings/SaveButton_Click 扩展
- MainWindow.xaml.cs - 托盘菜单添加"Git 同步监控"、AddWidget/CreateWidgetWindow 注册、OpenSettings 传递 git 刷新频率
- OrionDesk.UI.csproj - 添加 DAL 项目引用

### Bug 修复

### Resolved
- LauncherWidget 图标/列表切换 bug：第二次从图标切列表时内容不显示
  - 原因：`_listPanel` 非 null 时跳过 `ContentScroller.Content = _listPanel` 赋值
  - 修复：每次切到列表模式都重新设置 `ContentScroller.Content = _listPanel`
- FolderWidget 根节点展开无内容：启动后根节点已展开但子目录不显示
  - 原因：`IsExpanded = true` 在 `FolderTree.Items.Add()` 之前设置，节点不在视觉树中懒加载不生效
  - 修复：先 Add 到树，再设置 IsExpanded = true

### Modified
- LauncherWidget.xaml.cs - RefreshView 方法修复 Content 赋值逻辑
- FolderWidget.xaml.cs - LoadTree 方法调换 Add 和 IsExpanded 顺序

### 文档更新

### Completed
- README.md 全面重写（功能特性、技术栈、项目结构、使用方法、快捷操作、许可证）
- LICENSE 文件（ISC 许可证，中英双语，版权归属星月拾貳）

### 长时间运行稳定性监控

### Completed
- DiagnosticsService 诊断服务（进程级指标采集：内存/GDI/USER/线程/句柄/GC）
- Win32 API GetGuiResources 采集 GDI 和 USER 对象数
- System.Timers.Timer 定时采集（默认 5 分钟间隔）
- CSV 日志文件记录（按日分文件，位于 logs/diagnostics_yyyy-MM-dd.csv）
- DiagnosticsWindow 诊断窗口（实时快照面板 + 历史趋势列表）
- 当前快照：工作集/私有内存/托管堆/GDI/USER/内核句柄/线程/GC 代次
- 趋势历史：交替行背景、GDI>500/USER>300 红色高亮警告
- 操作按钮：手动采集、打开日志目录
- MainWindow 托盘菜单添加"诊断"入口
- MainWindow 启动时自动启动诊断服务，退出时释放

### Added
- DiagnosticsService - 诊断服务（BLL 层，System.Timers.Timer + CSV 写入）
- DiagnosticsSnapshot - 诊断快照数据类
- DiagnosticsWindow - 诊断监控窗口（UI 层）

### Modified
- MainWindow.xaml.cs - 添加 _diagnosticsService 字段、托盘菜单"诊断"入口、OpenDiagnostics 方法、LoadAndRestore 中启动诊断服务、OnClosed 中释放

### 快捷工具组件（第一阶段）

### Completed
- QuickToolItem 模型（Id/Name/Icon/Path/Arguments/Type/RunAsAdmin/IsPreset/Category）
- QuickToolType 枚举（App/Folder/Url/Shell）
- QuickToolsSettings 模型（Items/Columns）
- QuickToolsWidget 图标网格组件（64×64 按钮、WrapPanel 自动换行、ScrollViewer 滚动）
- 12 个预置系统工具（CMD/管理员CMD/PowerShell/管理员PS/终端/任务管理器/设备管理器/服务管理/注册表/事件查看器/计算机管理/资源监视器）
- 4 个预置开发工具（VS Code/Visual Studio/Git Bash/Explorer）
- 管理员权限启动（Verb="runas" + UAC 取消静默处理）
- 右键菜单（以管理员身份运行/编辑/删除）
- QuickToolEditWindow 编辑对话框（名称/图标/类型/路径/参数/管理员权限）
- 类型切换动态显示/隐藏字段（App:全部/Folder:路径/Url:路径/Shell:命令）
- 浏览按钮（App:OpenFileDialog/Folder:FolderBrowserDialog）
- 预置工具不可删除、编辑时类型和路径不可改
- 配置持久化（Settings["items"] JSON 数组）

### Added
- QuickToolItem.cs - 快捷工具项模型 + QuickToolType 枚举
- QuickToolsSettings.cs - 快捷工具组件设置
- QuickToolsWidget.xaml/.cs - 快捷工具图标网格组件
- QuickToolEditWindow.xaml/.cs - 添加/编辑快捷工具对话框

### Modified
- MainWindow.xaml.cs - 托盘菜单添加"快捷工具"、CreateWidgetWindow 注册、默认尺寸

### Git 同步监控扩展 SVN 支持

### Completed
- VcsType 枚举（None/Git/Svn）
- DiscoveredDir 支持 VcsType（替代原 IsGitRepo）
- GitRepoStatus 新增 VcsType 字段
- SVN 仓库发现（.svn 目录检测）
- RunSvnAsync（svn CLI 调用，UTF-8 + 超时 + Kill）
- CheckSvnRepoAsync（svn info + svn status → 状态映射）
- CheckAllAsync 重载（接受 List<DiscoveredDir>，按 VcsType 分发）
- StatusText SVN 适配（"本地修改" 替代 "待推"）
- GitSyncWidget 拖拽支持 .svn 识别
- GitSyncWidget UI 显示 [Git]/[SVN] 标签
- 标题栏显示 Git+SVN 数量统计
- 分支行 SVN 显示仓库路径（🔗 图标）

### Modified
- GitSyncService.cs - 新增 VcsType 枚举、RunSvnAsync、CheckSvnRepoAsync、CheckAllAsync 重载、DiscoverDirs SVN 识别
- GitSyncWidget.xaml.cs - 拖拽 .svn 识别、VCS 标签显示、非 VCS 目录标签更新

### 日历事项组件

### Completed
- CalendarEvent 模型（Title/Start/End/IsAllDay/Type/Repeat/Note）
- EventType 枚举（Work/Life/Anniversary/Reminder，对应红/绿/蓝/黄）
- EventRepeat 枚举（None/Daily/Weekly/Monthly/Yearly）
- IsOnDate 方法（含重复规则展开：每天/每周/每月/每年）
- CalendarWidget 月视图组件（6×7 日期网格、今日高亮、非当月灰色）
- 日期格子显示事项颜色圆点（最多 3 个 + +N 提示）
- 月份切换（◀ ▶）+ 今天按钮
- 倒计时区域（组件底部，最近 5 个倒计时/正计时）
- 倒计时格式："还有 X天 HH:MM" / "已持续 X天"
- EventEditWindow 编辑对话框（标题/日期/全天切换/时间/类型/重复/备注/删除）
- 配置持久化（WidgetConfig.Settings["events"] JSON 数组）
- MainWindow 托盘菜单集成

### Added
- CalendarEvent.cs - 日历事项模型 + EventType + EventRepeat 枚举
- CalendarWidget.xaml/.cs - 月视图日历组件
- EventEditWindow.xaml/.cs - 添加/编辑事项对话框

### Modified
- MainWindow.xaml.cs - 托盘菜单添加"日历事项"、CreateWidgetWindow 注册

### 自定义暗色控件

### Completed
- DarkComboBox 自定义暗色下拉框（UserControl，Popup + ListBox，替代标准 ComboBox 白底白字问题）
- DarkDatePicker 自定义暗色日期选择器（UserControl，TextBox + Calendar 弹出层）
- InputDialog 通用输入对话框
- App.xaml 新增 DarkComboBoxItemStyle（ListBoxItem 暗色样式）
- App.xaml 新增 DarkDatePickerStyle
- EventEditWindow/QuickToolEditWindow 全部切换为 DarkComboBox
- EventEditWindow 日期选择切换为 DarkDatePicker

### Added
- Controls/DarkComboBox.xaml/.cs - 自定义暗色下拉框控件
- Controls/DarkDatePicker.xaml/.cs - 自定义暗色日期选择器控件
- Windows/InputDialog.xaml/.cs - 通用输入对话框

### Modified
- App.xaml - 添加 DarkComboBoxItemStyle、DarkDatePickerStyle
- EventEditWindow.xaml/.cs - 使用 DarkComboBox 和 DarkDatePicker
- QuickToolEditWindow.xaml/.cs - 使用 DarkComboBox

### UI 修复

### Completed
- 文件夹映射子目录缩进（ItemsPresenter Margin=16,0,0,0）
- 快捷工具锁图标切换修复（Lock_Click 添加 UpdateLockButton 调用）
- 日历编辑对话框时间区域布局优化（Grid 4列布局替代 Margin 定位）
- 时间输入框宽度调整（48px → 60px）
- CMD 设置窗口添加标题文字、滚动条使用 DarkScrollViewerStyle
- CMD 启动器图标改为白色

### Modified
- FolderWidget.xaml - ItemsPresenter 添加 Margin
- QuickToolsWidget.xaml.cs - Lock_Click 添加 UpdateLockButton
- EventEditWindow.xaml - 时间布局重构、控件样式优化
- CmdLauncherSettingsWindow.xaml - 标题、滚动条修复
- CmdLauncherWidget.xaml - 图标 Foreground=White

### 调整大小吸附

### Completed
- BaseWidgetWindow 新增调整大小时右/下边缘自动吸附逻辑
- CalculateResizeSnap 方法（遍历其他组件边缘对齐）
- _isResizing 标志防重入
- TryResizeSnap 单次吸附计算

### Modified
- BaseWidgetWindow.cs - OnSizeChanged 添加吸附逻辑、新增 CalculateResizeSnap/TryResizeSnap

### CMD 启动器组件

### Completed
- CmdLauncherWidget 大图标组件（灰色圆角背景 + 白色图标）
- 点击启动 CMD 并自动执行命令（WorkingDirectory=C:\WINDOWS\system32）
- CmdLauncherSettingsWindow（设置名称/图标/命令/起始目录）
- 右键菜单"设置"打开设置窗口
- 图标自定义（emoji 输入，存入 Settings["icon"]）

### Added
- CmdLauncherWidget.xaml/.cs - CMD 启动器组件
- CmdLauncherSettingsWindow.xaml/.cs - CMD 启动器设置对话框

### Modified
- MainWindow.xaml.cs - 托盘菜单添加"CMD 启动器"、CreateWidgetWindow 注册

### 事项编辑/删除

### Completed
- EventListWindow 事项列表弹窗（点击有事项的日期时显示）
- 每项显示颜色条 + 标题 + 详情 + ✏编辑 🗑删除按钮
- 底部"＋ 添加事项"按钮
- CalendarWidget DayButton_Click 逻辑重构（有事项→列表，无事项→添加）

### Added
- EventListWindow.xaml/.cs - 事项列表窗口

### Modified
- CalendarWidget.xaml.cs - DayButton_Click 重构、新增 OpenEditWindow 重载

### 发布与文档

### Completed
- dotnet publish 生成 72MB 自包含单文件 exe
- README.md 全面更新（新增组件、技术栈、项目结构、Controls 目录）

## 2026-08-12

### 文档中心组件

### Completed
- DocWidget 文档中心组件（指定根目录、树形结构浏览文件夹和文件）
- TreeView 懒加载（复用 FolderWidget 占位节点模式）
- 搜索功能（文件名模糊搜索，实时过滤）
- 拖放归档（从 Windows 拖入文件/文件夹 → 移动到目标目录，支持冲突处理）
- 节点级右键菜单（文件夹：新建文档/文件夹、资源管理器、刷新、重命名、删除；文件：打开、所在文件夹、复制路径、重命名、删除）
- 新建文档（Markdown、文本文档、文件夹，InputDialog 输入名称）
- 重命名（File.Move / Directory.Move）
- 删除（确认弹窗，递归删除）
- DocSettingsWindow 设置窗口（文档目录选择，FolderBrowserDialog）
- 双击文件用默认程序打开（Process.Start UseShellExecute）
- 拖放高亮（悬停目标文件夹时蓝色高亮）
- MainWindow 托盘菜单集成

### Added
- DocWidget.xaml/.cs - 文档中心组件
- DocSettingsWindow.xaml/.cs - 文档中心设置窗口

### Modified
- MainWindow.xaml.cs - 托盘菜单添加"文档中心"、AddWidget/CreateWidgetWindow 注册

### 禁用 Alt+F4 关闭组件

### Completed
- BaseWidgetWindow 添加 IsAppClosing 静态标志
- 重写 OnClosing 拦截 Alt+F4（IsAppClosing 为 false 时取消关闭）
- 添加 RequestClose() 方法供程序主动关闭
- MainWindow 退出时设置 IsAppClosing 并使用 RequestClose()

### Modified
- BaseWidgetWindow.cs - 添加 IsAppClosing、RequestClose、OnClosing 重写
- MainWindow.xaml.cs - 退出时使用 RequestClose 替代 widget.Close()

### UI 透明度调整

### Completed
- GlassBackground 背景色从 #E61E1E21（90%）调整为 #991E1E21（60%）
- 所有组件背景更加透明，毛玻璃效果更强

### Modified
- App.xaml - GlassBackgroundBrush 和 GlassBackground 样式背景色更新

### 稳定性与一致性优化（P0 + P1）

### P0 稳定性修复
- BaseWidgetWindow._allWidgets 加锁（_allWidgetsLock），Register/Unregister/迭代全部线程安全
- WeatherService 30 处裸 GetProperty 替换为 SafeGetString/SafeGetDouble 辅助方法（TryGetProperty）
- MainWindow LoadAndRestore 启动失败添加托盘消息提示
- ConfigRepository 4 处空 catch 块添加 Debug.WriteLine 日志

### P1 交互统一
- 锁定按钮位置统一到左侧（Calendar/CmdLauncher/Launcher/QuickTools/Monitor/Clock 6 个组件）
- StickyNoteWidget 锁按钮尺寸统一为 24x24/FontSize=11

### Modified
- BaseWidgetWindow.cs - _allWidgetsLock 锁对象、Register/Unregister 加锁、迭代用 ToArray 快照
- WeatherService.cs - 添加 SafeGetString/SafeGetDouble 辅助方法、30 处 GetProperty 替换
- MainWindow.xaml.cs - LoadAndRestore catch 添加 ShowTrayMessage
- ConfigRepository.cs - 添加 using System.Diagnostics、4 处 catch 添加 Debug.WriteLine
- CalendarWidget.xaml - LockButton HorizontalAlignment Right→Left
- CmdLauncherWidget.xaml - LockButton HorizontalAlignment Right→Left
- LauncherWidget.xaml - LockButton HorizontalAlignment Right→Left
- QuickToolsWidget.xaml - LockButton HorizontalAlignment Right→Left
- MonitorWidget.xaml - LockButton HorizontalAlignment Right→Left, VerticalAlignment Top→Center
- ClockWidget.xaml - LockButton HorizontalAlignment Right→Left, VerticalAlignment Top→Center
- StickyNoteWidget.xaml - LockButton 尺寸 20x20→24x24, FontSize 10→11

### UI 修复
- 日历组件锁按钮与"今天"按钮重叠 → 并排 StackPanel 左侧布局
- DocSettingsWindow 路径框高度 32→38，窗口高度 240→250

### 发布
- dotnet publish 生成 72MB 自包含单文件 exe → publish/OrionDesk.UI.exe

## 2026-08-13

### 拖放功能修复（WorkerW z-order 问题）

### Completed
- BaseWidgetWindow 添加 Win32 WM_DROPFILES 支持（绕过 WorkerW 子窗口无法接收 OLE DragDrop 的限制）
- 新增 Win32 API：DragAcceptFiles、DragQueryFile、DragFinish
- 新增 AcceptFileDrop 属性（子类设为 true 启用）和 OnFileDrop 虚方法
- WndProc 钩子处理 WM_DROPFILES 消息，提取文件路径后调用 OnFileDrop
- LauncherWidget 从 WPF DragDrop 切换到 Win32 WM_DROPFILES
- DocWidget 从 WPF DragDrop 切换到 Win32 WM_DROPFILES（保留 TreeViewItem 内部拖放：DocTree.AllowDrop = true）
- FolderWidget 从 WPF DragDrop 切换到 Win32 WM_DROPFILES
- GitSyncWidget 从 WPF DragDrop 切换到 Win32 WM_DROPFILES
- 移除 4 个组件的 WPF AllowDrop/Drop/DragOver 属性和事件处理
- 移除 LauncherWidget/DocWidget UpdateLockButton 中的 AllowDrop 赋值

### Root Cause
BaseWidgetWindow 通过 SetParent 将窗口挂到 WorkerW（桌面底层窗口），窗口处于所有应用程序后面。WPF 的 OLE DragDrop 机制需要目标窗口在前台窗口层级中，而 WorkerW 子窗口不在该层级中，导致拖拽事件无法路由到组件窗口。

### Modified
- BaseWidgetWindow.cs - 添加 using System.Collections.Generic/System.IO、Win32 API 声明（DragAcceptFiles/DragQueryFile/DragFinish）、WM_DROPFILES 常量、AcceptFileDrop/OnFileDrop、WndProc 钩子
- LauncherWidget.xaml - 移除 AllowDrop/Drop/DragOver
- LauncherWidget.xaml.cs - 构造函数设 AcceptFileDrop=true、OnDragOver/OnDrop→OnFileDrop、UpdateLockButton 移除 AllowDrop
- DocWidget.xaml - 移除 AllowDrop/Drop/DragOver
- DocWidget.xaml.cs - 构造函数设 AcceptFileDrop=true + DocTree.AllowDrop=true、OnDragOver/OnDrop→OnFileDrop、UpdateLockButton 移除 AllowDrop
- FolderWidget.xaml - 移除 AllowDrop/Drop/DragOver
- FolderWidget.xaml.cs - 构造函数设 AcceptFileDrop=true、OnDragOver/OnDrop→OnFileDrop
- GitSyncWidget.xaml - 移除 AllowDrop/Drop/DragOver
- GitSyncWidget.xaml.cs - 构造函数设 AcceptFileDrop=true、OnDragOver/OnDrop→OnFileDrop

## 2026-08-14

### 文档中心移除

### Completed
- 删除 DocWidget.xaml / DocWidget.xaml.cs
- MainWindow.xaml.cs 移除 3 处引用（托盘菜单、默认尺寸、工厂分支）
- 保留 DocSettingsWindow（FolderWidget 复用）

### 文件夹映射搜索功能

### Completed
- FolderWidget.xaml 添加搜索框（TextBox + SearchBoxStyle + placeholder），Grid 2行→3行
- FolderWidget.xaml.cs 添加 _isSearching、SearchBox_TextChanged、SearchDirectory（递归匹配文件名+相对路径）、SearchBox_GotFocus/LostFocus
- 搜索中禁用刷新，双击搜索结果直接打开

### 启动器右键设置
- FolderWidget 右键菜单添加"设置"入口，复用 DocSettingsWindow（传入自定义标题和标签）

### 时钟组件简化
- 移除模拟时钟（XAML Canvas、6个code-behind方法、ClockSettings.Style）

### 拖放功能修复

### Completed
- 恢复 WM_DROPFILES 直接注册方式（在 SetDesktopLevel 之前注册）
- 移除 DropOverlayWindow 集成（该方案返回 HTNOWHERE 导致系统不路由 WM_DROPFILES）
- BaseWidgetWindow 恢复原始 WndProc 处理 WM_DROPFILES 消息

### Root Cause
commit ba22b13 将拖放方式从直接注册改为 DropOverlayWindow 覆盖窗口代理，但 DropOverlayWindow 返回 HTNOWHERE 使系统不路由拖放消息。

### Modified
- BaseWidgetWindow.cs — 恢复 DragAcceptFiles/WndProc 直接注册、移除 _dropOverlay 字段和相关代码

### 组件消失问题修复

### Completed
- WorkerW 句柄有效性检查（IsWindow API 验证）
- Explorer 重启检测（RegisterWindowMessage "TaskbarCreated"）
- 定时检查机制（每 30 秒验证 WorkerW 句柄）
- Explorer 重启后自动刷新桌面层级

### Root Cause
Windows Explorer 重启后 WorkerW 窗口被重建，但代码缓存的旧句柄未失效（非 IntPtr.Zero），导致 SetParent 失败，组件窗口不可见。

### Modified
- BaseWidgetWindow.cs — 添加 IsWindow/RegisterWindowMessage 导入、WorkerW 有效性检查、TaskbarCreated 消息处理、_workerWCheckTimer 定时器

### 组件位置偏移修复

### Completed
- 移除 BaseWidgetWindow 窗口级别的 DropShadowEffect
- DropShadowEffect 的 BlurRadius=10 会导致窗口视觉边界扩展，在 AllowsTransparency=true 窗口上造成右下偏移

### Modified
- BaseWidgetWindow.cs — 移除 DropShadowEffect

### 时钟组件简化
- 移除模拟时钟（XAML Canvas、6个code-behind方法、ClockSettings.Style）

### Modified
- ClockWidget.xaml — 移除模拟时钟 Canvas
- ClockWidget.xaml.cs — 移除模拟时钟相关方法
- ClockSettings.cs — 移除 Style 属性

## 2026-08-25

### Win+D "显示桌面" 修复

### Completed
- WndProc 拦截 WM_WINDOWPOSCHANGING，检测 SWP_HIDEWINDOW 时立即取消隐藏
- 组件不会因 Win+D 消失

### FindDesktopWindows 多层回退

### Completed
- FindDesktopWindows 重写，4 层回退策略
- 方法1：EnumWindows 枚举（原始逻辑）
- 方法2：从 Progman 遍历兄弟窗口，按类名找 WorkerW
- 方法3：FindWindow("WorkerW", null) 直接查找
- 方法4：回退到 Progman（至少能用）
- 解决特定系统上 "WorkerW未找到" 导致组件不显示的问题

### 组件层级锁定

### Completed
- WM_ACTIVATE 拦截：窗口被激活后立刻 SetWindowPos(HWND_BOTTOM) 推回底层
- 组件始终在应用程序下面，点击不会提升层级
- 不使用 WS_EX_NOACTIVATE（会阻止 TreeView 等子控件接收鼠标事件）

### 对话框 Topmost

### Completed
- 所有 9 个对话框窗口设置 Topmost = true，确保在组件上面
- EventListWindow、EventEditWindow、WeatherDetailWindow、CmdLauncherSettingsWindow、DocSettingsWindow、QuickToolEditWindow、InputDialog、SettingsWindow、DiagnosticsWindow

### Modified
- BaseWidgetWindow.cs — 添加 GetWindow/GetClassName/ShowWindow/IsIconic API、WM_WINDOWPOSCHANGING/WM_ACTIVATE 拦截、FindDesktopWindows 4层回退
- EventListWindow.xaml.cs — 添加 Topmost = true
- EventEditWindow.xaml.cs — 添加 Topmost = true
- WeatherDetailWindow.xaml.cs — 添加 Topmost = true
- CmdLauncherSettingsWindow.xaml.cs — 添加 Topmost = true
- DocSettingsWindow.xaml.cs — 添加 Topmost = true
- QuickToolEditWindow.xaml.cs — 添加 Topmost = true
- InputDialog.xaml.cs — 添加 Topmost = true
- SettingsWindow.xaml.cs — 添加 Topmost = true
- DiagnosticsWindow.xaml.cs — 添加 Topmost = true

## 2026-09-03

### CMD 启动器增强

### Completed
- 多条命令支持（每行一条，回车分隔，`&&` 连接执行）
- 命令输入框改为多行（AcceptsReturn + TextWrapping + 滚动条）
- 设置窗口增加示例提示文字
- 移除图标下方命令文字显示

### Modified
- CmdLauncherWidget.xaml — 移除 CommandText TextBlock
- CmdLauncherWidget.xaml.cs — LaunchButton_Click 拆分多行命令用 `&&` 连接、UpdateDisplay 移除 CommandText
- CmdLauncherSettingsWindow.xaml — CommandBox 改为多行、增加示例提示、窗口高度调整
- CmdLauncherSettingsWindow.xaml.cs — 验证逻辑改为逐行检查

### 桌面悬浮球

### Completed
- DesktopBallWindow 独立 Topmost 窗口（不继承 BaseWidgetWindow）
- 单击拖动 + 双击切换组件层级（置顶/桌面层）
- 边缘吸附（留40%在外面，支持多显示器）
- 悬停效果（缩放1.15x + 透明度0.75→1.0 + 蓝色边框高亮）
- 位置持久化（AppSettings DesktopBallX/DesktopBallY）
- 启动时自动恢复桌面球（LoadAndRestore 检查 ShowDesktopBall）
- 右键菜单关闭桌面球（设置 ShowDesktopBall=false）
- 置顶时组件背景变不透明（只改 alpha 通道，保留原色）
- 置顶时 WM_ACTIVATE 不推回底层（KeepTopmost 标志）
- 点击其他应用自动退出置顶模式（Application.Deactivated 事件）

### Added
- DesktopBallWindow.xaml/.cs — 桌面悬浮球组件

### Modified
- AppSettings.cs — 添加 ShowDesktopBall、DesktopBallX、DesktopBallY 属性
- MainWindow.xaml.cs — 托盘菜单添加"桌面球"、CreateDesktopBall 方法、LoadAndRestore 自动恢复
- BaseWidgetWindow.cs — 添加 SetTopmost 方法、KeepTopmost 标志、_originalBackground 字段、WM_ACTIVATE 检查 KeepTopmost

### 移除的功能

### Completed
- 删除 ShowDesktopWidget.xaml/.cs（被桌面球替代）
- MainWindow.xaml.cs 移除 showdesktop 相关注册

### 其他修复

### Completed
- MainWindow 启动时白色窗口闪现修复（InitializeComponent 后添加 Hide()）

### 发布
- dotnet publish 生成 72MB 自包含单文件 exe → publish/OrionDesk.UI.exe

### 组件层级稳定性修复

### Completed
- 置顶：SetParent(NULL) + 仅 Win32 WS_EX_TOPMOST（不用 WPF Topmost）
- 恢复：Hide → 清 Topmost → SetParent → Show → 压层 + 延迟二次校正
- WorkerW 只接受顶层且无 DefView 的窗口；Progman 子 WorkerW 排除
- 找不到 WorkerW 时回退 Progman（子窗口 HWND_TOP，图标之上）
- SetParent 失败自动改挂 Progman（TrySetParent / WS_CHILD 重试）
- 30 秒定时器在 KeepTopmost 时跳过；TopmostModeBroken 同步桌面球

### Modified
- BaseWidgetWindow.cs — SetTopmost/AttachToDesktopLayer/TrySetParent/FindDesktopWindows/EnsureDesktopLayer/PushToDesktopZOrder
- DesktopBallWindow.xaml.cs — 订阅 TopmostModeBroken

### Root Cause
本机无顶层壁纸 WorkerW；曾误用 Progman 子 WorkerW 导致 SetParent 失败，组件停在顶层盖住应用；置顶恢复与 WPF Topmost 打架。

### 验证
- 正常状态组件在应用下面
- 桌面球双击置顶/降回正常
- Debug 出现 `回退 Progman` 或 `已挂载 parent=... progman=True`

## 2026-09-14

### Completed
- 组件层级修复用户实测通过（组件在应用下；桌面球置顶/降回正常）
- 启动器 / CMD 启动器：UAC 点「否」静默（Win32Exception 1223），不再弹错误框
- 桌面球持久化：退出/关机时不再写 ShowDesktopBall=false，修复重启后桌面球丢失
- 发布自包含单文件到 publish/OrionDesk.UI.exe

### Modified
- LauncherWidget.xaml.cs — LaunchItem 捕获 1223 静默
- CmdLauncherWidget.xaml.cs — LaunchButton_Click 同样处理
- MainWindow.xaml.cs — DesktopBall Closed 仅在非 _isClosingAll 时清 ShowDesktopBall

### Root Cause（桌面球丢失）
退出时 Closing 先 Save(true)，随后 Close() 桌面球触发 Closed 再 Save(false)，覆盖配置。

## 2026-10-14

### Completed
- 文件夹映射搜索性能修复（同事反馈"一搜索就卡"）：根因是递归全树扫描跑在 UI 线程 + 每按键触发
- 搜索改为按钮触发 + 后台线程扫描 + CancellationToken 取消 + EnumerateFiles 流式 + 上限 200 条
- 搜索中提示：转圈圆环（3/4 弧线 + RotateTransform）+ "已找到 N 条" 实时计数
- 关闭组件时 OnClosed 取消进行中的搜索
- 发布到 publish\OrionDesk.UI.exe

### Modified
- FolderWidget.xaml — 搜索行加 🔍/✕ 按钮 + 搜索中状态面板（圆环 + 计数）
- FolderWidget.xaml.cs — 搜索区重写：Task.Run + CancellationTokenSource + Progress<int> + StartBusy/StopBusy

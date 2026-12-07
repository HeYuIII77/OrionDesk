using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using OrionDesk.BLL.Models;
using OrionDesk.BLL.Services;

namespace OrionDesk.UI.Windows
{
    /// <summary>
    /// 文件夹映射组件（树形结构）
    /// 拖入文件夹路径，展开查看子目录
    /// </summary>
    public partial class FolderWidget : BaseWidgetWindow
    {
        private string _folderPath = "";
        private bool _isSearching;

        public FolderWidget(WidgetConfig config, WidgetManager widgetManager)
            : base(config, widgetManager)
        {
            AcceptFileDrop = true; // 启用 Win32 文件拖放（绕过 WorkerW z-order 限制）
            InitializeComponent();

            // 直接初始化
            LoadLockState();
            LoadFolder();
            UpdateLockButton();
        }

        /// <summary>
        /// 加载保存的文件夹路径
        /// </summary>
        private void LoadFolder()
        {
            if (_config.Settings.TryGetValue("folderPath", out var path))
            {
                var p = path.ToString();
                if (!string.IsNullOrEmpty(p) && Directory.Exists(p))
                {
                    _folderPath = p;
                    LoadTree();
                }
            }
        }

        /// <summary>
        /// 保存文件夹路径
        /// </summary>
        private void SaveFolder()
        {
            _config.Settings["folderPath"] = _folderPath;
            if (!_widgetManager.IsRestoring)
            {
                try { _widgetManager.Save(); }
                catch { }
            }
        }

        /// <summary>
        /// 加载树形结构
        /// </summary>
        private void LoadTree()
        {
            FolderTree.Items.Clear();

            if (string.IsNullOrEmpty(_folderPath) || !Directory.Exists(_folderPath))
            {
                FolderPathText.Text = "拖入文件夹路径开始";
                return;
            }

            FolderPathText.Text = Path.GetFileName(_folderPath);
            FolderPathText.ToolTip = _folderPath;

            try
            {
                var rootNode = CreateDirectoryNode(new DirectoryInfo(_folderPath));
                FolderTree.Items.Add(rootNode);
                // 先加入树再展开，否则 Expanded 事件触发时节点不在视觉树中，懒加载不生效
                rootNode.IsExpanded = true;
            }
            catch (Exception ex)
            {
                FolderPathText.Text = "读取失败";
                Debug.WriteLine($"读取文件夹失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 创建目录节点（只加载一层子项）
        /// </summary>
        private TreeViewItem CreateDirectoryNode(DirectoryInfo dirInfo)
        {
            var node = new TreeViewItem
            {
                Header = "📁 " + dirInfo.Name,
                Tag = dirInfo.FullName,
                FontWeight = FontWeights.Normal,
                Foreground = System.Windows.Media.Brushes.White
            };

            // 添加占位子节点（用于显示展开箭头）
            try
            {
                if (dirInfo.GetDirectories().Length > 0 || dirInfo.GetFiles().Length > 0)
                {
                    node.Items.Add(new TreeViewItem { Visibility = Visibility.Collapsed }); // 占位
                }
            }
            catch { }

            return node;
        }

        /// <summary>
        /// 创建文件节点（仅显示文件名.扩展名）
        /// </summary>
        private TreeViewItem CreateFileNode(FileInfo fileInfo)
        {
            return new TreeViewItem
            {
                Header = $"📄 {fileInfo.Name}",
                Tag = fileInfo.FullName,
                FontWeight = FontWeights.Normal,
                Foreground = System.Windows.Media.Brushes.White
            };
        }

        /// <summary>
        /// 展开节点时加载子项
        /// </summary>
        private void FolderTree_Expanded(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is TreeViewItem node && node.Tag is string path)
            {
                // 移除占位节点
                if (node.Items.Count == 1 && node.Items[0] is TreeViewItem placeholder && placeholder.Visibility == Visibility.Collapsed)
                {
                    node.Items.Clear();
                }
                else if (node.Items.Count > 0)
                {
                    return; // 已经加载过了
                }

                try
                {
                    var dirInfo = new DirectoryInfo(path);

                    // 添加子文件夹
                    foreach (var subDir in dirInfo.GetDirectories())
                    {
                        try
                        {
                            node.Items.Add(CreateDirectoryNode(subDir));
                        }
                        catch { }
                    }

                    // 添加文件
                    foreach (var file in dirInfo.GetFiles())
                    {
                        try
                        {
                            node.Items.Add(CreateFileNode(file));
                        }
                        catch { }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"展开目录失败: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 双击文件打开
        /// </summary>
        private void FolderTree_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (FolderTree.SelectedItem is TreeViewItem node && node.Tag is string path)
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = path,
                        UseShellExecute = true
                    });
                }
                catch { }
            }
        }

        /// <summary>
        /// Win32 文件拖放下事件（绕过 WorkerW z-order 限制）
        /// </summary>
        protected override void OnFileDrop(string[] files)
        {
            if (files.Length > 0 && Directory.Exists(files[0]))
            {
                _folderPath = files[0];
                LoadTree();
                SaveFolder();
            }
        }

        /// <summary>
        /// 关闭时取消进行中的搜索
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            CancelSearch();
            base.OnClosed(e);
        }

        #region 搜索

        /// <summary>
        /// 最多返回条数，防止结果过多时 UI 卡顿
        /// </summary>
        private const int MaxSearchResults = 200;

        /// <summary>
        /// 搜索递归深度上限（配合已访问集合防止 junction/符号链接成环导致栈溢出）
        /// </summary>
        private const int MaxSearchDepth = 32;

        private CancellationTokenSource? _searchCts;

        private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;

            // 清空文本时恢复目录树
            if (string.IsNullOrEmpty(SearchBox.Text))
            {
                CancelSearch();
                StopBusy();
                _isSearching = false;
                LoadTree();
            }
        }

        /// <summary>
        /// 回车触发搜索
        /// </summary>
        private void SearchBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                _ = StartSearchAsync();
                e.Handled = true;
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e) => _ = StartSearchAsync();

        /// <summary>
        /// 清空搜索框并恢复目录树
        /// </summary>
        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            CancelSearch();
            StopBusy();
            _isSearching = false;
            LoadTree();
        }

        /// <summary>
        /// 后台线程搜索，避免大目录卡死 UI
        /// </summary>
        private async Task StartSearchAsync()
        {
            var query = SearchBox.Text.Trim();
            if (string.IsNullOrEmpty(query))
            {
                _isSearching = false;
                LoadTree();
                return;
            }

            if (string.IsNullOrEmpty(_folderPath) || !Directory.Exists(_folderPath))
                return;

            CancelSearch(); // 取消上一次未完成的搜索
            _searchCts = new CancellationTokenSource();
            var token = _searchCts.Token;
            var rootPath = _folderPath;

            _isSearching = true;
            FolderTree.Items.Clear();
            StartBusy();

            try
            {
                // Progress 会自动回到 UI 线程更新计数
                var progress = new Progress<int>(n => SearchStatusText.Text = $"已找到 {n} 条");

                var results = await Task.Run(() =>
                {
                    var list = new List<(string Display, string FullPath)>();
                    SearchDirectory(new DirectoryInfo(rootPath), query, "", list, token, progress,
                        depth: 0, visited: new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                    return list;
                }, token);

                // 搜索期间又发起了新搜索，丢弃旧结果
                if (token.IsCancellationRequested) return;

                // 扫描完一次性挂载，避免逐条刷新 UI
                foreach (var (display, fullPath) in results)
                {
                    FolderTree.Items.Add(new TreeViewItem
                    {
                        Header = display,
                        Tag = fullPath,
                        Foreground = System.Windows.Media.Brushes.White
                    });
                }

                if (results.Count >= MaxSearchResults)
                {
                    FolderTree.Items.Add(new TreeViewItem
                    {
                        Header = $"… 结果过多，仅显示前 {MaxSearchResults} 条",
                        Foreground = System.Windows.Media.Brushes.Gray
                    });
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                // 被新搜索接管时转圈状态由新搜索维护，这里不能停
                if (!token.IsCancellationRequested) StopBusy();
            }
        }

        /// <summary>
        /// 显示搜索中状态并启动转圈动画
        /// </summary>
        private void StartBusy()
        {
            SearchStatusText.Text = "搜索中…";
            SearchBusyPanel.Visibility = Visibility.Visible;
            SearchButton.Visibility = Visibility.Collapsed;
            SpinnerRotate.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever });
        }

        /// <summary>
        /// 停止转圈并恢复搜索按钮
        /// </summary>
        private void StopBusy()
        {
            SearchBusyPanel.Visibility = Visibility.Collapsed;
            SearchButton.Visibility = Visibility.Visible;
            SpinnerRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        }

        /// <summary>
        /// 停止上一次搜索
        /// </summary>
        private void CancelSearch()
        {
            _searchCts?.Cancel();
            _searchCts = null;
        }

        /// <summary>
        /// 递归搜索目录，匹配文件名（后台线程执行，到上限或取消即停止）
        /// </summary>
        private void SearchDirectory(DirectoryInfo dir, string query, string relativePath,
            List<(string Display, string FullPath)> results, CancellationToken token, IProgress<int>? progress,
            int depth, HashSet<string> visited)
        {
            if (token.IsCancellationRequested || results.Count >= MaxSearchResults)
                return;
            if (depth > MaxSearchDepth)
                return;

            // junction/符号链接成环保护：按解析后的真实路径去重
            var identity = dir.FullName;
            try { identity = dir.ResolveLinkTarget(true)?.FullName ?? dir.FullName; } catch { }
            if (!visited.Add(identity.TrimEnd('\\')))
                return;

            try
            {
                // 搜索文件（EnumerateFiles 流式遍历，不一次性读入数组）
                foreach (var file in dir.EnumerateFiles())
                {
                    if (token.IsCancellationRequested || results.Count >= MaxSearchResults)
                        return;

                    if (file.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        var display = string.IsNullOrEmpty(relativePath)
                            ? $"📄 {file.Name}"
                            : $"📄 {file.Name}    ({relativePath})";
                        results.Add((display, file.FullName));
                        progress?.Report(results.Count);
                    }
                }

                // 递归子目录
                foreach (var subDir in dir.EnumerateDirectories())
                {
                    if (token.IsCancellationRequested || results.Count >= MaxSearchResults)
                        return;

                    var subRelative = string.IsNullOrEmpty(relativePath)
                        ? subDir.Name
                        : $"{relativePath}/{subDir.Name}";
                    SearchDirectory(subDir, query, subRelative, results, token, progress, depth + 1, visited);
                }
            }
            catch { }
        }

        private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
        {
            SearchPlaceholder.Visibility = Visibility.Collapsed;
        }

        private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(SearchBox.Text))
                SearchPlaceholder.Visibility = Visibility.Visible;
        }

        #endregion

        #region 右键菜单

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new DocSettingsWindow(_folderPath, "文件夹映射设置", "文件夹路径");
            dialog.Owner = Window.GetWindow(this);
            if (dialog.ShowDialog() == true)
            {
                _folderPath = dialog.SelectedPath;
                LoadTree();
                SaveFolder();
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            if (_isSearching) return; // 搜索中不响应刷新
            if (!string.IsNullOrEmpty(_folderPath) && Directory.Exists(_folderPath))
                LoadTree();
        }

        private void Close_Click(object sender, RoutedEventArgs e) => RequestClose();

        private void Lock_Click(object sender, RoutedEventArgs e)
        {
            ToggleLock();
            UpdateLockButton();
        }

        private void UpdateLockButton()
        {
            LockButton.Content = IsLocked ? "🔒" : "🔓";
            LockButton.ToolTip = IsLocked ? "解锁" : "锁定";
            LockMenuItem.IsChecked = IsLocked;
            LockMenuItem.Header = IsLocked ? "解锁" : "锁定";
        }

        #endregion
    }
}

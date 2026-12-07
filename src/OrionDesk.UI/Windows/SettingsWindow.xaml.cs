using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using OrionDesk.BLL.Models;
using OrionDesk.BLL.Services;
using OrionDesk.UI.Theme;

namespace OrionDesk.UI.Windows
{
    /// <summary>
    /// 设置窗口 - 配置天气 API Key、城市选择和刷新频率
    /// </summary>
    public partial class SettingsWindow : Window
    {
        private readonly WeatherSettings _weatherSettings;
        private readonly WeatherService _weatherService;
        private List<CityInfo> _searchResults = new();

        // 打开窗口时的原始值，取消/直接关闭时回滚（城市选择等是即时修改）
        private readonly string _origApiKey;
        private readonly string _origApiHost;
        private readonly int _origRefreshMinutes;
        private readonly string _origCityId;
        private readonly string _origCityName;
        private readonly double _origCityLat;
        private readonly double _origCityLon;

        /// <summary>
        /// 是否已保存
        /// </summary>
        public bool IsSaved { get; private set; }

        /// <summary>
        /// Git 同步刷新频率（读取用）
        /// </summary>
        public int GitSyncRefreshMinutes { get; private set; }

        // 释放（删除）所有组件的回调（由 MainWindow 提供）
        private readonly Action? _onReleaseAllWidgets;

        public SettingsWindow(WeatherSettings weatherSettings, WeatherService weatherService, int gitSyncRefreshMinutes = 10, Action? onReleaseAllWidgets = null)
        {
            InitializeComponent();
            WindowTheme.ApplyDarkTitleBar(this);
            Topmost = true;

            _weatherSettings = weatherSettings;
            _weatherService = weatherService;
            GitSyncRefreshMinutes = gitSyncRefreshMinutes;
            _onReleaseAllWidgets = onReleaseAllWidgets;

            _origApiKey = _weatherSettings.ApiKey;
            _origApiHost = _weatherSettings.ApiHost;
            _origRefreshMinutes = _weatherSettings.RefreshMinutes;
            _origCityId = _weatherSettings.CityId;
            _origCityName = _weatherSettings.CityName;
            _origCityLat = _weatherSettings.CityLat;
            _origCityLon = _weatherSettings.CityLon;

            // 加载当前设置
            ApiKeyBox.Text = _weatherSettings.ApiKey;
            ApiHostBox.Text = _weatherSettings.ApiHost;
            RefreshBox.Text = _weatherSettings.RefreshMinutes.ToString();
            GitRefreshBox.Text = gitSyncRefreshMinutes.ToString();

            // 显示当前城市配置
            UpdateCurrentCityDisplay();

            // 搜索框回车触发搜索
            CitySearchBox.KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Enter)
                    CitySearchButton_Click(s!, e);
            };

            // 未点保存而关闭（取消/X）时回滚即时修改，取消不再等于保存
            Closing += (s, e) =>
            {
                if (!IsSaved) RestoreOriginal();
            };
        }

        /// <summary>
        /// 更新当前城市显示
        /// </summary>
        private void UpdateCurrentCityDisplay()
        {
            if (!string.IsNullOrWhiteSpace(_weatherSettings.CityName) &&
                _weatherSettings.CityLat != 0 && _weatherSettings.CityLon != 0)
            {
                CurrentCityText.Text = $"当前：{_weatherSettings.CityName}（{_weatherSettings.CityLat:F2}, {_weatherSettings.CityLon:F2}）";
                ClearCityButton.Visibility = Visibility.Visible;
            }
            else
            {
                CurrentCityText.Text = "当前：自动定位（IP）";
                ClearCityButton.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>
        /// 搜索城市按钮
        /// </summary>
        private async void CitySearchButton_Click(object sender, RoutedEventArgs e)
        {
            var cityName = CitySearchBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(cityName))
            {
                CitySearchStatus.Text = "请输入城市名";
                return;
            }

            CitySearchStatus.Text = "搜索中...";
            CitySearchButton.IsEnabled = false;
            CityResultList.Visibility = Visibility.Collapsed;

            try
            {
                _searchResults = await _weatherService.SearchCityAsync(cityName);

                if (_searchResults.Count == 0)
                {
                    CitySearchStatus.Text = "未找到匹配城市";
                }
                else
                {
                    CitySearchStatus.Text = $"找到 {_searchResults.Count} 个城市，请点击选择：";
                    CityResultList.ItemsSource = _searchResults;
                    CityResultList.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                CitySearchStatus.Text = $"搜索失败: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"[设置] 城市搜索异常: {ex.Message}");
            }
            finally
            {
                CitySearchButton.IsEnabled = true;
            }
        }

        /// <summary>
        /// 选择城市
        /// </summary>
        private void CityResultList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CityResultList.SelectedItem is CityInfo city)
            {
                _weatherSettings.CityId = city.Id;
                _weatherSettings.CityName = city.Name;
                _weatherSettings.CityLat = city.Lat;
                _weatherSettings.CityLon = city.Lon;

                CityResultList.Visibility = Visibility.Collapsed;
                CitySearchBox.Text = "";
                CitySearchStatus.Text = $"已选择：{city.DisplayText}";
                UpdateCurrentCityDisplay();
            }
        }

        /// <summary>
        /// 清除城市选择，恢复自动定位
        /// </summary>
        private void ClearCityButton_Click(object sender, RoutedEventArgs e)
        {
            _weatherSettings.CityId = "";
            _weatherSettings.CityName = "";
            _weatherSettings.CityLat = 0;
            _weatherSettings.CityLon = 0;

            CitySearchStatus.Text = "已清除，恢复自动定位";
            UpdateCurrentCityDisplay();
        }

        /// <summary>
        /// 将界面值应用到设置对象
        /// </summary>
        private void ApplySettings()
        {
            if (int.TryParse(RefreshBox.Text, out var minutes) && minutes >= 10)
            {
                _weatherSettings.RefreshMinutes = minutes;
            }
            if (int.TryParse(GitRefreshBox.Text, out var gitMinutes) && gitMinutes >= 5)
            {
                GitSyncRefreshMinutes = gitMinutes;
            }
            _weatherSettings.ApiKey = ApiKeyBox.Text.Trim();
            _weatherSettings.ApiHost = ApiHostBox.Text.Trim();
            IsSaved = true;
        }

        /// <summary>
        /// 回滚打开窗口以来的即时修改（城市选择/清除等）
        /// </summary>
        private void RestoreOriginal()
        {
            _weatherSettings.ApiKey = _origApiKey;
            _weatherSettings.ApiHost = _origApiHost;
            _weatherSettings.RefreshMinutes = _origRefreshMinutes;
            _weatherSettings.CityId = _origCityId;
            _weatherSettings.CityName = _origCityName;
            _weatherSettings.CityLat = _origCityLat;
            _weatherSettings.CityLon = _origCityLon;
        }

        /// <summary>
        /// 保存按钮
        /// </summary>
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(RefreshBox.Text, out var minutes) || minutes < 10)
            {
                DarkMessageBox.Show("天气刷新频率不能小于 10 分钟", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                RefreshBox.Focus();
                return;
            }
            if (!int.TryParse(GitRefreshBox.Text, out var gitMinutes) || gitMinutes < 5)
            {
                DarkMessageBox.Show("Git 刷新频率不能小于 5 分钟", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                GitRefreshBox.Focus();
                return;
            }

            // 先应用再关窗（设置 DialogResult 会同步触发 Closing）
            ApplySettings();
            DialogResult = true;
            Close();
        }

        /// <summary>
        /// 取消按钮
        /// </summary>
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            // 直接关闭；Closing 中未保存则回滚即时修改
            Close();
        }

        /// <summary>
        /// 释放所有组件：删除全部组件及配置，之后由用户手动重新添加摆放
        /// </summary>
        private void ReleaseAllWidgets_Click(object sender, RoutedEventArgs e)
        {
            if (_onReleaseAllWidgets == null) return;

            if (DarkMessageBox.Show(
                    "将删除全部组件及其配置（含位置、内容）。\n删除后可从托盘「添加组件」重新手动添加摆放。\n\n确定删除？",
                    "释放所有组件", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            _onReleaseAllWidgets();
        }
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Button = System.Windows.Controls.Button;

namespace OrionDesk.UI.Theme
{
    /// <summary>
    /// 暗色消息对话框，替代原生 MessageBox（与组件视觉一致）。
    /// API 与 System.Windows.MessageBox.Show 常用重载对齐。
    /// </summary>
    public partial class DarkMessageBox : Window
    {
        private MessageBoxResult _result = MessageBoxResult.None;

        private DarkMessageBox()
        {
            InitializeComponent();
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) { _result = MessageBoxResult.Cancel; Close(); }
            };
        }

        public static MessageBoxResult Show(string messageBoxText)
            => Show(messageBoxText, "OrionDesk", MessageBoxButton.OK, MessageBoxImage.None);

        public static MessageBoxResult Show(string messageBoxText, string caption)
            => Show(messageBoxText, caption, MessageBoxButton.OK, MessageBoxImage.None);

        public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button)
            => Show(messageBoxText, caption, button, MessageBoxImage.None);

        public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon)
        {
            var box = new DarkMessageBox
            {
                CaptionText = { Text = string.IsNullOrEmpty(caption) ? "OrionDesk" : caption },
                MessageText = { Text = messageBoxText }
            };

            box.ApplyIcon(icon);
            box.BuildButtons(button);
            box.ShowDialog();
            return box._result;
        }

        private void ApplyIcon(MessageBoxImage icon)
        {
            // Segoe MDL2 Assets 字形（用码点构造，避免转义/编码问题）
            (string glyph, Brush color, bool visible) = icon switch
            {
                MessageBoxImage.Error or MessageBoxImage.Hand or MessageBoxImage.Stop
                    => ((char)0xE783 + "", new SolidColorBrush(Color.FromRgb(0xF6, 0x5E, 0x65)), true),
                MessageBoxImage.Warning or MessageBoxImage.Exclamation
                    => ((char)0xE7BA + "", new SolidColorBrush(Color.FromRgb(0xFF, 0xB0, 0x20)), true),
                MessageBoxImage.Information or MessageBoxImage.Asterisk
                    => ((char)0xE946 + "", new SolidColorBrush(Color.FromRgb(0x4C, 0x8D, 0xFF)), true),
                MessageBoxImage.Question
                    => ((char)0xE9CE + "", new SolidColorBrush(Color.FromRgb(0x4C, 0x8D, 0xFF)), true),
                _ => ("", Brushes.White, false)
            };

            IconText.Text = glyph;
            IconText.Foreground = color;
            IconText.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BuildButtons(MessageBoxButton button)
        {
            switch (button)
            {
                case MessageBoxButton.OK:
                    AddButton("确定", MessageBoxResult.OK, isPrimary: true);
                    break;
                case MessageBoxButton.OKCancel:
                    AddButton("确定", MessageBoxResult.OK, isPrimary: true);
                    AddButton("取消", MessageBoxResult.Cancel);
                    break;
                case MessageBoxButton.YesNo:
                    AddButton("是", MessageBoxResult.Yes, isPrimary: true);
                    AddButton("否", MessageBoxResult.No);
                    break;
                case MessageBoxButton.YesNoCancel:
                    AddButton("是", MessageBoxResult.Yes, isPrimary: true);
                    AddButton("否", MessageBoxResult.No);
                    AddButton("取消", MessageBoxResult.Cancel);
                    break;
            }
        }

        private void AddButton(string text, MessageBoxResult result, bool isPrimary = false)
        {
            var btn = new Button
            {
                Content = text,
                MinWidth = 76,
                Margin = new Thickness(8, 0, 0, 0),
                Style = (Style)FindResource(isPrimary ? "ButtonStyle" : "SecondaryButtonStyle")
            };
            btn.Click += (s, e) =>
            {
                _result = result;
                Close();
            };
            ButtonPanel.Children.Add(btn);
        }
    }
}

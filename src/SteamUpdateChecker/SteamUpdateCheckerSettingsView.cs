using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace SteamUpdateChecker
{
    public sealed class SteamUpdateCheckerSettingsView : UserControl
    {
        public SteamUpdateCheckerSettingsView()
        {
            var root = new StackPanel
            {
                Margin = new Thickness(12)
            };

            root.Children.Add(CreateCheckBox(
                "\u542f\u52a8 Playnite \u540e\u81ea\u52a8\u9759\u9ed8\u68c0\u67e5",
                "Settings.AutoScanOnStartup"));

            root.Children.Add(CreateCheckBox(
                "\u9759\u9ed8\u68c0\u67e5\u53d1\u73b0\u66f4\u65b0\u65f6\u663e\u793a\u901a\u77e5",
                "Settings.ShowNotificationAfterStartupScan"));

            root.Children.Add(CreateCheckBox(
                "\u5728\u4fa7\u8fb9\u680f\u663e\u793a Steam \u5f85\u66f4\u65b0\u5165\u53e3",
                "Settings.ShowSidebarIndicator"));

            root.Children.Add(CreateCheckBox(
                "\u5728\u9876\u90e8\u680f\u663e\u793a Steam \u5f85\u66f4\u65b0\u6309\u94ae",
                "Settings.ShowTopPanelIndicator"));

            var delayPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 10, 0, 0)
            };
            delayPanel.Children.Add(new TextBlock
            {
                Text = "\u542f\u52a8\u68c0\u67e5\u5ef6\u8fdf\uff08\u79d2\uff09",
                VerticalAlignment = VerticalAlignment.Center,
                Width = 160
            });

            var delayBox = new TextBox
            {
                Width = 80
            };
            delayBox.SetBinding(TextBox.TextProperty, new Binding("Settings.StartupScanDelaySeconds")
            {
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });
            delayPanel.Children.Add(delayBox);

            root.Children.Add(delayPanel);

            Content = root;
        }

        private static CheckBox CreateCheckBox(string text, string bindingPath)
        {
            var checkBox = new CheckBox
            {
                Content = text,
                Margin = new Thickness(0, 0, 0, 8)
            };

            checkBox.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, new Binding(bindingPath)
            {
                Mode = BindingMode.TwoWay
            });

            return checkBox;
        }
    }
}

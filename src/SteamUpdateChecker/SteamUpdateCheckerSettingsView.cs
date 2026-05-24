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
                "\u542f\u52a8 Playnite \u540e\u81ea\u52a8\u9759\u9ed8\u68c0\u67e5\uff08\u9876\u680f\u663e\u793a\u8fdb\u5ea6\uff0c\u4e0b\u6b21\u542f\u52a8\u751f\u6548\uff09",
                "Settings.AutoScanOnStartup"));

            root.Children.Add(CreateCheckBox(
                "\u9759\u9ed8\u68c0\u67e5\u540e\u5728 Playnite \u901a\u77e5\u680f\u63d0\u793a",
                "Settings.ShowNotificationAfterStartupScan"));

            root.Children.Add(CreateCheckBox(
                "\u540c\u65f6\u68c0\u67e5\u672a\u5b89\u88c5\u6e38\u620f\uff08\u9700\u8981\u80fd\u8bc6\u522b Steam AppID \u548c\u5bf9\u6bd4\u65f6\u95f4\uff09",
                "Settings.CheckUninstalledGames"));

            root.Children.Add(CreateCheckBox(
                "\u5728\u4fa7\u8fb9\u680f\u663e\u793a Steam \u5f85\u66f4\u65b0\u5165\u53e3",
                "Settings.ShowSidebarIndicator"));

            root.Children.Add(CreateCheckBox(
                "\u5728\u6e38\u620f\u8be6\u60c5\u91cc\u663e\u793a Steam \u66f4\u65b0\u72b6\u6001",
                "Settings.ShowGameDetailsStatus"));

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

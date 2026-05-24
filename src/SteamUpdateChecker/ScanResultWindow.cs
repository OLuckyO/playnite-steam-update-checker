using Playnite.SDK;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SteamUpdateChecker
{
    internal static class ScanResultWindow
    {
        public static void Show(IPlayniteAPI playniteApi, string resultText)
        {
            var window = playniteApi.Dialogs.CreateWindow(new WindowCreationOptions
            {
                ShowCloseButton = true,
                ShowMaximizeButton = true,
                ShowMinimizeButton = false
            });

            window.Title = "Steam Update Checker";
            window.Width = 900;
            window.Height = 650;
            window.MinWidth = 640;
            window.MinHeight = 420;
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var root = new DockPanel
            {
                Margin = new Thickness(12)
            };

            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };

            var closeButton = new Button
            {
                Content = "OK",
                Width = 88,
                IsDefault = true,
                IsCancel = true
            };
            closeButton.Click += (sender, args) => window.Close();
            buttonPanel.Children.Add(closeButton);
            DockPanel.SetDock(buttonPanel, Dock.Bottom);
            root.Children.Add(buttonPanel);

            var textBox = new TextBox
            {
                Text = resultText,
                IsReadOnly = true,
                AcceptsReturn = true,
                AcceptsTab = true,
                TextWrapping = TextWrapping.NoWrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                FontFamily = new FontFamily("Consolas")
            };
            root.Children.Add(textBox);

            window.Content = root;
            window.ShowDialog();
        }
    }
}

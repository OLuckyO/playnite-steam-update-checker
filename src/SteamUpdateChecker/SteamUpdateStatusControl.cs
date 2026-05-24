using Playnite.SDK.Controls;
using Playnite.SDK.Models;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SteamUpdateChecker
{
    internal sealed class SteamUpdateStatusControl : PluginUserControl
    {
        private readonly SteamUpdateCheckerPlugin plugin;
        private readonly Border root;
        private readonly TextBlock statusText;
        private readonly TextBlock detailText;

        public SteamUpdateStatusControl(SteamUpdateCheckerPlugin plugin)
        {
            this.plugin = plugin;

            root = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Color.FromRgb(214, 185, 64)),
                Background = new SolidColorBrush(Color.FromArgb(34, 214, 185, 64)),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 10)
            };

            var panel = new StackPanel();
            statusText = new TextBlock
            {
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            };
            panel.Children.Add(statusText);

            detailText = new TextBlock
            {
                Margin = new Thickness(0, 4, 0, 0),
                Opacity = 0.85,
                TextWrapping = TextWrapping.Wrap
            };
            panel.Children.Add(detailText);

            root.Child = panel;
            Content = root;
            plugin.GameDetailsStatusChanged += OnGameDetailsStatusChanged;
            Unloaded += OnUnloaded;
            UpdateStatus(GameContext);
        }

        public override void GameContextChanged(Game oldContext, Game newContext)
        {
            base.GameContextChanged(oldContext, newContext);
            UpdateStatus(newContext);
        }

        private void OnGameDetailsStatusChanged(object sender, System.EventArgs args)
        {
            UpdateStatus(GameContext);
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            plugin.GameDetailsStatusChanged -= OnGameDetailsStatusChanged;
            Unloaded -= OnUnloaded;
        }

        private void UpdateStatus(Game game)
        {
            if (!plugin.ShouldShowGameDetailsStatus(game))
            {
                Visibility = Visibility.Collapsed;
                return;
            }

            Visibility = Visibility.Visible;

            var result = plugin.GetLastScanResult(game.Id);
            statusText.Text = "Steam \u66f4\u65b0\u72b6\u6001\uff1a\u5f85\u66f4\u65b0";

            if (result != null && result.LatestSteamEvent != null)
            {
                detailText.Text = "\u6700\u65b0 Steam \u66f4\u65b0\uff1a" +
                    DateTimeHelpers.Format(result.LatestSteamEvent.PublishedAt) +
                    "  " +
                    result.LatestSteamEvent.Title;
            }
            else
            {
                detailText.Text = "\u8be5\u6e38\u620f\u5df2\u88ab\u6807\u8bb0\u4e3a Steam \u4e0a\u6709\u66f4\u65b0\u7684\u52a8\u6001\u3002";
            }
        }
    }
}

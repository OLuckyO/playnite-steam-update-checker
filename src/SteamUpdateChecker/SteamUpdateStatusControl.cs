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
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Color.FromArgb(72, 255, 255, 255)),
                Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            root.SetResourceReference(Border.BorderBrushProperty, "PanelSeparatorBrush");

            var panel = new StackPanel();
            statusText = new TextBlock
            {
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            };
            statusText.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            panel.Children.Add(statusText);

            detailText = new TextBlock
            {
                Margin = new Thickness(0, 4, 0, 0),
                Opacity = 0.85,
                TextWrapping = TextWrapping.Wrap
            };
            detailText.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            panel.Children.Add(detailText);

            root.Child = panel;
            Content = root;
            plugin.GameDetailsStatusChanged += OnGameDetailsStatusChanged;
            Loaded += OnLoaded;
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

        private void OnLoaded(object sender, RoutedEventArgs args)
        {
            var panelBackground = TryFindResource("DetailsViewPanelBackgroundBrush") as Brush;
            if (panelBackground != null)
            {
                root.Background = panelBackground;
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            plugin.GameDetailsStatusChanged -= OnGameDetailsStatusChanged;
            Loaded -= OnLoaded;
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

            var latestEvent = plugin.GetLatestKnownSteamEvent(game.Id);
            statusText.Text = "Steam \u66f4\u65b0\u72b6\u6001\uff1a\u5f85\u66f4\u65b0";

            if (latestEvent != null)
            {
                detailText.Text = "\u6700\u65b0 Steam \u66f4\u65b0\uff1a" +
                    DateTimeHelpers.Format(latestEvent.PublishedAt) +
                    "  " +
                    latestEvent.Title;
            }
            else
            {
                detailText.Text = "\u8be5\u6e38\u620f\u5df2\u88ab\u6807\u8bb0\u4e3a Steam \u4e0a\u6709\u66f4\u65b0\u7684\u52a8\u6001\u3002";
            }
        }
    }
}

using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SteamUpdateChecker
{
    internal sealed class PendingUpdatesView : UserControl
    {
        private readonly SteamUpdateCheckerPlugin plugin;
        private readonly ListBox listBox;

        public PendingUpdatesView(SteamUpdateCheckerPlugin plugin)
        {
            this.plugin = plugin;

            var root = new DockPanel
            {
                Margin = new Thickness(12)
            };

            var header = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 10)
            };

            var scanButton = new Button
            {
                Content = "\u68c0\u67e5",
                Width = 76,
                Margin = new Thickness(0, 0, 8, 0)
            };
            scanButton.Click += (sender, args) => plugin.StartManualScan();
            header.Children.Add(scanButton);

            var resultButton = new Button
            {
                Content = "\u7ed3\u679c",
                Width = 76
            };
            resultButton.Click += (sender, args) => plugin.ShowLastScanResults();
            header.Children.Add(resultButton);

            DockPanel.SetDock(header, Dock.Top);
            root.Children.Add(header);

            var hint = new TextBlock
            {
                Text = "\u53cc\u51fb\u6e38\u620f\u53ef\u5728 Playnite \u4e2d\u9009\u4e2d\u5b83\u3002",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            };
            DockPanel.SetDock(hint, Dock.Top);
            root.Children.Add(hint);

            listBox = new ListBox();
            listBox.MouseDoubleClick += OnListMouseDoubleClick;
            root.Children.Add(listBox);

            Content = root;
            Reload();
        }

        private void Reload()
        {
            var games = plugin.GetPendingUpdateGames()
                .OrderBy(game => game.Name)
                .Select(game => new PendingUpdateItem(game))
                .ToList();

            listBox.ItemsSource = games.Count == 0
                ? new List<PendingUpdateItem> { new PendingUpdateItem(null) }
                : games;
        }

        private void OnListMouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var item = listBox.SelectedItem as PendingUpdateItem;
            if (item != null && item.GameId.HasValue)
            {
                plugin.SelectGame(item.GameId.Value);
            }
        }

        private sealed class PendingUpdateItem
        {
            public PendingUpdateItem(Game game)
            {
                if (game == null)
                {
                    DisplayName = "\u6ca1\u6709\u5f85\u66f4\u65b0\u6e38\u620f";
                    return;
                }

                GameId = game.Id;
                DisplayName = "\u5f85\u66f4\u65b0  " + game.Name;
            }

            public Guid? GameId { get; private set; }
            public string DisplayName { get; private set; }

            public override string ToString()
            {
                return DisplayName;
            }
        }
    }
}

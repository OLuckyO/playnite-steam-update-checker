using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SteamUpdateChecker
{
    public sealed class SteamUpdateCheckerSettings
    {
        public bool AutoScanOnStartup { get; set; }
        public bool ShowNotificationAfterStartupScan { get; set; }
        public bool CheckUninstalledGames { get; set; }
        public bool ShowSidebarIndicator { get; set; }
        public bool ShowGameDetailsStatus { get; set; }
        public int StartupScanDelaySeconds { get; set; }

        public SteamUpdateCheckerSettings()
        {
            AutoScanOnStartup = false;
            ShowNotificationAfterStartupScan = false;
            CheckUninstalledGames = false;
            ShowSidebarIndicator = true;
            ShowGameDetailsStatus = true;
            StartupScanDelaySeconds = 10;
        }

        public SteamUpdateCheckerSettings GetCopy()
        {
            return new SteamUpdateCheckerSettings
            {
                AutoScanOnStartup = AutoScanOnStartup,
                ShowNotificationAfterStartupScan = ShowNotificationAfterStartupScan,
                CheckUninstalledGames = CheckUninstalledGames,
                ShowSidebarIndicator = ShowSidebarIndicator,
                ShowGameDetailsStatus = ShowGameDetailsStatus,
                StartupScanDelaySeconds = StartupScanDelaySeconds
            };
        }
    }

    public sealed class SteamUpdateCheckerSettingsViewModel : ISettings, INotifyPropertyChanged
    {
        private readonly SteamUpdateCheckerPlugin plugin;
        private SteamUpdateCheckerSettings editingClone;
        private SteamUpdateCheckerSettings settings;

        public event PropertyChangedEventHandler PropertyChanged;

        public SteamUpdateCheckerSettings Settings
        {
            get { return settings; }
            set
            {
                settings = value;
                OnPropertyChanged();
            }
        }

        public SteamUpdateCheckerSettingsViewModel(SteamUpdateCheckerPlugin plugin)
        {
            this.plugin = plugin;
            Settings = plugin.LoadPluginSettings<SteamUpdateCheckerSettings>() ?? new SteamUpdateCheckerSettings();
        }

        public void BeginEdit()
        {
            editingClone = Settings.GetCopy();
        }

        public void CancelEdit()
        {
            Settings = editingClone ?? Settings;
        }

        public void EndEdit()
        {
            plugin.SavePluginSettings(Settings);
            plugin.RefreshUiExtensionItems();
            plugin.NotifyGameDetailsStatusChanged();
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();

            if (Settings.StartupScanDelaySeconds < 0 || Settings.StartupScanDelaySeconds > 600)
            {
                errors.Add("Startup scan delay must be between 0 and 600 seconds.");
            }

            return errors.Count == 0;
        }

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            var handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}

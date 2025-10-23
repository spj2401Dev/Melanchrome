using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Melanchrome.Services;
using Melanchrome.Models;
using System.Windows.Forms;
using System.Drawing;
using Application = System.Windows.Application;

namespace Melanchrome
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly ConfigService _configService;
        private readonly ImmichApiProxy _immichApi;
        private readonly WallpaperService _wallpaperService;
        private readonly WallpaperRotationService _rotationService;
        private readonly ImageCacheService _cacheService;
        private readonly StartupService _startupService;
        private AppSettings _settings;
        private NotifyIcon? _notifyIcon;

        public MainWindow()
        {
            InitializeComponent();

            // Initialize services
            _configService = new ConfigService();
            _immichApi = new ImmichApiProxy();
            _wallpaperService = new WallpaperService(_configService);
            _rotationService = new WallpaperRotationService(_immichApi, _wallpaperService, _configService);
            _cacheService = new ImageCacheService(_configService);
            _startupService = new StartupService();

            // Subscribe to status changes
            _rotationService.StatusChanged += OnStatusChanged;
            _rotationService.CacheChanged += OnCacheChanged;

            // Initialize system tray
            InitializeSystemTray();

            // Load saved settings
            LoadSettings();
            
            // Update cache info
            UpdateCacheInfo();
            
            // Check for command line arguments (minimized start)
            var args = Environment.GetCommandLineArgs();
            if (args.Contains("--minimized") || _settings.StartMinimized)
            {
                WindowState = WindowState.Minimized;
                Hide();
            }
            else
            {
                // Show onboarding if first time
                ShowOnboardingIfNeeded();
            }
        }

        private void ShowOnboardingIfNeeded()
        {
            if (_settings.ShowOnboarding)
            {
                var onboarding = new OnboardingWindow();
                var result = onboarding.ShowDialog();
                
                if (result == true)
                {
                    // Update start minimized setting
                    _settings.StartMinimized = onboarding.StartMinimized;
                    _configService.SaveSettings(_settings);
                }
            }
        }

        private void InitializeSystemTray()
        {
            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = Helpers.IconHelper.CreateApplicationIcon();
            _notifyIcon.Text = "Melanchrome";
            _notifyIcon.Visible = true;

            // Create context menu
            var contextMenu = new ContextMenuStrip();
            
            var showMenuItem = new ToolStripMenuItem("Show Window");
            showMenuItem.Click += (s, e) => ShowWindow();
            contextMenu.Items.Add(showMenuItem);
            
            contextMenu.Items.Add(new ToolStripSeparator());
            
            var startMenuItem = new ToolStripMenuItem("Start Slideshow");
            startMenuItem.Click += (s, e) => 
            {
                if (StartButton.IsEnabled)
                {
                    StartButton_Click(s, new RoutedEventArgs());
                }
            };
            contextMenu.Items.Add(startMenuItem);
            
            var stopMenuItem = new ToolStripMenuItem("Stop Slideshow");
            stopMenuItem.Click += (s, e) => 
            {
                if (StopButton.IsEnabled)
                {
                    StopButton_Click(s, new RoutedEventArgs());
                }
            };
            contextMenu.Items.Add(stopMenuItem);
            
            contextMenu.Items.Add(new ToolStripSeparator());
            
            var exitMenuItem = new ToolStripMenuItem("Exit");
            exitMenuItem.Click += (s, e) => ExitApplication();
            contextMenu.Items.Add(exitMenuItem);

            _notifyIcon.ContextMenuStrip = contextMenu;
            _notifyIcon.DoubleClick += (s, e) => ShowWindow();
        }

        private void ShowWindow()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        private void ExitApplication()
        {
            _notifyIcon?.Dispose();
            Application.Current.Shutdown();
        }

        private void LoadSettings()
        {
            _settings = _configService.LoadSettings();
            
            ServerUrlTextBox.Text = _settings.ServerUrl;
            ApiKeyPasswordBox.Password = _settings.ApiKey;
            UseAllPhotosCheckBox.IsChecked = _settings.UseAllPhotos;
            StartupCheckBox.IsChecked = _startupService.IsStartupEnabled();
            
            // Load interval - convert from seconds, default to minutes for better UX
            if (_settings.IntervalSeconds >= 60 && _settings.IntervalSeconds % 60 == 0)
            {
                IntervalTextBox.Text = (_settings.IntervalSeconds / 60).ToString();
                IntervalUnitComboBox.SelectedIndex = 1; // Minutes
            }
            else if (_settings.IntervalSeconds == 300) // Default case
            {
                IntervalTextBox.Text = "5";
                IntervalUnitComboBox.SelectedIndex = 1; // Minutes
            }
            else
            {
                IntervalTextBox.Text = _settings.IntervalSeconds.ToString();
                IntervalUnitComboBox.SelectedIndex = 0; // Seconds
            }

            if (!string.IsNullOrEmpty(_settings.ServerUrl) && !string.IsNullOrEmpty(_settings.ApiKey))
            {
                _ = LoadAlbumsAsync();
            }
            
            UpdateAlbumControlsState();
        }

        private void SaveSettings()
        {
            _settings.ServerUrl = ServerUrlTextBox.Text.Trim();
            _settings.ApiKey = ApiKeyPasswordBox.Password.Trim();
            _settings.UseAllPhotos = UseAllPhotosCheckBox.IsChecked ?? false;
            
            // Parse interval
            if (int.TryParse(IntervalTextBox.Text, out int interval) && interval > 0)
            {
                if (IntervalUnitComboBox.SelectedIndex == 1) // Minutes
                {
                    _settings.IntervalSeconds = interval * 60;
                }
                else // Seconds
                {
                    _settings.IntervalSeconds = interval;
                }
            }
            else
            {
                _settings.IntervalSeconds = 300; // Default 5 minutes
                IntervalTextBox.Text = "5";
                IntervalUnitComboBox.SelectedIndex = 1;
            }

            if (!_settings.UseAllPhotos && AlbumComboBox.SelectedValue != null)
            {
                _settings.AlbumId = AlbumComboBox.SelectedValue.ToString() ?? string.Empty;
            }

            _configService.SaveSettings(_settings);
        }

        private async void TestConnectionButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                AddStatus("Testing connection...");
                TestConnectionButton.IsEnabled = false;

                var serverUrl = ServerUrlTextBox.Text.Trim();
                var apiKey = ApiKeyPasswordBox.Password.Trim();

                if (string.IsNullOrEmpty(serverUrl) || string.IsNullOrEmpty(apiKey))
                {
                    AddStatus("Error: Server URL and API Key are required");
                    return;
                }

                _immichApi.Configure(serverUrl, apiKey);
                var success = await _immichApi.TestConnectionAsync();

                if (success)
                {
                    var serverInfo = await _immichApi.GetServerInfoAsync();
                    AddStatus($"✓ Connection successful! Server info: {serverInfo}");
                    SaveSettings();
                    await LoadAlbumsAsync();
                }
                else
                {
                    AddStatus("✗ Connection failed. Check your server URL and API key.");
                    AddStatus($"  Make sure the URL is correct (e.g., https://demo.immich.app or http://localhost:2283)");
                }
            }
            catch (Exception ex)
            {
                AddStatus($"✗ Connection error: {ex.Message}");
            }
            finally
            {
                TestConnectionButton.IsEnabled = true;
            }
        }

        private async void RefreshAlbumsButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadAlbumsAsync();
        }

        private async Task LoadAlbumsAsync()
        {
            try
            {
                AddStatus("Loading albums...");
                RefreshAlbumsButton.IsEnabled = false;

                var serverUrl = ServerUrlTextBox.Text.Trim();
                var apiKey = ApiKeyPasswordBox.Password.Trim();

                if (string.IsNullOrEmpty(serverUrl) || string.IsNullOrEmpty(apiKey))
                {
                    AddStatus("Error: Configure server URL and API key first");
                    return;
                }

                _immichApi.Configure(serverUrl, apiKey);
                var albums = await _immichApi.GetAlbumsAsync();

                AlbumComboBox.ItemsSource = albums;
                
                if (albums.Count > 0)
                {
                    AddStatus($"✓ Loaded {albums.Count} albums");
                    
                    // Try to select previously saved album
                    if (!string.IsNullOrEmpty(_settings.AlbumId))
                    {
                        var savedAlbum = albums.FirstOrDefault(a => a.Id == _settings.AlbumId);
                        if (savedAlbum != null)
                        {
                            AlbumComboBox.SelectedItem = savedAlbum;
                        }
                    }
                }
                else
                {
                    AddStatus("No albums found");
                }
            }
            catch (Exception ex)
            {
                AddStatus($"Error loading albums: {ex.Message}");
            }
            finally
            {
                RefreshAlbumsButton.IsEnabled = true;
            }
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                bool useAllPhotos = UseAllPhotosCheckBox.IsChecked ?? false;
                
                if (!useAllPhotos && AlbumComboBox.SelectedValue == null)
                {
                    AddStatus("Error: Please select an album or enable 'Use all photos'");
                    return;
                }

                SaveSettings();

                StartButton.IsEnabled = false;
                StopButton.IsEnabled = true;
                
                // Disable configuration controls
                ServerUrlTextBox.IsEnabled = false;
                ApiKeyPasswordBox.IsEnabled = false;
                AlbumComboBox.IsEnabled = false;
                IntervalTextBox.IsEnabled = false;
                IntervalUnitComboBox.IsEnabled = false;
                UseAllPhotosCheckBox.IsEnabled = false;
                TestConnectionButton.IsEnabled = false;
                RefreshAlbumsButton.IsEnabled = false;

                _settings.IsRunning = true;
                _configService.SaveSettings(_settings);

                await _rotationService.StartAsync(_settings);
            }
            catch (Exception ex)
            {
                AddStatus($"Error starting slideshow: {ex.Message}");
                StopButton_Click(sender, e);
            }
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            _rotationService.Stop();
            
            StartButton.IsEnabled = true;
            StopButton.IsEnabled = false;
            
            // Re-enable configuration controls
            ServerUrlTextBox.IsEnabled = true;
            ApiKeyPasswordBox.IsEnabled = true;
            AlbumComboBox.IsEnabled = true;
            IntervalTextBox.IsEnabled = true;
            IntervalUnitComboBox.IsEnabled = true;
            UseAllPhotosCheckBox.IsEnabled = true;
            TestConnectionButton.IsEnabled = true;
            RefreshAlbumsButton.IsEnabled = true;

            UpdateAlbumControlsState();

            _settings.IsRunning = false;
            _configService.SaveSettings(_settings);
        }

        private void OnStatusChanged(object? sender, string status)
        {
            Dispatcher.Invoke(() => AddStatus(status));
        }

        private void OnCacheChanged(object? sender, EventArgs e)
        {
            Dispatcher.Invoke(() => UpdateCacheInfo());
        }

        private void AddStatus(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            var currentText = StatusTextBlock.Text;
            
            if (currentText == "Ready. Configure settings above.")
            {
                StatusTextBlock.Text = $"[{timestamp}] {message}";
            }
            else
            {
                StatusTextBlock.Text = $"{currentText}\n[{timestamp}] {message}";
            }
        }

        private void UseAllPhotosCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            UpdateAlbumControlsState();
        }

        private void UpdateAlbumControlsState()
        {
            bool useAllPhotos = UseAllPhotosCheckBox.IsChecked ?? false;
            AlbumComboBox.IsEnabled = !useAllPhotos && StartButton.IsEnabled;
            RefreshAlbumsButton.IsEnabled = !useAllPhotos && StartButton.IsEnabled;
        }

        private void StartupCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            try
            {
                if (StartupCheckBox.IsChecked == true)
                {
                    _startupService.EnableStartup();
                    AddStatus("Startup enabled: Melanchrome will launch when Windows starts");
                }
                else
                {
                    _startupService.DisableStartup();
                    AddStatus("Startup disabled");
                }
            }
            catch (Exception ex)
            {
                AddStatus($"Error changing startup setting: {ex.Message}");
                // Revert checkbox state
                StartupCheckBox.IsChecked = _startupService.IsStartupEnabled();
            }
        }

        private void UpdateCacheInfo()
        {
            var count = _cacheService.GetCachedImageCount();
            var size = _cacheService.GetCacheSize();
            var sizeMB = size / (1024.0 * 1024.0);
            CacheInfoTextBlock.Text = $"Cache: {count} images, {sizeMB:F2} MB";
        }

        private void ClearCacheButton_Click(object sender, RoutedEventArgs e)
        {
            var result = System.Windows.MessageBox.Show(
                "This will delete all cached wallpaper images. They will be re-downloaded when needed.\n\nAre you sure?",
                "Clear Cache",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _cacheService.ClearCache();
                UpdateCacheInfo();
                AddStatus("Cache cleared successfully");
            }
        }

        private async void PreCacheButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate that we have assets to cache
                var serverUrl = ServerUrlTextBox.Text.Trim();
                var apiKey = ApiKeyPasswordBox.Password.Trim();
                bool useAllPhotos = UseAllPhotosCheckBox.IsChecked ?? false;

                if (string.IsNullOrEmpty(serverUrl) || string.IsNullOrEmpty(apiKey))
                {
                    AddStatus("Error: Configure server URL and API key first");
                    return;
                }

                if (!useAllPhotos && AlbumComboBox.SelectedValue == null)
                {
                    AddStatus("Error: Select an album or enable 'Use all photos'");
                    return;
                }

                // Disable buttons during caching
                PreCacheButton.IsEnabled = false;
                ClearCacheButton.IsEnabled = false;
                StartButton.IsEnabled = false;

                AddStatus("Starting pre-cache process...");
                CacheProgressTextBlock.Visibility = Visibility.Visible;

                // Configure API
                _immichApi.Configure(serverUrl, apiKey);

                // Load assets
                List<Models.ImmichAsset> assets;
                if (useAllPhotos)
                {
                    AddStatus("Loading all photos from all albums...");
                    var allAssets = await _immichApi.GetAllAssetsAsync();
                    assets = allAssets.Where(a => a.Type.Equals("IMAGE", StringComparison.OrdinalIgnoreCase)).ToList();
                }
                else
                {
                    var albumId = AlbumComboBox.SelectedValue.ToString() ?? string.Empty;
                    var album = await _immichApi.GetAlbumDetailsAsync(albumId);
                    if (album == null || album.Assets.Count == 0)
                    {
                        AddStatus("Error: Album not found or has no assets");
                        return;
                    }
                    assets = album.Assets.Where(a => a.Type.Equals("IMAGE", StringComparison.OrdinalIgnoreCase)).ToList();
                }

                if (assets.Count == 0)
                {
                    AddStatus("Error: No images found");
                    return;
                }

                AddStatus($"Pre-caching {assets.Count} images...");

                // Cache all images
                int cached = 0;
                int skipped = 0;
                int total = assets.Count;

                foreach (var asset in assets)
                {
                    try
                    {
                        if (_cacheService.IsCached(asset.Id))
                        {
                            skipped++;
                        }
                        else
                        {
                            var imageData = await _immichApi.GetAssetDataAsync(asset.Id);
                            _cacheService.CacheImage(asset.Id, imageData);
                            cached++;
                            
                            // Update progress
                            var progress = cached + skipped;
                            CacheProgressTextBlock.Text = $"Progress: {progress}/{total} ({(progress * 100 / total)}%)";
                            UpdateCacheInfo();
                        }
                    }
                    catch (Exception ex)
                    {
                        AddStatus($"Failed to cache image: {ex.Message}");
                    }
                }

                CacheProgressTextBlock.Visibility = Visibility.Collapsed;
                AddStatus($"Pre-caching complete: {cached} downloaded, {skipped} already cached");
                UpdateCacheInfo();
            }
            catch (Exception ex)
            {
                AddStatus($"Pre-cache error: {ex.Message}");
                CacheProgressTextBlock.Visibility = Visibility.Collapsed;
            }
            finally
            {
                PreCacheButton.IsEnabled = true;
                ClearCacheButton.IsEnabled = true;
                StartButton.IsEnabled = true;
            }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // Minimize to system tray instead of closing
            e.Cancel = true;
            Hide();
            
            if (_notifyIcon != null && !_notifyIcon.Visible)
            {
                _notifyIcon.Visible = true;
                _notifyIcon.ShowBalloonTip(2000, "Melanchrome", 
                    "Application minimized to system tray. Double-click the icon to restore.", 
                    ToolTipIcon.Info);
            }
        }

        protected override void OnStateChanged(EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                Hide();
            }
            
            base.OnStateChanged(e);
        }
    }
}
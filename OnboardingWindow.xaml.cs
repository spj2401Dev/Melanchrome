using System.Windows;
using Melanchrome.Services;
using MessageBox = System.Windows.MessageBox;

namespace Melanchrome
{
    public partial class OnboardingWindow : Window
    {
        private readonly StartupService _startupService;

        public bool StartMinimized { get; private set; }

        public OnboardingWindow()
        {
            InitializeComponent();
            _startupService = new StartupService();
            
            // Load current startup setting
            StartupCheckBox.IsChecked = _startupService.IsStartupEnabled();
        }

        private void GetStartedButton_Click(object sender, RoutedEventArgs e)
        {
            // Apply startup setting
            if (StartupCheckBox.IsChecked == true)
            {
                try
                {
                    _startupService.EnableStartup();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Could not enable startup: {ex.Message}", "Warning", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                try
                {
                    _startupService.DisableStartup();
                }
                catch
                {
                    // Ignore errors when disabling
                }
            }

            // Save preference
            StartMinimized = StartMinimizedCheckBox.IsChecked == true;

            // Save "don't show again" preference
            if (DontShowAgainCheckBox.IsChecked == true)
            {
                var configService = new ConfigService();
                var settings = configService.LoadSettings();
                settings.ShowOnboarding = false;
                configService.SaveSettings(settings);
            }

            DialogResult = true;
            Close();
        }
    }
}

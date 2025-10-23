namespace Melanchrome.Models
{
    public class AppSettings
    {
        public string ServerUrl { get; set; } = string.Empty;
        public string ApiKey { get; set; } = string.Empty;
        public string AlbumId { get; set; } = string.Empty;
        public bool UseAllPhotos { get; set; } = false;
        public int IntervalSeconds { get; set; } = 300; // 5 minutes default
        public bool IsRunning { get; set; } = false;
        public string? OriginalWallpaperPath { get; set; }
        public bool ShowOnboarding { get; set; } = true; // Show onboarding by default
        public bool StartMinimized { get; set; } = false;
    }
}

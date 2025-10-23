using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Melanchrome.Services
{
    public class WallpaperService
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SystemParametersInfo(int uAction, int uParam, StringBuilder lpvParam, int fuWinIni);

        private const int SPI_SETDESKWALLPAPER = 20; // probably sketchy
        private const int SPI_GETDESKWALLPAPER = 73;
        private const int SPIF_UPDATEINIFILE = 0x01;
        private const int SPIF_SENDWININICHANGE = 0x02;

        private readonly ConfigService configService;

        public WallpaperService(ConfigService configService)
        {
            this.configService = configService;
        }

        public string? GetCurrentWallpaper()
        {
            try
            {
                StringBuilder wallpaperPath = new StringBuilder(200);
                SystemParametersInfo(SPI_GETDESKWALLPAPER, wallpaperPath.Capacity, wallpaperPath, 0);
                return wallpaperPath.ToString();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting current wallpaper: {ex.Message}");
                return null;
            }
        }

        public void SaveOriginalWallpaper()
        {
            var currentWallpaper = GetCurrentWallpaper();
            if (!string.IsNullOrEmpty(currentWallpaper) && File.Exists(currentWallpaper))
            {
                var backupFolder = configService.GetImageCacheFolder();
                var backupPath = Path.Combine(backupFolder, "original_wallpaper_backup.jpg");

                File.Copy(currentWallpaper, backupPath, true);

                var settings = configService.LoadSettings();
                settings.OriginalWallpaperPath = backupPath;
                configService.SaveSettings(settings);

                System.Diagnostics.Debug.WriteLine($"Original wallpaper backed up to: {backupPath}");
            }
        }

        public void RestoreOriginalWallpaper()
        {
            var settings = configService.LoadSettings();
            if (!string.IsNullOrEmpty(settings.OriginalWallpaperPath) && File.Exists(settings.OriginalWallpaperPath))
            {
                SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, settings.OriginalWallpaperPath, SPIF_UPDATEINIFILE | SPIF_SENDWININICHANGE);
                System.Diagnostics.Debug.WriteLine($"Original wallpaper restored from: {settings.OriginalWallpaperPath}");
            }
        }

        public void SetWallpaper(byte[] imageData, string assetId)
        {
            var cacheFolder = configService.GetImageCacheFolder();
            var imagePath = Path.Combine(cacheFolder, $"{assetId}.jpg");

            File.WriteAllBytes(imagePath, imageData);

            SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, imagePath, SPIF_UPDATEINIFILE | SPIF_SENDWININICHANGE);
        }

        public void SetWallpaperFromPath(string imagePath)
        {
            try
            {
                if (!File.Exists(imagePath))
                {
                    throw new FileNotFoundException("Image file not found", imagePath);
                }

                SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, imagePath, SPIF_UPDATEINIFILE | SPIF_SENDWININICHANGE);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error setting wallpaper from path: {ex.Message}");
                throw;
            }
        }
    }
}

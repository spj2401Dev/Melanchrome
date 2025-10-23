using Melanchrome.Models;
using System.Windows.Threading;

namespace Melanchrome.Services
{
    public class WallpaperRotationService(
        ImmichApiProxy immichApi,
        WallpaperService wallpaperService,
        ConfigService configService)
    {
        private readonly ImageCacheService cacheService = new ImageCacheService(configService);
        private DispatcherTimer? timer;
        private List<ImmichAsset> assets = new();
        private Random random = new();

        public event EventHandler<string>? StatusChanged;
        public event EventHandler? CacheChanged;

        public async Task StartAsync(AppSettings settings)
        {
            try
            {
                immichApi.Configure(settings.ServerUrl, settings.ApiKey);

                wallpaperService.SaveOriginalWallpaper();
                OnStatusChanged("Original wallpaper saved");

                if (settings.UseAllPhotos)
                {
                    OnStatusChanged("Loading all photos from all albums...");
                    var allAssets = await immichApi.GetAllAssetsAsync();
                    assets = allAssets.Where(a => a.Type.Equals("IMAGE", StringComparison.OrdinalIgnoreCase)).ToList();
                    OnStatusChanged($"Loaded {assets.Count} images from all albums");
                }
                else
                {
                    if (string.IsNullOrEmpty(settings.AlbumId))
                    {
                        OnStatusChanged("Error: No album selected");
                        return;
                    }

                    var album = await immichApi.GetAlbumDetailsAsync(settings.AlbumId);
                    if (album == null || album.Assets.Count == 0)
                    {
                        OnStatusChanged("Album not found or has no assets");
                        return;
                    }

                    assets = album.Assets.Where(a => a.Type.Equals("IMAGE", StringComparison.OrdinalIgnoreCase)).ToList();
                    OnStatusChanged($"Loaded {assets.Count} images from album '{album.AlbumName}'");
                }
                
                if (assets.Count == 0)
                {
                    OnStatusChanged("No images found");
                    return;
                }

                var cachedCount = assets.Count(a => cacheService.IsCached(a.Id));
                OnStatusChanged($"Cache status: {cachedCount}/{assets.Count} images cached");

                await ChangeWallpaperAsync();

                timer = new DispatcherTimer();
                timer.Interval = TimeSpan.FromSeconds(settings.IntervalSeconds);
                timer.Tick += async (s, e) => await ChangeWallpaperAsync();
                timer.Start();

                var intervalText = settings.IntervalSeconds < 60 
                    ? $"{settings.IntervalSeconds} seconds" 
                    : $"{settings.IntervalSeconds / 60} minutes";
                OnStatusChanged($"Slideshow started - changing every {intervalText}");
            }
            catch (Exception ex)
            {
                OnStatusChanged($"Error starting slideshow: {ex.Message}");
                throw;
            }
        }

        public void Stop()
        {
            timer?.Stop();
            timer = null;
            
            wallpaperService.RestoreOriginalWallpaper();
            OnStatusChanged("Slideshow stopped - original wallpaper restored");
        }

        private async Task ChangeWallpaperAsync()
        {
            if (assets.Count == 0) return;

            try
            {
                var asset = assets[random.Next(assets.Count)];
                
                if (cacheService.IsCached(asset.Id))
                {
                    var cachedPath = cacheService.GetCachePath(asset.Id);
                    wallpaperService.SetWallpaperFromPath(cachedPath);
                    OnStatusChanged($"Wallpaper changed (cached) at {DateTime.Now:HH:mm:ss}");
                }
                else
                {
                    var imageData = await immichApi.GetAssetDataAsync(asset.Id);
                    cacheService.CacheImage(asset.Id, imageData);
                    
                    var cachedPath = cacheService.GetCachePath(asset.Id);
                    wallpaperService.SetWallpaperFromPath(cachedPath);
                    OnStatusChanged($"Wallpaper changed (downloaded) at {DateTime.Now:HH:mm:ss}");
                    
                    OnCacheChanged();
                }
            }
            catch (Exception ex)
            {
                OnStatusChanged($"Error changing wallpaper: {ex.Message}");
            }
        }

        private void OnStatusChanged(string status)
        {
            StatusChanged?.Invoke(this, status);
        }

        private void OnCacheChanged()
        {
            CacheChanged?.Invoke(this, EventArgs.Empty);
        }
    }

}

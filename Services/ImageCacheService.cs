using System.IO;

namespace Melanchrome.Services
{
    public class ImageCacheService(ConfigService _configService)
    {
        private string cacheFolder => _configService.GetImageCacheFolder();

        public bool IsCached(string assetId)
        {
            var imagePath = GetCachePath(assetId);
            return File.Exists(imagePath);
        }

        public string GetCachePath(string assetId)
        {
            return Path.Combine(cacheFolder, $"{assetId}.jpg");
        }

        public void CacheImage(string assetId, byte[] imageData)
        {

            var imagePath = GetCachePath(assetId);
            File.WriteAllBytes(imagePath, imageData);

        }

        public byte[]? GetCachedImage(string assetId)
        {
            var imagePath = GetCachePath(assetId);
            if (File.Exists(imagePath))
            {
                return File.ReadAllBytes(imagePath);
            }
            return null;
        }

        public void ClearCache()
        {
            var files = Directory.GetFiles(cacheFolder, "*.jpg");
            foreach (var file in files)
            {
                if (!file.EndsWith("original_wallpaper_backup.jpg"))
                {
                    File.Delete(file);
                }
            }
        }

        public long GetCacheSize()
        {
            try
            {
                var files = Directory.GetFiles(cacheFolder, "*.jpg");
                return files.Sum(file => new FileInfo(file).Length);
            }
            catch
            {
                return 0;
            }
        }

        public int GetCachedImageCount()
        {
            try
            {
                var files = Directory.GetFiles(cacheFolder, "*.jpg");
                return files.Count();
            }
            catch
            {
                return 0;
            }
        }
    }
}

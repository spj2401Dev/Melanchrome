using System.IO;
using System.Text.Json;

namespace Melanchrome.Services
{
    public class ConfigService
    {
        private readonly string configPath;
        private readonly string appDataFolder;

        public ConfigService()
        {
            appDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Melanchrome"
            );

            if (!Directory.Exists(appDataFolder))
            {
                Directory.CreateDirectory(appDataFolder);
            }

            configPath = Path.Combine(appDataFolder, "config.json");
        }

        public Models.AppSettings LoadSettings()
        {

            if (File.Exists(configPath))
            {
                var json = File.ReadAllText(configPath);
                return JsonSerializer.Deserialize<Models.AppSettings>(json) ?? new Models.AppSettings();
            }

            return new Models.AppSettings();
        }

        public void SaveSettings(Models.AppSettings settings)
        {
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(configPath, json);
        }

        public string GetImageCacheFolder()
        {
            var cacheFolder = Path.Combine(appDataFolder, "Cache");
            if (!Directory.Exists(cacheFolder))
            {
                Directory.CreateDirectory(cacheFolder);
            }
            return cacheFolder;
        }
    }
}

using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Melanchrome.Services
{
    public class ImmichApiProxy(HttpClient httpClient)
    {
        private string serverUrl = string.Empty;
        private string apiKey = string.Empty;

        public ImmichApiProxy() : this(new HttpClient { Timeout = TimeSpan.FromSeconds(30) })
        {
        }

        public void Configure(string serverUrl, string apiKey)
        {
            this.serverUrl = serverUrl.TrimEnd('/');
            this.apiKey = apiKey;
            httpClient.DefaultRequestHeaders.Clear();
            httpClient.DefaultRequestHeaders.Add("x-api-key", this.apiKey);
            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public async Task<List<Models.ImmichAlbum>> GetAlbumsAsync()
        {
            try
            {
                var response = await httpClient.GetAsync($"{serverUrl}/api/albums");

                var content = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"Albums Response Status: {response.StatusCode}");
                System.Diagnostics.Debug.WriteLine($"Albums Response: {content}");

                response.EnsureSuccessStatusCode();

                return JsonSerializer.Deserialize<List<Models.ImmichAlbum>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? [];
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"HTTP Error fetching albums: {ex.Message}");
                throw new Exception($"Failed to fetch albums: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error fetching albums: {ex.Message}");
                throw;
            }
        }

        public async Task<Models.ImmichAlbumDetails?> GetAlbumDetailsAsync(string albumId)
        {
            try
            {
                var response = await httpClient.GetAsync($"{serverUrl}/api/albums/{albumId}");

                var content = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"Album Details Response Status: {response.StatusCode}");
                System.Diagnostics.Debug.WriteLine($"Album Details Response: {content}");

                response.EnsureSuccessStatusCode();

                return JsonSerializer.Deserialize<Models.ImmichAlbumDetails>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"HTTP Error fetching album details: {ex.Message}");
                throw new Exception($"Failed to fetch album details: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error fetching album details: {ex.Message}");
                throw;
            }
        }

        public async Task<byte[]> GetAssetDataAsync(string assetId)
        {
            try
            {
                var response = await httpClient.GetAsync($"{serverUrl}/api/assets/{assetId}/thumbnail?size=preview");

                if (!response.IsSuccessStatusCode)
                {
                    response = await httpClient.GetAsync($"{serverUrl}/api/assets/{assetId}/original");
                }

                response.EnsureSuccessStatusCode();

                return await response.Content.ReadAsByteArrayAsync();
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"HTTP Error fetching asset data: {ex.Message}");
                throw new Exception($"Failed to fetch image: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error fetching asset data: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                var response = await httpClient.GetAsync($"{serverUrl}/api/server/version");

                var content = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"Connection Test Status: {response.StatusCode}");
                System.Diagnostics.Debug.WriteLine($"Connection Test Response: {content}");

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Connection test failed: {ex.Message}");
                return false;
            }
        }

        public async Task<string> GetServerInfoAsync()
        {
            try
            {
                var response = await httpClient.GetAsync($"{serverUrl}/api/server-info/version");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsStringAsync();
                }
                return string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public async Task<List<Models.ImmichAsset>> GetAllAssetsAsync()
        {
            try
            {
                var response = await httpClient.GetAsync($"{serverUrl}/api/timeline/buckets");

                if (!response.IsSuccessStatusCode)
                {
                    return await GetAllAssetsFromAlbumsAsync();
                }

                var content = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"Timeline Response: {content}");

                return await GetAllAssetsFromAlbumsAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error fetching all assets: {ex.Message}");
                throw new Exception($"Failed to fetch all photos: {ex.Message}", ex);
            }
        }

        private async Task<List<Models.ImmichAsset>> GetAllAssetsFromAlbumsAsync()
        {
            var allAssets = new List<Models.ImmichAsset>();
            var albums = await GetAlbumsAsync();

            foreach (var album in albums)
            {
                try
                {
                    var albumDetails = await GetAlbumDetailsAsync(album.Id);
                    if (albumDetails?.Assets != null)
                    {
                        allAssets.AddRange(albumDetails.Assets);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error fetching album {album.AlbumName}: {ex.Message}");
                }
            }

            return allAssets.GroupBy(a => a.Id).Select(g => g.First()).ToList();
        }
    }
}

namespace Melanchrome.Models
{
    public class ImmichAlbum
    {
        public string Id { get; set; } = string.Empty;
        public string AlbumName { get; set; } = string.Empty;
        public int AssetCount { get; set; }
    }

    public class ImmichAsset
    {
        public string Id { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string OriginalPath { get; set; } = string.Empty;
    }

    public class ImmichAlbumDetails
    {
        public string Id { get; set; } = string.Empty;
        public string AlbumName { get; set; } = string.Empty;
        public List<ImmichAsset> Assets { get; set; } = new();
    }
}

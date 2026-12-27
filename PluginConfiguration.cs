using MediaBrowser.Model.Plugins;

namespace JellyfinArchiveStrm;

public class PluginConfiguration : BasePluginConfiguration
{
    public string OutputRoot { get; set; } = "/media/strm";
    public bool EnableMovies { get; set; } = true;
    public bool EnableTv { get; set; } = true;
    public bool EnableMusic { get; set; } = true;
    public int MaxItemsPerType { get; set; } = 100;
    public bool OverwriteExisting { get; set; } = false;
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JellyfinArchiveStrm.Services;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace JellyfinArchiveStrm.Tasks;

public class ArchiveSyncTask : IScheduledTask
{
    private readonly ArchiveOrgClient _archive;
    private readonly Plugin _plugin;
    private readonly ILogger<ArchiveSyncTask> _logger;

    public ArchiveSyncTask(ArchiveOrgClient archive, Plugin plugin, ILogger<ArchiveSyncTask> logger)
    {
        _archive = archive;
        _plugin = plugin;
        _logger = logger;
    }

    public string Name => "Sync archive.org STRM library";
    public string Key => "ArchiveOrgStrmSync";
    public string Description => "Searches archive.org and writes STRM files for movies, TV and music.";
    public string Category => "Library";

    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken ct)
    {
        var cfg = _plugin.Configuration;
        if (string.IsNullOrWhiteSpace(cfg.OutputRoot))
            throw new InvalidOperationException("Output folder must be configured.");

        var jobs = new List<Func<Task<int>>>();
        if (cfg.EnableMovies) jobs.Add(() => SyncMovies(cfg, ct));
        if (cfg.EnableTv) jobs.Add(() => SyncTv(cfg, ct));
        if (cfg.EnableMusic) jobs.Add(() => SyncMusic(cfg, ct));

        var written = 0;
        for (var i = 0; i < jobs.Count; i++)
        {
            written += await jobs[i]();
            progress.Report((i + 1) * 100.0 / jobs.Count);
        }

        _logger.LogInformation("Archive.org sync completed: {Count} STRM files written.", written);
    }

    private async Task<int> SyncMovies(PluginConfiguration cfg, CancellationToken ct)
    {
        var items = await _archive.SearchAsync(
            "mediatype:movies AND -collection:tv", cfg.MaxItemsPerType, ct);
        var written = 0;

        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            var files = await _archive.GetFilesAsync(item.Identifier, ct);
            var video = files.Where(f => StrmWriter.IsVideo(f.Format)).OrderByDescending(f => f.Size).FirstOrDefault();
            if (video is null) continue;

            StrmWriter.WriteMovie(cfg.OutputRoot, item.Title, item.Year,
                ArchiveOrgClient.DownloadUrl(item.Identifier, video.Name), cfg.OverwriteExisting);
            written++;
        }
        return written;
    }

    private async Task<int> SyncTv(PluginConfiguration cfg, CancellationToken ct)
    {
        var items = await _archive.SearchAsync(
            "mediatype:movies AND collection:tv", cfg.MaxItemsPerType, ct);
        var written = 0;

        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            var files = await _archive.GetFilesAsync(item.Identifier, ct);
            foreach (var video in files.Where(f => StrmWriter.IsVideo(f.Format)))
            {
                var path = StrmWriter.WriteEpisode(cfg.OutputRoot, item.Title, video.Name,
                    ArchiveOrgClient.DownloadUrl(item.Identifier, video.Name), cfg.OverwriteExisting);
                if (path != null) written++;
            }
        }
        return written;
    }

    private async Task<int> SyncMusic(PluginConfiguration cfg, CancellationToken ct)
    {
        var items = await _archive.SearchAsync("mediatype:audio", cfg.MaxItemsPerType, ct);
        var written = 0;

        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            var files = await _archive.GetFilesAsync(item.Identifier, ct);
            var artist = "Internet Archive";
            var album = item.Title;

            foreach (var audio in files.Where(f => StrmWriter.IsAudio(f.Format)))
            {
                var track = System.IO.Path.GetFileNameWithoutExtension(audio.Name);
                StrmWriter.WriteSong(cfg.OutputRoot, artist, album, track,
                    ArchiveOrgClient.DownloadUrl(item.Identifier, audio.Name), cfg.OverwriteExisting);
                written++;
            }
        }
        return written;
    }

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() => new[]
    {
        new TaskTriggerInfo
        {
            Type = TaskTriggerType.DailyTrigger,
            TimeOfDayTicks = TimeSpan.FromHours(3).Ticks
        }
    };
}

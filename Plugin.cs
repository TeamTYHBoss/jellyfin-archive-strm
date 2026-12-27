using System;
using System.Collections.Generic;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;
using Microsoft.Extensions.DependencyInjection;

namespace JellyfinArchiveStrm;

public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public static readonly Guid PluginId = new("c4d8e2a1-7b3f-4a6c-9e5d-1f0b8a2c6d7e");

    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer) { }

    public override string Name => "Archive.org STRM";
    public override Guid Id => PluginId;
    public override string Description => "Adds movies, TV episodes and music from archive.org as STRM items.";

    public IEnumerable<PluginPageInfo> GetPages() => new[]
    {
        new PluginPageInfo
        {
            Name = "archivestrm",
            EmbeddedResourcePath = $"{GetType().Namespace}.Configuration.configPage.html"
        }
    };
}

public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<Services.ArchiveOrgClient>();
        services.AddSingleton<Tasks.ArchiveSyncTask>();
        services.AddSingleton<MediaBrowser.Model.Tasks.IScheduledTask>(
            sp => sp.GetRequiredService<Tasks.ArchiveSyncTask>());
    }
}

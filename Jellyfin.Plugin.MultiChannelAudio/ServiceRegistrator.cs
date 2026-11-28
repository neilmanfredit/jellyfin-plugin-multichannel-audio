using Jellyfin.Plugin.MultiChannelAudio.Audio;
using Jellyfin.Plugin.MultiChannelAudio.Providers;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.MultiChannelAudio;

public sealed class ServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<FfmpegTranscoder>();
        serviceCollection.AddSingleton<MultiChannelAudioSourceProvider>();
        serviceCollection.AddSingleton<IMediaSourceProvider>(sp =>
            sp.GetRequiredService<MultiChannelAudioSourceProvider>());
    }
}

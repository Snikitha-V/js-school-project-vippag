using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using backend.Hubs;
using backend.Services;

namespace desktop;

public static class WebViewInitializer
{
    public static async Task<IHost> StartBackendAsync(int port)
    {
        var builder = Host.CreateDefaultBuilder()
            .ConfigureLogging(l => l.ClearProviders())
            .ConfigureWebHostDefaults(webHost =>
            {
                webHost.UseUrls($"http://127.0.0.1:{port}");
                webHost.ConfigureServices(services =>
                {
                    services.AddSignalR();
                    services.AddControllers();
                    services.AddEndpointsApiExplorer();
                    services.AddSwaggerGen();
                    services.AddSingleton<TagSimulationService>();
                    services.AddSingleton<AlarmEngine>();
                    services.AddSingleton<HistoryStore>();
                    services.AddHostedService<SimulationHostedService>();
                    services.AddSingleton<MtpDocumentationService>();
                });
                webHost.Configure(app =>
                {
                    app.UseSwagger();
                    app.UseSwaggerUI();
                    app.UseDefaultFiles();
                    app.UseStaticFiles();
                    app.MapControllers();
                    app.MapHub<TagsHub>("/hubs/tags");
                });
            });

        var host = builder.Build();
        await host.StartAsync();
        return host;
    }
}

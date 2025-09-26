using System.Net;
using System.Net.Sockets;
using System.Windows;
using Microsoft.Extensions.Hosting;

namespace desktop;

public partial class App : Application
{
    private IHost? _backend;
    internal int Port { get; private set; }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Port = GetFreeTcpPort();
        _backend = await WebViewInitializer.StartBackendAsync(Port);
        this.Exit += async (_, __) =>
        {
            if (_backend != null)
            {
                await _backend.StopAsync();
                _backend.Dispose();
            }
        };
    }

    private static int GetFreeTcpPort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var p = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return p;
    }
}

using System;
using System.Windows;

namespace desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        var app = (App)Application.Current;
        var url = new Uri($"http://127.0.0.1:{app.Port}/");
        await Web.EnsureCoreWebView2Async();
        Web.Source = url;
    }
}

using System.Windows;
using Velopack;

namespace Komoo.App;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        VelopackApp.Build().Run(); // must run first: handles install/update hooks

        // One instance only: two copies would fight over the data folder.
        using var mutex = new Mutex(true, "KOMOO.SingleInstance", out var first);
        if (!first) return;

        var app = new Application();
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/KOMOO;component/Theme.xaml"),
        });
        app.Run(new MainWindow());
    }
}

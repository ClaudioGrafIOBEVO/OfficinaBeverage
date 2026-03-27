using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Officina.WPF.Services;
using Officina.WPF.ViewModels;
using Officina.WPF.Views;
using WpfApp = System.Windows.Application;

namespace Officina.WPF;

public partial class App : WpfApp
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var collection = new ServiceCollection();
        ConfigureServices(collection);
        Services = collection.BuildServiceProvider();
        var login = Services.GetRequiredService<LoginWindow>();
        login.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddHttpClient<ApiClient>(c =>
        {
            c.BaseAddress = new Uri("https://localhost:7001/");
            c.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddTransient<LoginViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<OrdiniViewModel>();
        services.AddTransient<ImpiantiViewModel>();
        services.AddTransient<MagazzinoViewModel>();
        services.AddTransient<CollaudoViewModel>();
        services.AddTransient<LoginWindow>();
        services.AddTransient<MainWindow>();
    }

    public static T GetService<T>() where T : notnull =>
        Services.GetRequiredService<T>();
}

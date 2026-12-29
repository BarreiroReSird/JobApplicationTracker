using JobTracker.Application.Interfaces;
using JobTracker.Application.Services;
using JobTracker.Infrastructure.Data;
using JobTracker.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace JobTracker.Desktop;

public partial class App : System.Windows.Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    public App()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            ErrorLog.Write(e.ExceptionObject?.ToString() ?? "Unknown error");

        DispatcherUnhandledException += (_, e) =>
        {
            ErrorLog.Write(e.Exception.ToString());
            e.Handled = true;
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            ErrorLog.Write(e.Exception.ToString());
            e.SetObserved();
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        SplashWindow? splash = null;

        try
        {
            var serviceCollection = new ServiceCollection();

            // Use Transient to avoid Scoped dependency errors in a desktop app
            serviceCollection.AddDbContext<AppDbContext>(options =>
                options.UseSqlite($"Data Source={AppPaths.DataFile("jobtracker.db")}"), ServiceLifetime.Transient);

            serviceCollection.AddTransient<IJobApplicationRepository, JobApplicationRepository>();
            serviceCollection.AddTransient<JobApplicationService>();
            serviceCollection.AddTransient<MainWindow>();

            ServiceProvider = serviceCollection.BuildServiceProvider();

            ThemePalette.Apply(AppSettings.Load().ColorPalette);

            splash = new SplashWindow();
            splash.Show();

            // Keep a copy of the database before any schema upgrade runs.
            DatabaseBackup.CopyFile(
                AppPaths.DataFile("jobtracker.db"),
                AppPaths.DataFile("backups"));

            // Ensure database is created and upgraded for existing files.
            using (var scope = ServiceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                dbContext.Database.EnsureCreated();
                DatabaseSchema.EnsureCurrentColumns(dbContext);
                DatabaseSchema.EnsureCompanies(dbContext);
                DatabaseSchema.EnsureMergedTitle(dbContext);
                CompanyBackfill.Backfill(dbContext);
            }

            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
            splash.Close();

            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            splash?.Close();
            ErrorLog.Write(ex.ToString());
            MessageBox.Show($"Erro ao iniciar: {ex.Message}\nVer error.log para detalhes.", "Erro");
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        (ServiceProvider as IDisposable)?.Dispose();
        base.OnExit(e);
    }
}

using System;
using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MottoLaundry.Data;
using MottoLaundry.Repository;
using MottoLaundry.Services;

namespace MottoLaundry
{
    public partial class App : Application
    {
        public static IServiceProvider Services
        {
            get;
            private set;
        } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile(
                    "appsettings.json",
                    optional: false,
                    reloadOnChange: false)
                .Build();

            string connectionString =
                configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string was not found.");

            var services = new ServiceCollection();

            // DATABASE CONNECTION
            services.AddSingleton<IDatabaseConnection>(
                new DatabaseConnection(connectionString));

            // REPOSITORY
            services.AddTransient<
                IOrderRepository,
                OrderRepository>();

            // AUTHENTICATION SERVICE
            services.AddTransient<AuthenticationService>();

            // BUILD DEPENDENCY INJECTION CONTAINER
            Services = services.BuildServiceProvider();

            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (Services is IDisposable disposable)
            {
                disposable.Dispose();
            }

            base.OnExit(e);
        }
    }
}
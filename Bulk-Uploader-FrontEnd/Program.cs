using Bulk_Uploader_Electron.Utils;
using Serilog;

namespace Bulk_Uploader_Electron
{
    public class Program
    {
        private const string HostUrl = "http://localhost:8083";

        /// <summary>
        /// WinForms + WebView2 require STA. Do not use async Task Main — await can resume on MTA and break COM (RPC_E_CHANGED_MODE).
        /// </summary>
        [STAThread]
        public static void Main(string[] args)
        {
            AppPaths.EnsureDirectories();
            AppPaths.SetWorkingDirectoryToApplicationBase();
            AppPaths.MigrateLegacyDatabaseIfNeeded();

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.File(AppPaths.LogFilePath, rollingInterval: RollingInterval.Day)
                .CreateLogger();

            RegisterExceptionLogging();

            if (!SingleInstanceGuard.TryAcquire(out var instanceGuard, out var instanceMessage))
            {
                MessageBox.Show(instanceMessage, "Bulk File Manager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (instanceGuard!)
            {
                IHost? host = null;
                try
                {
                    host = CreateHostBuilder(args).Build();
                    Startup.SetApplicationServices(host.Services);
                    ApplicationBootstrap.Initialize(host.Services);

                    host.StartAsync().GetAwaiter().GetResult();

                    Application.SetHighDpiMode(HighDpiMode.SystemAware);
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new MainForm());
                }
                catch (Exception ex)
                {
                    Log.Fatal(ex, "Application failed to start");
                    AppendException(ex);
                    MessageBox.Show(
                        $"Bulk File Manager failed to start.\r\n\r\n{ex.Message}\r\n\r\nLog: {AppPaths.LogFilePath}",
                        "Bulk File Manager",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                finally
                {
                    if (host != null)
                    {
                        host.StopAsync().GetAwaiter().GetResult();
                        host.Dispose();
                    }

                    Log.CloseAndFlush();
                }
            }
        }

        private static void RegisterExceptionLogging()
        {
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    Log.Fatal(ex, "Unhandled exception");
                    AppendException(ex);
                }
            };

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                Log.Error(e.Exception, "Unobserved task exception");
                AppendException(e.Exception);
                e.SetObserved();
            };
        }

        private static void AppendException(Exception ex)
        {
            try
            {
                File.AppendAllText(AppPaths.ExceptionsLogPath, $"{DateTime.UtcNow:u}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
            }
            catch
            {
                // ignored
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .UseSerilog()
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                    webBuilder.UseUrls(HostUrl);
                });
    }
}
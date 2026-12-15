using Ac.Net.Authentication;
using Ac.Net.Authentication.Models;
using ApsSettings.Data;
using ApsSettings.Data.DataUtils;
using ApsSettings.Data.Models;
using Bulk_Uploader_Electron.ClientApp.src.Utilities;
using Bulk_Uploader_Electron.Jobs;
using Bulk_Uploader_Electron.Utils;
using PluginBase;
using Hangfire;
using Hangfire.MemoryStorage;
using mass_upload_via_s3_csharp;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Serilog;
using System.Reflection;

namespace Bulk_Uploader_Electron
{
    public class Startup
    {
        private static IServiceProvider? _applicationServices;

        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        internal static void SetApplicationServices(IServiceProvider services)
        {
            _applicationServices = services;
        }

        public static void OnTokenRefresh(ITokenManager manager, TokenData token)
        {
            var context = _applicationServices?.GetService(typeof(DataContext)) as DataContext;
            if (context == null)
            {
                return;
            }

            var refreshToken = SettingsUtiltities.GetSetting(context, "RefreshToken");
            if (token == null)
            {
                refreshToken.Value = "";
            }
            else
            {
                refreshToken.Value = token.refresh_token ?? "";
            }

            AppSettings.Instance.RefreshToken = refreshToken.Value;
            context.SaveChanges();
        }

        public void ConfigureServices(IServiceCollection services)
        {
            var assemblies = new List<Assembly>
            {
                typeof(MigrationPlugin.Plugin.MigrationPluginObj).Assembly,
                typeof(TestPlugin.Plugin.TestPluginObj).Assembly
            };

            services.AddControllersWithViews();
            services.AddMvc()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.Converters.Add(new StringEnumConverter());
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                });

            if (!AppPaths.SpaDistIsAvailable)
            {
                Log.Warning(
                    "SPA build not found at {SpaDist}. Run publish from the full output folder or rebuild ClientApp.",
                    AppPaths.SpaDistDirectory);
            }

            services.AddSpaStaticFiles(cfg => { cfg.RootPath = AppPaths.SpaDistDirectory; });

            services.AddDbContext<DataContext>(options => options.UseSqlite(AppPaths.SqliteConnectionString));

            foreach (var asm in assemblies)
            {
                PluginManager.Instance.RegisterAssembly(asm);
                services.AddControllers().PartManager.ApplicationParts.Add(new AssemblyPart(asm));
                BatchManager.Instance.RegisterAssembly(asm);
            }

            foreach (var plugin in PluginManager.Instance.Plugins)
            {
                plugin.ConfigureServices(services);
            }

            services.AddHangfire(config => config.UseMemoryStorage());

            services.AddHangfireServer(options =>
            {
                options.Queues = new[] { "process-file" };
                int workCount = 1;
                Int32.TryParse(AppSettings.Instance.FileWorkerCount, out workCount);
                options.WorkerCount = workCount;
            });

            services.AddHangfireServer(options =>
            {
                options.Queues = new[] { "process-folder", "process-local-folder", "build-autodesk-mirror" };
                int workCount = 1;
                Int32.TryParse(AppSettings.Instance.FolderWorkerCount, out workCount);
                options.WorkerCount = workCount;
            });

            services.AddHangfireServer(options =>
            {
                options.Queues = new[] { "create-local-mirror" };
                options.WorkerCount = 1;
            });

            services.AddHangfireServer(options =>
            {
                options.Queues = new[] { "create-cloud-folders" };
                options.WorkerCount = 1;
            });

            services.AddHangfireServer(options =>
            {
                options.Queues = new[] { "default" };
                options.WorkerCount = 10;
            });

            services.AddHangfireServer(options =>
            {
                options.Queues = new[] { "process-file-download" };
                options.WorkerCount = 10;
            });

            services.AddHangfireServer(options =>
            {
                options.Queues = new[] { "kill-finished" };
                options.WorkerCount = 1;
            });

            services.AddSingleton<ISettingsProvider>(sp => new Utils.SettingsProvider(sp));
        }

        public void Configure(IApplicationBuilder app, IHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseStaticFiles();
            app.UseSpaStaticFiles();

            app.UseRouting();

            app.UseHangfireDashboard();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHangfireDashboard();
            });

            app.UseSpa(spa => { spa.Options.SourcePath = AppPaths.SpaSourceDirectory; });

            try
            {
                var tempContext = app.ApplicationServices.GetService<DataContext>();
                if (tempContext != null)
                {
                    var reDownloadFiles = tempContext.BulkDownloadFiles
                        .Where(x => x.Status == DownloadFileStatus.Pending || x.Status == DownloadFileStatus.InProgress)
                        .Select(x => x.Id)
                        .ToList();
                    foreach (var fileId in reDownloadFiles)
                    {
                        BackgroundJob.Enqueue<DownloaderHangfireJobs>(y => y.ProcessFileDownload(fileId));
                    }

                    var reUploadFiles = tempContext.BulkUploadFiles
                        .Where(x => x.Status == JobFileStatus.Pending)
                        .Select(x => new { x.Id, x.BulkUploadId })
                        .ToList();
                    foreach (var fileId in reUploadFiles)
                    {
                        BackgroundJob.Enqueue<HangfireJobs>(y => y.ProcessFile(fileId.BulkUploadId, fileId.Id));
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to resume pending upload/download jobs");
            }

            foreach (var plugin in PluginManager.Instance.Plugins)
            {
                plugin.Configure(app, env, app.ApplicationServices);
            }
        }
    }
}
using Ac.Net.Authentication;
using Bulk_Uploader_Electron;
using ApsSettings.Data;
using ApsSettings.Data.DataUtils;
using mass_upload_via_s3_csharp;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Bulk_Uploader_Electron.Utils;

internal static class ApplicationBootstrap
{
    internal static void Initialize(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();
        db.Database.Migrate();

        AppSettings.BuildConfig();
        var clientId = SettingsUtiltities.GetSetting(db, "ClientId");
        var clientSecret = SettingsUtiltities.GetSetting(db, "ClientSecret");
        var refreshToken = SettingsUtiltities.GetSetting(db, "RefreshToken");

        AppSettings.Instance.ClientId = clientId.Value;
        AppSettings.Instance.ClientSecret = clientSecret.Value;
        AppSettings.Instance.RefreshToken = refreshToken.Value;

        ThreeLeggedTokenManager.InitializeInstance(AppSettings.Instance, Startup.OnTokenRefresh);
        APSSettings.SetFlurSettings(true, true, true);

        Log.Information(
            "Bootstrap complete. Database: {DatabasePath}, SPA dist: {SpaDist}, SPA available: {SpaOk}",
            AppPaths.DatabasePath,
            AppPaths.SpaDistDirectory,
            AppPaths.SpaDistIsAvailable);
    }
}
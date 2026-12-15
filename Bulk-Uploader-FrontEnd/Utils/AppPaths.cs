namespace Bulk_Uploader_Electron.Utils;

/// <summary>
/// Resolves file locations from the install directory and per-user data folder
/// so behavior does not depend on the process current working directory.
/// </summary>
internal static class AppPaths
{
    internal const string DatabaseFileName = "Bulk-Uploader.db";

    internal static string ApplicationBase { get; } = AppContext.BaseDirectory;

    internal static string UserDataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Autodesk",
        "BulkFileManager");

    internal static string DatabasePath { get; } = Path.Combine(UserDataDirectory, DatabaseFileName);

    internal static string SpaDistDirectory { get; } = Path.Combine(ApplicationBase, "ClientApp", "dist");

    internal static string SpaSourceDirectory { get; } = Path.Combine(ApplicationBase, "ClientApp");

    internal static string LogDirectory { get; } = Path.Combine(UserDataDirectory, "logs");

    internal static string LogFilePath { get; } = Path.Combine(LogDirectory, "bulk-file-manager-.log");

    internal static string ExceptionsLogPath { get; } = Path.Combine(UserDataDirectory, "exceptions.txt");

    internal static string SqliteConnectionString { get; } = $"Data Source={DatabasePath}";

    internal static void EnsureDirectories()
    {
        Directory.CreateDirectory(UserDataDirectory);
        Directory.CreateDirectory(LogDirectory);
    }

    internal static void SetWorkingDirectoryToApplicationBase()
    {
        Directory.SetCurrentDirectory(ApplicationBase);
    }

    /// <summary>Moves legacy DB from the publish folder into user data (one-time).</summary>
    internal static void MigrateLegacyDatabaseIfNeeded()
    {
        var legacyPath = Path.Combine(ApplicationBase, DatabaseFileName);
        if (!File.Exists(legacyPath) || File.Exists(DatabasePath))
        {
            return;
        }

        try
        {
            File.Copy(legacyPath, DatabasePath);
            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                var legacyExtra = legacyPath + suffix;
                if (File.Exists(legacyExtra))
                {
                    File.Copy(legacyExtra, DatabasePath + suffix);
                }
            }
        }
        catch
        {
            // If copy fails, a fresh DB will be created under UserDataDirectory.
        }
    }

    internal static bool SpaDistIsAvailable => Directory.Exists(SpaDistDirectory)
        && File.Exists(Path.Combine(SpaDistDirectory, "index.html"));
}
namespace ServiceCenter.Services;

public static class AppPaths
{
    public static string BaseDir => AppContext.BaseDirectory;
    public static string LogsDir => Path.Combine(BaseDir, "logs");
    public static string BackupsDir => Path.Combine(BaseDir, "backups");
    public static string DbPath => Path.Combine(BaseDir, "service_center.db");

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(LogsDir);
        Directory.CreateDirectory(BackupsDir);
    }

    public static string TodayLogPath =>
        Path.Combine(LogsDir, $"app-{DateTime.Now:yyyy-MM-dd}.log");
}
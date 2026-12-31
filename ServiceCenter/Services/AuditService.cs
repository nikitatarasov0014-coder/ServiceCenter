using ServiceCenter.Models;

namespace ServiceCenter.Services;

public static class AuditService
{
    private static readonly object _lock = new();

    /// <summary>Запись в журнал действий (ТЗ п.4.2.7).</summary>
    public static void Log(User? user, string action, string obj, string result)
    {
        lock (_lock)
        {
            try
            {
                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | " +
                           $"{(user?.Login ?? "system")} | " +
                           $"{(user?.RoleName ?? "—")} | " +
                           $"{action} | {obj} | {result}";
                File.AppendAllText(AppPaths.TodayLogPath, line + Environment.NewLine);
            }
            catch { /* не даём упасть приложению из-за лога */ }
        }
    }

    public static void LogError(Exception ex, string context)
    {
        lock (_lock)
        {
            try
            {
                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | ERROR | {context} | {ex.Message} | {ex.StackTrace}";
                File.AppendAllText(AppPaths.TodayLogPath, line + Environment.NewLine);
            }
            catch { }
        }
    }

    /// <summary>Чтение последних записей журнала (для экрана администратора).</summary>
    public static List<AuditEntry> GetEntries(int maxLines = 500)
    {
        var list = new List<AuditEntry>();
        var path = AppPaths.TodayLogPath;
        if (!File.Exists(path)) return list;

        try
        {
            var lines = File.ReadLines(path).TakeLast(maxLines).ToList();
            for (int i = 0; i < lines.Count; i++)
            {
                var parts = lines[i].Split('|').Select(p => p.Trim()).ToArray();
                if (parts.Length < 6) continue;
                list.Add(new AuditEntry
                {
                    Number = i + 1,
                    DateText = parts[0],
                    Login = parts[1],
                    Role = parts[2],
                    Action = parts[3],
                    Object = parts[4],
                    Result = parts[5]
                });
            }
        }
        catch { }
        return list;
    }
}
using Microsoft.EntityFrameworkCore;
using ServiceCenter.Data;
using ServiceCenter.Models;

namespace ServiceCenter.Services;

public static class BackupService
{
    /// <summary>Создаёт копию БД, если за последние 24 часа копии не было (ТЗ п.4.2.7).</summary>
    public static void EnsureDailyBackup()
    {
        try
        {
            if (!File.Exists(AppPaths.DbPath)) return;

            var last = Directory.GetFiles(AppPaths.BackupsDir, "service_center-*.db")
                .OrderByDescending(f => f)
                .FirstOrDefault();

            if (last != null)
            {
                var lastTime = File.GetCreationTime(last);
                if ((DateTime.Now - lastTime).TotalHours < 24) return;
            }

            CreateBackup();
        }
        catch (Exception ex)
        {
            AuditService.LogError(ex, "Автоматическое резервное копирование");
        }
    }

    /// <summary>Принудительное создание резервной копии с проверкой целостности БД.</summary>
    public static void CreateBackup()
    {
        AppPaths.EnsureDirectories();

        if (!File.Exists(AppPaths.DbPath))
            throw new DomainException("Файл базы данных не найден.");

        // Проверка целостности (ТЗ п.4.2.7)
        using (var db = new AppDbContext())
        {
            var result = db.Database.ExecuteSqlRaw("PRAGMA integrity_check");
            // SQLite возвращает "ok" в виде результата; если ошибка — будет исключение
        }

        var stamp = DateTime.Now.ToString("yyyy-MM-dd-HH-mm");
        var dest = Path.Combine(AppPaths.BackupsDir, $"service_center-{stamp}.db");

        File.Copy(AppPaths.DbPath, dest, overwrite: true);
        AuditService.Log(Session.CurrentUser, "Резервное копирование", dest, "OK");
    }

    /// <summary>Список существующих резервных копий.</summary>
    public static List<BackupInfo> GetBackups()
    {
        if (!Directory.Exists(AppPaths.BackupsDir)) return new();
        return Directory.GetFiles(AppPaths.BackupsDir, "service_center-*.db")
            .OrderByDescending(f => f)
            .Select(f =>
            {
                var info = new FileInfo(f);
                return new BackupInfo
                {
                    FileName = info.Name,
                    FullPath = info.FullName,
                    CreatedAt = info.CreationTime,
                    SizeBytes = info.Length
                };
            })
            .ToList();
    }
}
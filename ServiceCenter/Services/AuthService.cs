using Microsoft.EntityFrameworkCore;
using ServiceCenter.Data;
using ServiceCenter.Models;

namespace ServiceCenter.Services;

public static class AuthService
{
    /// <summary>Хранилище попыток входа (in-memory, ТЗ п.4.4.3).</summary>
    private static readonly Dictionary<string, (int Fails, DateTime? LockUntil)> Attempts = new();

    public static User? Authenticate(string login, string password, out string error)
    {
        error = "";
        login = (login ?? "").Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
        {
            error = "Введите логин и пароль.";
            return null;
        }

        using var db = new AppDbContext();
        var user = db.Users.Include(u => u.Role).FirstOrDefault(u => u.Login == login);

        if (user == null)
        {
            AuditService.Log(null, "Вход в систему", $"Логин: {login}", "Ошибка: пользователь не найден");
            error = "Неверный логин или пароль.";
            return null;
        }

        if (!user.IsActive)
        {
            AuditService.Log(user, "Вход в систему", user.Login, "Ошибка: учётная запись заблокирована");
            error = "Учётная запись заблокирована администратором.";
            return null;
        }

        // Проверка временной блокировки после 5 неудачных попыток
        if (Attempts.TryGetValue(login, out var st))
        {
            if (st.LockUntil.HasValue && st.LockUntil.Value > DateTime.Now)
            {
                var left = Math.Max(1, (int)Math.Ceiling((st.LockUntil.Value - DateTime.Now).TotalMinutes));
                error = $"Учётная запись временно заблокирована. Повторите через {left} мин.";
                AuditService.Log(user, "Вход в систему", user.Login, $"Ошибка: блокировка ({left} мин)");
                return null;
            }
            if (st.LockUntil.HasValue && st.LockUntil.Value <= DateTime.Now)
                st = (0, null);
        }

        if (!PasswordHasher.Verify(password, user.PasswordHash))
        {
            var fails = (st.Fails + 1);
            if (fails >= 5)
            {
                Attempts[login] = (0, DateTime.Now.AddMinutes(5));
                AuditService.Log(user, "Вход в систему", user.Login, "Ошибка: 5 попыток, блокировка на 5 мин");
                error = "Неверный пароль. Учётная запись заблокирована на 5 минут.";
            }
            else
            {
                Attempts[login] = (fails, null);
                AuditService.Log(user, "Вход в систему", user.Login, $"Ошибка: неверный пароль ({fails}/5)");
                error = $"Неверный логин или пароль. Осталось попыток: {5 - fails}.";
            }
            return null;
        }

        Attempts.Remove(login);
        Session.CurrentUser = user;
        AuditService.Log(user, "Вход в систему", user.Login, "OK");
        return user;
    }

    public static void ResetAttempts() => Attempts.Clear();
}
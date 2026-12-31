namespace ServiceCenter.Services;

public static class PasswordHasher
{
    /// <summary>Коэффициент сложности bcrypt (ТЗ п.4.4.3: не ниже 12).</summary>
    public const int WorkFactor = 12;

    public static string Hash(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public static bool Verify(string password, string? hash)
    {
        if (string.IsNullOrEmpty(hash)) return false;
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch { return false; }
    }

    public static bool IsValid(string password) =>
        !string.IsNullOrWhiteSpace(password) && password.Length >= 8;
}
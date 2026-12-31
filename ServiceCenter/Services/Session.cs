using ServiceCenter.Models;

namespace ServiceCenter.Services;

public static class Session
{
    public static User? CurrentUser { get; set; }
}
using Microsoft.AspNetCore.Http;
using MiniStackOverflow.Models;

namespace MiniStackOverflow.Helpers;

public static class SessionHelper
{
    public const string UserIdKey = "UserId";
    public const string UsernameKey = "Username";
    public const string RoleKey = "Role";

    public static void SignIn(ISession session, User user)
    {
        session.Clear();
        session.SetInt32(UserIdKey, user.Id);
        session.SetString(UsernameKey, user.Username);
        session.SetString(RoleKey, user.Role);
    }

    public static bool IsLoggedIn(ISession session)
    {
        return session.GetInt32(UserIdKey).HasValue;
    }

    public static bool IsAdmin(ISession session)
    {
        return IsLoggedIn(session) &&
            string.Equals(session.GetString(RoleKey), "Admin", StringComparison.OrdinalIgnoreCase);
    }

    public static string? GetUsername(ISession session)
    {
        return session.GetString(UsernameKey);
    }
}

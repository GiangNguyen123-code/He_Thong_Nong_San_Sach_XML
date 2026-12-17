using System.Text.Json;
using WebBanNongSanXML.Models;

namespace WebBanNongSanXML.Services;

public static class SessionExtensions
{
    private const string CartKeyPrefix = "CART_ITEMS_";
    public const string UserNameKey = "AUTH_USERNAME";
    public const string FullNameKey = "AUTH_FULLNAME";
    public const string RoleKey = "AUTH_ROLE";

    private static string GetUserCartKey(string username) =>
        CartKeyPrefix + username.Trim().ToLowerInvariant();

    public static List<CartItem>? TryGetCartForUser(this ISession session, string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return null;
        var json = session.GetString(GetUserCartKey(username));
        if (string.IsNullOrWhiteSpace(json)) return null;
        return JsonSerializer.Deserialize<List<CartItem>>(json);
    }

    public static void SaveCartForUser(this ISession session, string username, List<CartItem> cart)
    {
        if (string.IsNullOrWhiteSpace(username)) return;
        session.SetString(GetUserCartKey(username), JsonSerializer.Serialize(cart));
    }

    public static void ClearCartForUser(this ISession session, string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return;
        session.Remove(GetUserCartKey(username));
    }

    public static void SetUser(this ISession session, TaiKhoan user)
    {
        session.SetString(UserNameKey, user.TenDangNhap);
        session.SetString(FullNameKey, user.HoTen);
        session.SetString(RoleKey, user.Quyen);
    }

    public static void ClearUser(this ISession session)
    {
        session.Remove(UserNameKey);
        session.Remove(FullNameKey);
        session.Remove(RoleKey);
    }

    public static string? GetUserName(this ISession session) => session.GetString(UserNameKey);
    public static string? GetFullName(this ISession session) => session.GetString(FullNameKey);
    public static string? GetUserRole(this ISession session) => session.GetString(RoleKey);
    public static bool IsAdmin(this ISession session) =>
        string.Equals(session.GetString(RoleKey), "Admin", StringComparison.OrdinalIgnoreCase);
}

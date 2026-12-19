using System.Text.Json;
using Nhom30_QuanLyBanNoiThat.Models;

namespace Nhom30_QuanLyBanNoiThat.Services;

public static class SessionCartExtensions
{
    private const string CartKey = "NP_CART_ITEMS";

    public static List<CartItemViewModel> GetCart(this ISession session)
    {
        var json = session.GetString(CartKey);
        if (string.IsNullOrWhiteSpace(json)) return new();
        return JsonSerializer.Deserialize<List<CartItemViewModel>>(json) ?? new();
    }

    public static void SaveCart(this ISession session, List<CartItemViewModel> items)
    {
        session.SetString(CartKey, JsonSerializer.Serialize(items));
    }

    public static void ClearCart(this ISession session)
    {
        session.Remove(CartKey);
    }
}

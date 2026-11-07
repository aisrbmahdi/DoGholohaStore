using DoGholoha.Domain.Enums;

namespace DoGholoha.Application.Common;

public static class OrderStatusNames
{
    private static readonly Dictionary<OrderStatus, string> Fa = new()
    {
        [OrderStatus.Pending] = "در انتظار",
        [OrderStatus.AwaitingPayment] = "در انتظار پرداخت",
        [OrderStatus.Paid] = "پرداخت‌شده",
        [OrderStatus.Processing] = "در حال آماده‌سازی",
        [OrderStatus.Shipped] = "ارسال‌شده",
        [OrderStatus.Delivered] = "تحویل‌شده",
        [OrderStatus.Cancelled] = "لغو‌شده",
        [OrderStatus.Refunded] = "بازگشت وجه"
    };

    public static string ToPersian(OrderStatus status) =>
        Fa.TryGetValue(status, out var name) ? name : status.ToString();

    public static string CssClass(OrderStatus status) => status switch
    {
        OrderStatus.Paid or OrderStatus.Delivered => "ok",
        OrderStatus.Processing or OrderStatus.Shipped => "info",
        OrderStatus.AwaitingPayment or OrderStatus.Pending => "warn",
        OrderStatus.Cancelled or OrderStatus.Refunded => "bad",
        _ => ""
    };
}

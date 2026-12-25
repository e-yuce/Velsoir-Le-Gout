namespace Project.Models;

public enum OrderStatus
{
    AwaitingPayment,
    AwaitingCaterer,
    Confirmed,
    Preparing,
    Delivered,
    Completed,
    Declined,
    Cancelled,
    Refunded,
    Disputed
}

public enum PaymentStatus
{
    Unpaid,
    Paid,
    PartlyRefunded,
    Refunded
}

public static class OrderStatusText
{
    public static string Label(this OrderStatus status) => status switch
    {
        OrderStatus.AwaitingPayment => "Waiting for payment",
        OrderStatus.AwaitingCaterer => "Waiting for the caterer",
        OrderStatus.Disputed => "Problem reported",
        _ => status.ToString()
    };

    public static string Label(this PaymentStatus status) =>
        status == PaymentStatus.PartlyRefunded ? "Partly refunded" : status.ToString();
}

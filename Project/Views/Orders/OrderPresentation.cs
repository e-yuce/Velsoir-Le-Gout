using Project.Models;

namespace Project;

// Only customer order lists supply ratings. The controller has already scoped the orders to the viewer.
public sealed record OrderCard(Order Order, HashSet<int>? RatedItems = null, bool Highlighted = false);

internal static class OrderPresentation
{
    public static string Status(OrderStatus status) => status switch
    {
        OrderStatus.AwaitingPayment => "Ödeme bekleniyor",
        OrderStatus.AwaitingCaterer => "Firma onayı bekleniyor",
        OrderStatus.Confirmed => "Onaylandı",
        OrderStatus.Preparing => "Hazırlanıyor",
        OrderStatus.Delivered => "Teslim edildi",
        OrderStatus.Completed => "Tamamlandı",
        OrderStatus.Declined => "Reddedildi",
        OrderStatus.Cancelled => "İptal edildi",
        OrderStatus.Refunded => "İade edildi",
        OrderStatus.Disputed => "Sorun bildirildi",
        _ => status.Label()
    };

    public static string Status(PaymentStatus status) => status switch
    {
        PaymentStatus.Unpaid => "Ödenmedi",
        PaymentStatus.Paid => "Ödendi",
        PaymentStatus.PartlyRefunded => "Kısmen iade edildi",
        PaymentStatus.Refunded => "İade edildi",
        _ => status.Label()
    };

    public static string Group(string group) => group switch
    {
        "Starter Selection" => "Başlangıç",
        "Main Course Selection" => "Ana yemek",
        "Side Dish Selection" => "Yan lezzetler",
        "Dessert Selection" => "Tatlı",
        "Drink Package" => "İçecek paketi",
        "Service Style" => "Servis türü",
        _ => group
    };

    public static string Allergens(List<Allergen>? allergens) => allergens switch
    {
        null => "Firma alerjen bilgisini henüz doğrulamadı.",
        [] => "Listelenen 14 alerjenin hiçbirini içermez (firma onaylı).",
        _ => $"İçerir: {string.Join(", ", allergens.Order().Select(AllergenName))} (firma onaylı)"
    };

    public static string AllergenName(Allergen allergen) => allergen switch
    {
        Allergen.Gluten => "Gluten",
        Allergen.Crustaceans => "Kabuklu deniz ürünleri",
        Allergen.Eggs => "Yumurta",
        Allergen.Fish => "Balık",
        Allergen.Peanuts => "Yer fıstığı",
        Allergen.Soy => "Soya",
        Allergen.Milk => "Süt",
        Allergen.TreeNuts => "Sert kabuklu meyveler",
        Allergen.Celery => "Kereviz",
        Allergen.Mustard => "Hardal",
        Allergen.Sesame => "Susam",
        Allergen.Sulphites => "Sülfitler",
        Allergen.Lupin => "Acı bakla",
        Allergen.Molluscs => "Yumuşakçalar",
        _ => allergen.Label()
    };

    // Preserve unknown server messages, including any order-specific details.
    public static string Message(string message)
    {
        if (message.StartsWith("Order #", StringComparison.Ordinal) && message.IndexOf(": ", StringComparison.Ordinal) is > 7 and var separator)
        {
            var detail = message[(separator + 2)..];
            foreach (var status in Enum.GetValues<OrderStatus>())
            {
                if (detail == status.Label() + ".") return $"Sipariş {message[6..separator]}: {Status(status)}.";
            }
            return $"Sipariş {message[6..separator]}: {Translate(detail)}";
        }
        return Translate(message);
    }

    private static string Translate(string message) => message switch
    {
        "Catering package added to cart." => "Menü sepete eklendi.",
        "Package removed from cart." => "Menü sepetten çıkarıldı.",
        "Cart cleared." => "Sepet boşaltıldı.",
        "This package is no longer available." => "Bu menü artık sunulmuyor.",
        "A selected option is no longer available." => "Seçtiğiniz seçeneklerden biri artık sunulmuyor.",
        "This order is too large." => "Sipariş tutarı üst sınırı aşıyor.",
        "Thank you. Your rating has been submitted." => "Teşekkürler, değerlendirmeniz kaydedildi.",
        "You can only rate completed orders." => "Yalnızca tamamlanan siparişleri değerlendirebilirsiniz.",
        "You already rated this item." => "Bu menüyü daha önce değerlendirdiniz.",
        "This is not possible for the order right now." => "Bu siparişte şu an bu işlemi yapamazsınız.",
        "Please give a reason." => "Lütfen bir gerekçe yazın.",
        "Check what you entered and try again." => "Bilgileri kontrol edip tekrar deneyin.",
        "The order has just changed. Check it and try again." => "Sipariş değişti. Kontrol edip tekrar deneyin.",
        "Availability saved." => "Müsaitlik ayarlarınız kaydedildi.",
        "Choose a date within the next year." => "Önümüzdeki bir yıl içinde bir tarih seçin.",
        _ => message
    };
}

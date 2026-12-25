namespace Project.Services;

/// <summary>Editorial labels and illustrative photos for the original demo catalogue.</summary>
public static class MenuPresentation
{
    private record Sample(string Logo, string Photo, string Name, string Turkish);

    private static readonly Sample[] Samples =
    [
        new("azure-plate-company", "table", "Azure Mediterranean Event Package", "Akdeniz Sofrası"),
        new("bosphorus-table", "seafood", "Bosphorus Seafood Reception Package", "Deniz Ürünleri Daveti"),
        new("etoile-events-catering", "cocktail", "Etoile Cocktail Reception Package", "Kokteyl Daveti"),
        new("golden-apron-events", "family", "Golden Apron Family Celebration Buffet", "Aile Kutlaması"),
        new("grand-saffron-catering", "table", "Grand Saffron Ottoman Celebration Package", "Osmanlı Ziyafeti"),
        new("luna-banquet-house", "lunch", "Luna Corporate Lunch Package", "Kurumsal Öğle Yemeği"),
        new("maison-elise-catering", "wedding", "Maison Elise Wedding Dinner Package", "Düğün Yemeği"),
        new("noir-banquet-atelier", "gala", "Noir Banquet Gala Dinner Package", "Gala Yemeği"),
        new("opal-garden-catering", "garden", "Opal Garden Vegetarian Package", "Vejetaryen Bahçe Menüsü"),
        new("pearl-feast-studio", "brunch", "Pearl Feast Premium Brunch Package", "Hafta Sonu Brunch’ı"),
        new("velvet-fork-catering", "dinner", "Velvet Fork Executive Dinner Package", "Özel Akşam Yemeği")
    ];

    public static string Photo(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath)) return "/images/no-photo.svg";
        var sample = Samples.FirstOrDefault(s => imagePath == $"/uploads/caterers/{s.Logo}.png");
        return sample == null ? imagePath : $"/images/menus/{sample.Photo}.webp";
    }

    public static string Title(string name, bool english) => english ? name :
        Samples.FirstOrDefault(s => s.Name == name)?.Turkish ?? name;

    public static string[] MatchingNames(string term) => Samples
        .Where(s => System.Globalization.CultureInfo.GetCultureInfo("tr-TR").CompareInfo
            .IndexOf(s.Turkish, term, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0)
        .Select(s => s.Name).ToArray();
}

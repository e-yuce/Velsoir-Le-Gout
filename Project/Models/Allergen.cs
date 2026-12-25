namespace Project.Models;

/// <summary>
/// The 14 allergens a caterer in Türkiye has to declare.
/// https://tarimorman.gov.tr/Konu/2023/Toplu_Tuketim_Yerlerinde_Alerjen_Bildirimi
/// </summary>
public enum Allergen
{
    Gluten,
    Crustaceans,
    Eggs,
    Fish,
    Peanuts,
    Soy,
    Milk,
    TreeNuts,
    Celery,
    Mustard,
    Sesame,
    Sulphites,
    Lupin,
    Molluscs
}

public static class AllergenText
{
    public static string Label(this Allergen allergen) =>
        allergen == Allergen.TreeNuts ? "Tree nuts" : allergen.ToString();

    /// <param name="allergens">Null when the caterer has not confirmed them. Never show that as "none".</param>
    public static string Describe(List<Allergen>? allergens) => allergens switch
    {
        null => "Allergens not confirmed by the caterer",
        [] => "None of the 14 listed allergens (confirmed by the caterer)",
        _ => $"Contains: {string.Join(", ", allergens.Order().Select(Label))} (confirmed by the caterer)"
    };
}

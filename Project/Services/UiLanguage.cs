using System.Globalization;

namespace Project.Services;

/// <summary>Presentation only. Form values and model binding stay invariant.</summary>
public sealed class UiLanguage(IHttpContextAccessor accessor)
{
    public bool English { get; } = accessor.HttpContext?.Request.Cookies["Velsoir.Language"] == "en";
    public string T(string turkish, string english) => English ? english : turkish;
    public string Money(decimal amount) => amount.ToString("N2", CultureInfo.GetCultureInfo(T("tr-TR", "en-GB"))) + " TL";
}

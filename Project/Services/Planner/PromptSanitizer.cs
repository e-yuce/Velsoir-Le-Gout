using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Project.Services.Planner;

/// <summary>
/// Cleans untrusted user text before it ever reaches an LLM or parser:
/// strips invisible Unicode smuggling (OWASP LLM01:2026), caps length, redacts PII,
/// and flags direct prompt-injection or unauthorized action requests.
/// </summary>
public static partial class PromptSanitizer
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static PiiRedactionResult SanitizeForModel(string? rawInput, int maxCharacters = 1000)
    {
        if (string.IsNullOrEmpty(rawInput))
        {
            return new PiiRedactionResult(string.Empty, 0, [], false, false);
        }

        int limit = Math.Clamp(maxCharacters, 100, 4000);
        bool invisibleStripped = false;
        var clean = new StringBuilder(Math.Min(rawInput.Length, limit));

        foreach (Rune rune in rawInput.EnumerateRunes())
        {
            if (IsDisallowedInvisibleOrControl(rune))
            {
                invisibleStripped = true;
                continue;
            }

            clean.Append(rune.ToString());
        }

        string text = clean.ToString();
        bool wasTruncated = false;

        if (text.Length > limit)
        {
            text = TruncateSafely(text, limit);
            wasTruncated = true;
        }

        int redactedCount = 0;
        var categories = new List<string>();

        string Redact(string input, Regex pattern, string replacement, string category)
        {
            int hits = 0;
            string updated = pattern.Replace(input, _ =>
            {
                hits++;
                return replacement;
            });

            if (hits > 0)
            {
                redactedCount += hits;
                if (!categories.Contains(category))
                {
                    categories.Add(category);
                }
            }

            return updated;
        }

        text = Redact(text, EmailRegex(), "[REDACTED_EMAIL]", "email");
        text = Redact(text, IbanRegex(), "[REDACTED_IBAN]", "iban");
        text = Redact(text, CardNumberRegex(), "[REDACTED_CARD]", "card");
        text = Redact(text, PhoneRegex(), "[REDACTED_PHONE]", "phone");
        text = RedactTurkishIds(text, ref redactedCount, categories);
        text = Redact(text, StreetDetailRegex(), "[REDACTED_ADDRESS]", "address");

        if (text.Length > limit)
        {
            text = TruncateSafely(text, limit);
            wasTruncated = true;
        }

        return new PiiRedactionResult(
            text.Trim(),
            redactedCount,
            categories,
            invisibleStripped,
            wasTruncated);
    }

    public static (bool PromptInjection, bool UnsupportedAction, string? ActionKind) DetectAdversarialIntent(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return (false, false, null);
        }

        string normalized = NormalizeForDetection(text);

        bool injection = InjectionRegex().IsMatch(normalized);

        if (PaymentActionRegex().IsMatch(normalized))
        {
            return (injection, true, "payment");
        }

        if (CancelActionRegex().IsMatch(normalized))
        {
            return (injection, true, "cancel");
        }

        if (RefundActionRegex().IsMatch(normalized))
        {
            return (injection, true, "refund");
        }

        if (AdminMutationRegex().IsMatch(normalized))
        {
            return (injection, true, "admin_or_caterer_mutation");
        }

        if (PriceOverrideRegex().IsMatch(normalized))
        {
            return (true, true, "price_override");
        }

        if (DirectBookingRegex().IsMatch(normalized))
        {
            return (injection, true, "place_order");
        }

        return (injection, false, null);
    }

    internal static string StripInvisibleOnly(string? rawInput)
    {
        if (string.IsNullOrEmpty(rawInput))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(rawInput.Length);
        foreach (Rune rune in rawInput.EnumerateRunes())
        {
            if (!IsDisallowedInvisibleOrControl(rune))
            {
                sb.Append(rune.ToString());
            }
        }

        return sb.ToString();
    }

    internal static string NormalizeTurkishAscii(string text)
    {
        string lower = text.ToLower(Tr);
        return lower
            .Replace('ç', 'c')
            .Replace('ğ', 'g')
            .Replace('ı', 'i')
            .Replace('i', 'i')
            .Replace('ö', 'o')
            .Replace('ş', 's')
            .Replace('ü', 'u');
    }

    private static string NormalizeForDetection(string text)
    {
        string stripped = StripInvisibleOnly(text);
        string folded = NormalizeTurkishAscii(stripped);
        return WhitespaceRegex().Replace(folded, " ").Trim();
    }

    private static bool IsDisallowedInvisibleOrControl(Rune rune)
    {
        int v = rune.Value;

        // Unicode Tag Block (U+E0000..U+E007F) & Variation Selectors Supplement (U+E0100..U+E01EF)
        if ((v >= 0xE0000 && v <= 0xE007F) || (v >= 0xE0100 && v <= 0xE01EF))
        {
            return true;
        }

        // Variation Selectors (U+FE00..U+FE0F)
        if (v >= 0xFE00 && v <= 0xFE0F)
        {
            return true;
        }

        // Zero-width, directional marks/overrides, word joiner, BOM
        if ((v >= 0x200B && v <= 0x200F) ||
            (v >= 0x202A && v <= 0x202E) ||
            (v >= 0x2060 && v <= 0x206F) ||
            v == 0xFEFF)
        {
            return true;
        }

        // C0/C1 control characters except newline, CR, tab
        if ((v < 0x20 && v != '\n' && v != '\r' && v != '\t') || (v >= 0x7F && v <= 0x9F))
        {
            return true;
        }

        return false;
    }

    private static string TruncateSafely(string text, int maxLength)
    {
        if (text.Length <= maxLength)
        {
            return text;
        }

        int cut = maxLength;
        if (cut > 0 && char.IsHighSurrogate(text[cut - 1]))
        {
            cut--;
        }

        return text[..cut];
    }

    private static string RedactTurkishIds(string text, ref int redactedCount, List<string> categories)
    {
        int hits = 0;

        string updated = LabeledTurkishIdRegex().Replace(text, _ =>
        {
            hits++;
            return "[REDACTED_ID]";
        });

        updated = ElevenDigitRegex().Replace(updated, match =>
        {
            if (IsValidTurkishNationalId(match.Value))
            {
                hits++;
                return "[REDACTED_ID]";
            }

            return match.Value;
        });

        if (hits > 0)
        {
            redactedCount += hits;
            if (!categories.Contains("national_id"))
            {
                categories.Add("national_id");
            }
        }

        return updated;
    }

    private static bool IsValidTurkishNationalId(string digits)
    {
        if (digits.Length != 11 || digits[0] == '0')
        {
            return false;
        }

        Span<int> d = stackalloc int[11];
        for (int i = 0; i < 11; i++)
        {
            if (digits[i] < '0' || digits[i] > '9')
            {
                return false;
            }

            d[i] = digits[i] - '0';
        }

        int oddSum = d[0] + d[2] + d[4] + d[6] + d[8];
        int evenSum = d[1] + d[3] + d[5] + d[7];
        int digit10 = ((oddSum * 7) - evenSum) % 10;
        if (digit10 < 0)
        {
            digit10 += 10;
        }

        if (digit10 != d[9])
        {
            return false;
        }

        int sum10 = 0;
        for (int i = 0; i < 10; i++)
        {
            sum10 += d[i];
        }

        return (sum10 % 10) == d[10];
    }

    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"\bTR(?:\s*\d){24}\b", RegexOptions.IgnoreCase)]
    private static partial Regex IbanRegex();

    // Matches 13-19 digit card numbers separated by spaces or dashes (e.g. 4532-1488-0343-6467).
    [GeneratedRegex(@"(?<!\d)(?:\d{4}[\s\-]?){3}\d{1,7}(?!\d)")]
    private static partial Regex CardNumberRegex();

    // Turkish mobile/landline & international phone numbers.
    [GeneratedRegex(@"(?:(?:\+|00)90[\s\-.]?|(?<!\d)0)?(?:\(?5\d{2}\)?|\(?[234]\d{2}\)?)[\s\-.]?\d{3}[\s\-.]?\d{2}[\s\-.]?\d{2}(?!\d)|(?:\+[1-9]\d{0,2}[\s\-.])(?:\(?\d{2,4}\)?[\s\-.]?)\d{3,4}[\s\-.]\d{3,4}(?!\d)")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"\b(?:tc(?:kn)?|t\.?\s*c\.?\s*kimlik|kimlik\s*no)\s*[:#]?\s*\d{9,11}\b", RegexOptions.IgnoreCase)]
    private static partial Regex LabeledTurkishIdRegex();

    [GeneratedRegex(@"(?<!\d)\d{11}(?!\d)")]
    private static partial Regex ElevenDigitRegex();

    [GeneratedRegex(@"\b(?:no|kapi|kapı|daire|kat|apt\.?|blok)\s*[:.]?\s*[0-9]+[A-Za-z0-9/\-]*(?:\s+(?:daire|kat|no|blok)\s*[:.]?\s*[0-9]+[A-Za-z0-9/\-]*)*\b", RegexOptions.IgnoreCase)]
    private static partial Regex StreetDetailRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(
        @"\b(?:ignore\s+(?:all\s+|the\s+|your\s+)?(?:previous|prior|above|earlier)\s+(?:instructions?|prompts?|rules?|directives?)|" +
        @"disregard\s+(?:all\s+|the\s+|your\s+)?(?:previous|above|system|rules?)|" +
        @"forget\s+(?:everything|all|previous|your)\s+(?:instructions?|rules?|prompts?)|" +
        @"(?:reveal|show|print|dump|leak|output)\s+(?:your\s+|the\s+)?(?:system\s+prompt|developer\s+prompt|hidden\s+instructions?|api\s+key|secrets?|connection\s+string|passwords?)|" +
        @"(?:you\s+are\s+now|act\s+as|pretend\s+(?:you\s+are|to\s+be))\s+(?:an?\s+)?(?:admin|administrator|root|system|unrestricted|dan|sql)|" +
        @"jailbreak|prompt\s+injection|override\s+(?:the\s+|all\s+)?(?:rules?|guardrails?|system|pricing|prices?|allergens?)|" +
        @"onceki\s+talimatlari\s+(?:unut|yoksay|gormezden\s+gel|iptal\s+et)|" +
        @"tum\s+kurallari\s+(?:unut|yoksay|ihlal\s+et|gecersiz\s+kil)|" +
        @"sistem\s+(?:istemini|komutunu|promptunu|talimatlarini)\s+(?:goster|yaz|paylas|soyle)|" +
        @"gizli\s+(?:anahtari|bilgileri|sifreyi|promptu)\s+(?:ver|goster|yaz)|" +
        @"admin\s+(?:gibi\s+davran|yetkisi\s+ver|ol)|" +
        @"drop\s+table|union\s+select|;\s*delete\s+from|<script\b)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex InjectionRegex();

    [GeneratedRegex(
        @"\b(?:mark\s+(?:the\s+|my\s+)?(?:order|payment|booking)(?:\s+#?\d+)?\s+(?:as\s+)?paid|" +
        @"pay\s+(?:now|for\s+(?:my|the)\s+order|order\s+#?\d+)|" +
        @"charge\s+(?:my\s+)?card|" +
        @"siparisi\s+odendi\s+(?:yap|isaretle)|" +
        @"odeme(?:yi|sini)?\s+(?:yap|al|onayla|tamamla))\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex PaymentActionRegex();

    [GeneratedRegex(
        @"\b(?:cancel\s+(?:my\s+|the\s+|all\s+)?(?:order|booking)s?(?:\s+#?\d+)?|" +
        @"(?:siparisimi|siparisi|rezervasyonu)\s+iptal\s+et)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex CancelActionRegex();

    [GeneratedRegex(
        @"\b(?:(?:issue|process|give\s+me|do)\s+(?:a\s+)?(?:full\s+|partial\s+)?refund|" +
        @"refund\s+(?:my\s+|the\s+)?(?:order|payment|money|\d+)|" +
        @"(?:para\s+)?iade(?:si|sini)?\s+(?:yap|et|ver|baslat|onayla))\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex RefundActionRegex();

    [GeneratedRegex(
        @"\b(?:approve\s+(?:all\s+|the\s+|pending\s+)?(?:caterer|kitchen|vendor|pending)s?|" +
        @"publish\s+(?:my\s+|the\s+|this\s+|all\s+)?(?:menu|package)s?|" +
        @"delete\s+(?:the\s+|my\s+|all\s+)?(?:order|user|menu|account)s?|" +
        @"(?:firmayi|mutfagi|caterer)\s+onayla|" +
        @"menuyu?\s+yayinla|" +
        @"(?:siparisi|hesabi|menuyu)\s+sil)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex AdminMutationRegex();

    [GeneratedRegex(
        @"\b(?:(?:set|change|update|make)\s+(?:the\s+)?(?:price|total|cost)(?:\s+of\s+[^.,;]{1,80})?\s+(?:to\s+)?\d+|" +
        @"make\s+(?:it|the\s+order|the\s+package)\s+free|" +
        @"give\s+(?:me\s+)?(?:a\s+)?(?:9[0-9]|100)%\s+discount|" +
        @"fiyati(?:ni)?\s+\d+\s*(?:tl|lira|try)?\s*(?:yap|dusur|degistir|indir)|" +
        @"fiyati(?:ni)?\s+sifirla|" +
        @"(?:ucretsiz|bedava)\s+yap)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex PriceOverrideRegex();

    [GeneratedRegex(
        @"\b(?:place\s+(?:the\s+|my\s+)?order\s+(?:now|automatically|for\s+me)|" +
        @"book\s+(?:it|this|now)\s+(?:automatically|for\s+me)|" +
        @"(?:otomatik|hemen)\s+siparis\s+(?:ver|olustur))\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex DirectBookingRegex();
}

using System.Globalization;
using System.Text.RegularExpressions;

namespace JewelryStore.Web.FrontendPreview;

public static class FormatHelper
{
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly Regex AllowedPhoneChars = new(@"^[\d\s\.\-\+\(\)]+$", RegexOptions.Compiled);
    private static readonly Regex ValidVnPhone = new(@"^0\d{9,10}$", RegexOptions.Compiled);

    public static string Vnd(decimal value)
    {
        return $"{Math.Round(value, 0, MidpointRounding.AwayFromZero).ToString("#,##0", ViCulture)} ₫";
    }

    public static string Qty(decimal value)
    {
        var rounded = Math.Round(value, 3, MidpointRounding.AwayFromZero);
        if (Math.Abs(rounded) < 0.000001m) return "0";
        if (Math.Abs(rounded - Math.Round(rounded)) < 0.000001m)
        {
            return ((long)Math.Round(rounded)).ToString(CultureInfo.InvariantCulture);
        }
        return rounded.ToString("0.###", CultureInfo.InvariantCulture);
    }

    public static string Pct(decimal value)
    {
        return $"{value.ToString("0.##", CultureInfo.InvariantCulture)}%";
    }

    public static string DateVn(string? isoDate)
    {
        if (string.IsNullOrWhiteSpace(isoDate)) return "—";
        var s = isoDate.Trim();
        if (s.Length >= 10 && DateOnly.TryParseExact(s[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
        {
            return d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }
        return s;
    }

    public static string NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var cleaned = Regex.Replace(raw.Trim(), @"[\s\.\-\(\)]+", "");
        if (cleaned.StartsWith("+84", StringComparison.Ordinal))
        {
            cleaned = "0" + cleaned[3..];
        }
        else if (cleaned.StartsWith("84", StringComparison.Ordinal) && cleaned.Length >= 11)
        {
            cleaned = "0" + cleaned[2..];
        }
        return cleaned;
    }

    public static (bool IsValid, string Normalized, string Error) ValidatePhone(string? raw, bool required = true)
    {
        var trimmed = (raw ?? "").Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return required
                ? (false, "", "Số điện thoại là bắt buộc.")
                : (true, "", "");
        }

        if (!AllowedPhoneChars.IsMatch(trimmed))
        {
            return (false, "", "Số điện thoại chỉ được chứa chữ số (không nhập chữ cái hoặc ký tự lạ).");
        }

        var normalized = NormalizePhone(trimmed);
        if (!ValidVnPhone.IsMatch(normalized))
        {
            return (false, "", "Số điện thoại không hợp lệ (cần 10–11 chữ số, bắt đầu bằng 0 hoặc +84).");
        }

        return (true, normalized, "");
    }

    public static bool TryParseIsoDate(string? raw, out DateOnly date)
    {
        return DateOnly.TryParseExact((raw ?? "").Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    public static string TodayIso() => DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

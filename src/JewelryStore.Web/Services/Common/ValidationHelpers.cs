using System.Text.RegularExpressions;

namespace JewelryStore.Web.Services.Common;

public static partial class ValidationHelpers
{
    [GeneratedRegex(@"^[0-9+\s.\-()]+$")]
    private static partial Regex AllowedPhoneCharsRegex();

    [GeneratedRegex(@"^0\d{9,10}$")]
    private static partial Regex NormalizedVietnamPhoneRegex();

    [GeneratedRegex(@"\d+$")]
    private static partial Regex TrailingDigitsRegex();

    public static string NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("84", StringComparison.Ordinal) && digits.Length >= 10)
        {
            digits = "0" + digits[2..];
        }

        return digits;
    }

    public static bool IsValidVietnamPhone(string? raw, bool required)
    {
        var trimmed = (raw ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return !required;
        }

        if (!AllowedPhoneCharsRegex().IsMatch(trimmed))
        {
            return false;
        }

        var normalized = NormalizePhone(trimmed);
        return NormalizedVietnamPhoneRegex().IsMatch(normalized);
    }

    public static bool IsQuantityValidForUnit(decimal quantity, bool allowDecimal)
    {
        if (quantity <= 0m)
        {
            return false;
        }

        if (!allowDecimal && decimal.Truncate(quantity) != quantity)
        {
            return false;
        }

        // Không cho phép vượt quá 3 chữ số thập phân (khớp decimal(18,3))
        return Math.Round(quantity, 3) == quantity;
    }

    public static decimal CalculateSellingPrice(decimal purchasePrice, decimal profitRate) =>
        RoundMoney(purchasePrice * (1m + profitRate));

    public static decimal RoundQuantity(decimal qty) =>
        Math.Round(qty, 3, MidpointRounding.AwayFromZero);

    public static decimal RoundMoney(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    // Mã phiếu được lấy một lần khi mở biểu mẫu, giữ nguyên khi gửi lại request.
    public static string CreateVoucherCode(string prefix) =>
        prefix + Guid.NewGuid().ToString("N")[..18].ToUpperInvariant();

    public static bool IsVoucherCodeValid(string? code, string prefix) =>
        !string.IsNullOrWhiteSpace(code) && code.Length <= 20 &&
        code.Length > prefix.Length && code.StartsWith(prefix, StringComparison.Ordinal) &&
        code.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public static string GenerateNextCode(string prefix, IEnumerable<string> existingCodes, int padLength = 4)
    {
        var max = 0;
        foreach (var code in existingCodes)
        {
            var match = TrailingDigitsRegex().Match(code ?? string.Empty);
            if (match.Success && int.TryParse(match.Value, out var number) && number > max)
            {
                max = number;
            }
        }

        return prefix + (max + 1).ToString().PadLeft(padLength, '0');
    }

    public static DateOnly TodayVietnamDate()
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows() ? "SE Asia Standard Time" : "Asia/Ho_Chi_Minh");
            var nowVn = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            return DateOnly.FromDateTime(nowVn);
        }
        catch
        {
            return DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        }
    }

    public static bool TryParseYearMonth(string? yearMonth, out DateOnly periodStart, out DateOnly periodEnd, out string normalizedYearMonth)
    {
        if (string.IsNullOrWhiteSpace(yearMonth))
        {
            var today = TodayVietnamDate();
            periodStart = new DateOnly(today.Year, today.Month, 1);
            periodEnd = periodStart.AddMonths(1).AddDays(-1);
            normalizedYearMonth = periodStart.ToString("yyyy-MM");
            return true;
        }

        var trimmed = yearMonth.Trim();
        if (trimmed.Length == 7 &&
            trimmed[4] == '-' &&
            int.TryParse(trimmed[..4], out var year) &&
            int.TryParse(trimmed[5..7], out var month) &&
            year is >= 2000 and <= 2100 &&
            month is >= 1 and <= 12)
        {
            periodStart = new DateOnly(year, month, 1);
            periodEnd = periodStart.AddMonths(1).AddDays(-1);
            normalizedYearMonth = $"{year:D4}-{month:D2}";
            return true;
        }

        periodStart = default;
        periodEnd = default;
        normalizedYearMonth = string.Empty;
        return false;
    }
}

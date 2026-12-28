using System.Globalization;
using System.Text.RegularExpressions;

namespace JewelryStore.Web.Services.Common;

public static partial class ValidationHelpers
{
    public const decimal MaxMoney = 99_999_999_999_999_999.99m;

    [GeneratedRegex(@"^0[1-9][0-9]{8,9}$")]
    private static partial Regex NormalizedVietnamPhoneRegex();

    [GeneratedRegex(@"[0-9]+$")]
    private static partial Regex TrailingDigitsRegex();

    public static string NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var digits = new string(raw.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith("84", StringComparison.Ordinal) &&
            digits.Length is 11 or 12 &&
            digits[2] != '0')
        {
            digits = "0" + digits[2..];
        }

        return digits;
    }

    /// <summary>
    /// Phần số để so với số điện thoại khi tìm kiếm. Từ khóa có chữ là mã hoặc tên (ví dụ "NCC01"),
    /// không lấy phần số của nó để so với số điện thoại.
    /// </summary>
    public static string PhoneSearchDigits(string? keyword) =>
        keyword is null || keyword.Any(char.IsLetter) ? string.Empty : NormalizePhone(keyword);

    public static bool IsValidVietnamPhone(string? raw, bool required)
    {
        var trimmed = (raw ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return !required;
        }

        if (!HasValidPhoneFormat(trimmed))
        {
            return false;
        }

        var normalized = NormalizePhone(trimmed);
        return NormalizedVietnamPhoneRegex().IsMatch(normalized);
    }

    private static bool HasValidPhoneFormat(string trimmed)
    {
        if (!char.IsAsciiDigit(trimmed[^1]))
        {
            return false;
        }

        var inParens = false;
        var digitsInParens = 0;
        var parenGroups = 0;
        var hasPlus = false;
        char prev = '\0';

        for (var i = 0; i < trimmed.Length; i++)
        {
            var c = trimmed[i];
            if (char.IsAsciiDigit(c))
            {
                if (inParens)
                {
                    digitsInParens++;
                }
            }
            else if (c == '+')
            {
                if (hasPlus || !(i == 0 || (i == 1 && prev == '(')))
                {
                    return false;
                }

                if (i + 2 >= trimmed.Length || trimmed[i + 1] != '8' || trimmed[i + 2] != '4')
                {
                    return false;
                }

                hasPlus = true;
            }
            else if (c == '(')
            {
                if (inParens || parenGroups >= 1)
                {
                    return false;
                }

                if (i > 0 && prev is not (' ' or '-' or '.'))
                {
                    return false;
                }

                inParens = true;
                digitsInParens = 0;
            }
            else if (c == ')')
            {
                if (!inParens || digitsInParens == 0 || !char.IsAsciiDigit(prev))
                {
                    return false;
                }

                inParens = false;
                parenGroups++;
            }
            else if (c is ' ' or '-' or '.')
            {
                if (i == 0 || inParens || prev is ' ' or '-' or '.' or '(' or '+')
                {
                    return false;
                }
            }
            else
            {
                return false;
            }

            prev = c;
        }

        return !inParens;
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

    public static bool TryCalculateSellingPrice(decimal purchasePrice, decimal profitRate, out decimal sellingPrice)
    {
        if (purchasePrice < 0m || purchasePrice > MaxMoney || profitRate < 0m)
        {
            sellingPrice = 0m;
            return false;
        }

        try
        {
            sellingPrice = RoundMoney(checked(purchasePrice * (1m + profitRate)));
            return sellingPrice >= 0m && sellingPrice <= MaxMoney;
        }
        catch (OverflowException)
        {
            sellingPrice = 0m;
            return false;
        }
    }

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

    public static string GenerateNextCode(string prefix, IEnumerable<string> existingCodes, int padLength = 4, int maxLength = 20)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        if (padLength < 1 || maxLength <= prefix.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(maxLength), "Giới hạn độ dài mã không hợp lệ.");
        }

        long max = 0;
        foreach (var code in existingCodes)
        {
            var match = TrailingDigitsRegex().Match(code ?? string.Empty);
            if (match.Success &&
                long.TryParse(match.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
                number > max)
            {
                max = number;
            }
        }

        if (max == long.MaxValue)
        {
            throw new InvalidOperationException("Không thể sinh mã tiếp theo vì đã đạt giới hạn tối đa.");
        }

        var next = checked(max + 1);
        var candidate = prefix + next.ToString(CultureInfo.InvariantCulture).PadLeft(padLength, '0');
        if (candidate.Length > maxLength)
        {
            throw new InvalidOperationException("Mã tự sinh vượt quá độ dài tối đa cho phép.");
        }

        return candidate;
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
            char.IsAsciiDigit(trimmed[0]) &&
            char.IsAsciiDigit(trimmed[1]) &&
            char.IsAsciiDigit(trimmed[2]) &&
            char.IsAsciiDigit(trimmed[3]) &&
            char.IsAsciiDigit(trimmed[5]) &&
            char.IsAsciiDigit(trimmed[6]) &&
            int.TryParse(trimmed.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var year) &&
            int.TryParse(trimmed.AsSpan(5, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var month) &&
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

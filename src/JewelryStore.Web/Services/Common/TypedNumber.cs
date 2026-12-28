using System.Globalization;
using System.Text.RegularExpressions;

namespace JewelryStore.Web.Services.Common;

/// <summary>Đọc số người dùng gõ vào biểu mẫu, theo đúng cách web hiển thị: "100.000" là một trăm nghìn, "1,5" là một phẩy năm.</summary>
public static partial class TypedNumber
{
    [GeneratedRegex(@"^[1-9][0-9]{0,2}(\.[0-9]{3})+(,[0-9]+)?$")]
    private static partial Regex Grouped();

    public static bool TryParse(string? input, int scale, decimal max, out decimal value)
    {
        value = 0m;
        var text = (input ?? "").Trim();
        if (text.Length is 0 or > 32 || !text.All(c => char.IsAsciiDigit(c) || c is '.' or ',')) return false;
        if (Grouped().IsMatch(text))
        {
            // Số lượng có 3 chữ số thập phân: "1.500" có thể là 1500 hoặc 1,5 nên từ chối thay vì đoán.
            if (scale >= 3 && text.IndexOf('.') == text.Length - 4) return false;
            text = text.Replace(".", "");
        }
        return decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
            && value.Scale <= scale && value <= max;
    }
}

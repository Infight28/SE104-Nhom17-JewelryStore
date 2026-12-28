using System.Globalization;
using System.Text.RegularExpressions;

namespace JewelryStore.Web.Services.Common;

/// <summary>Đọc số người dùng gõ vào biểu mẫu, theo đúng cách web hiển thị: "100.000" là một trăm nghìn, "1,5" là một phẩy năm.</summary>
public static partial class TypedNumber
{
    [GeneratedRegex(@"^[1-9][0-9]{0,2}(\.[0-9]{3})+(,[0-9]+)?$")]
    private static partial Regex Grouped();

    [GeneratedRegex(@"^[0-9]+([.,][0-9]+)?$")]
    private static partial Regex Plain();

    public static bool TryParse(string? input, int scale, decimal max, out decimal value)
    {
        value = 0m;
        if (scale < 0) return false;
        var text = (input ?? "").Trim();
        if (text.Length is 0 or > 32) return false;

        if (Grouped().IsMatch(text))
        {
            // Số lượng có 3 chữ số thập phân: "1.500" có thể là 1500 hoặc 1,5 nên từ chối thay vì đoán.
            if (scale >= 3 && text.IndexOf('.') == text.Length - 4) return false;
            text = text.Replace(".", "");
        }
        else
        {
            if (!Plain().IsMatch(text)) return false;
            var dotIndex = text.IndexOf('.');
            // Chặn cả dạng có số 0 đứng trước hoặc 4+ chữ số trước dấu chấm với đúng 3 số sau dấu chấm ở scale >= 3 (như "01.500", "1000.500"), chỉ cho phép "0.xxx".
            if (scale >= 3 && dotIndex >= 0 && dotIndex == text.Length - 4 && !(dotIndex == 1 && text[0] == '0'))
                return false;
        }

        var normalized = text.Replace(',', '.');
        var sep = normalized.IndexOf('.');
        if (sep >= 0 && normalized.Length - sep - 1 > scale) return false;

        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
            && value >= 0m && value.Scale <= scale && value <= max;
    }
}

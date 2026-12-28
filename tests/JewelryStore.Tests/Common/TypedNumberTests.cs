using System.Globalization;
using JewelryStore.Web.Services.Common;
using Xunit;

namespace JewelryStore.Tests.Common;

public sealed class TypedNumberTests
{
    [Theory]
    [InlineData("100.000", 2, "100000")]
    [InlineData("100.500", 2, "100500")]
    [InlineData("1.000.000", 2, "1000000")]
    [InlineData("100.000,00", 2, "100000")]
    [InlineData(" 25.000,5 ", 2, "25000.5")]
    [InlineData("100000", 2, "100000")]
    [InlineData("60000.00", 2, "60000")]
    [InlineData("83999.99", 2, "83999.99")]
    [InlineData("100,5", 2, "100.5")]
    [InlineData("0", 2, "0")]
    [InlineData("1500", 3, "1500")]
    [InlineData("1,500", 3, "1.5")]
    [InlineData("0.125", 3, "0.125")]
    [InlineData("0.500", 3, "0.5")]
    [InlineData("1.234,5", 3, "1234.5")]
    [InlineData("1.234.567", 3, "1234567")]
    [InlineData("1.234.567,895", 3, "1234567.895")]
    public void Reads(string typed, int scale, string expected)
    {
        Assert.True(TypedNumber.TryParse(typed, scale, 1000000000m, out var value));
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), value);
    }

    [Theory]
    [InlineData("1.500", 3)]
    [InlineData("01.500", 3)]
    [InlineData("00.500", 3)]
    [InlineData("001.500", 3)]
    [InlineData("12.345", 3)]
    [InlineData("1000.500", 3)]
    [InlineData(".5", 2)]
    [InlineData("5.", 2)]
    [InlineData(",5", 2)]
    [InlineData("5,", 2)]
    [InlineData(".5", 3)]
    [InlineData("5.", 3)]
    [InlineData(",5", 3)]
    [InlineData("5,", 3)]
    [InlineData(".", 2)]
    [InlineData(",", 2)]
    [InlineData("100.000,", 2)]
    [InlineData("100.000.", 2)]
    [InlineData("100.000,000", 2)]
    [InlineData("100,000", 2)]
    [InlineData("100,123", 2)]
    [InlineData("5750000.123", 2)]
    [InlineData("0.500", 2)]
    [InlineData("1000.000", 2)]
    [InlineData("1.00.000", 2)]
    [InlineData("1,000,000", 2)]
    [InlineData("100.000.00", 2)]
    [InlineData("0.0001", 3)]
    [InlineData("-1", 2)]
    [InlineData("1e5", 2)]
    [InlineData("1 000", 2)]
    [InlineData("", 2)]
    [InlineData(null, 2)]
    [InlineData("1000.000.001", 2)]
    [InlineData("1.000.000.001", 2)]
    [InlineData("1", -1)]
    public void Rejects(string? typed, int scale) => Assert.False(TypedNumber.TryParse(typed, scale, 1000000000m, out _));
}

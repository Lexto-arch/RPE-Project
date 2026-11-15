namespace PosSystem.Tests;

public class UnitTest1
{
    [Theory]
    [InlineData(100.0, 100.0, 0.0)]
    [InlineData(150.0, 200.0, 50.0)]
    [InlineData(285.50, 300.0, 14.50)]
    [InlineData(500.0, 1000.0, 500.0)]
    public void CalculateChange_ReturnsCorrectAmount(double total, double paid, double expectedChange)
    {
        decimal decTotal = (decimal)total;
        decimal decPaid = (decimal)paid;
        decimal change = decPaid >= decTotal ? (decPaid - decTotal) : 0M;

        Assert.Equal((decimal)expectedChange, change);
    }

    [Theory]
    [InlineData(100.0, 0.0, 100.0)]
    [InlineData(100.0, 15.0, 85.0)]
    [InlineData(200.0, 10.0, 180.0)]
    [InlineData(50.0, 100.0, 0.0)]
    [InlineData(80.0, 25.0, 60.0)]
    public void CalculateTotalWithDiscountPercentage_ReturnsCorrectAmount(double subtotal, double percent, double expectedTotal)
    {
        decimal decSubtotal = (decimal)subtotal;
        decimal decPercent = (decimal)percent;
        decimal discountAmount = Math.Round(decSubtotal * (decPercent / 100M), 2);
        decimal total = Math.Max(0, decSubtotal - discountAmount);

        Assert.Equal((decimal)expectedTotal, total);
    }
}


using PayLedger.Domain.Exceptions;
using PayLedger.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace PayLedger.UnitTests.Domain;

public class MoneyTests
{
    [Fact]
    public void FromRands_ValidAmount_StoresCents()
    {
        // Arrange + Act
        var money = Money.FromRands(150.25m);

        // Assert
        money.Cents.ShouldBe(15025);
        money.Currency.ShouldBe("ZAR");
    }

    [Fact]
    public void FromCents_Negative_Throws()
    {
        Should.Throw<DomainException>(() => Money.FromCents(-1));
    }

    [Fact]
    public void FromRands_MoreThanTwoDecimals_Throws()
    {
        Should.Throw<DomainException>(() => Money.FromRands(10.555m));
    }

    [Theory]
    [InlineData("")]
    [InlineData("RAND")]
    [InlineData("ZA")]
    public void FromCents_InvalidCurrency_Throws(string currency)
    {
        Should.Throw<DomainException>(() => Money.FromCents(100, currency));
    }

    [Fact]
    public void FromCents_LowerCaseCurrency_IsNormalised()
    {
        Money.FromCents(100, "zar").Currency.ShouldBe("ZAR");
    }

    [Fact]
    public void Add_SameCurrency_ReturnsSum()
    {
        var total = Money.FromCents(1000).Add(Money.FromCents(250));

        total.ShouldBe(Money.FromCents(1250)); // records compare by value
    }

    [Fact]
    public void Add_DifferentCurrency_Throws()
    {
        Should.Throw<DomainException>(() => Money.FromCents(100, "ZAR").Add(Money.FromCents(100, "USD")));
    }

    [Fact]
    public void Subtract_MoreThanAvailable_Throws()
    {
        Should.Throw<DomainException>(() => Money.FromCents(100).Subtract(Money.FromCents(101)));
    }

    [Theory]
    [InlineData(15025, "ZAR 150.25")]
    [InlineData(5, "ZAR 0.05")]
    [InlineData(0, "ZAR 0.00")]
    public void ToString_FormatsRandsAndCents(long cents, string expected)
    {
        Money.FromCents(cents).ToString().ShouldBe(expected);
    }
}
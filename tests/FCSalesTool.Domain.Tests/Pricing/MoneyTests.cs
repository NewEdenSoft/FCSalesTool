using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Tests.Pricing;

public sealed class MoneyTests
{
    [Fact]
    public void Adds_amounts_in_the_same_currency()
    {
        var sum = new Money(14.95m, Currency.EUR) + new Money(0.10m, Currency.EUR);

        Assert.Equal(new Money(15.05m, Currency.EUR), sum);
    }

    [Fact]
    public void Adding_different_currencies_throws()
    {
        var euros = new Money(10m, Currency.EUR);
        var dollars = new Money(10m, Currency.USD);

        Assert.Throws<CurrencyMismatchException>(() => euros + dollars);
    }

    [Fact]
    public void Subtracting_a_larger_amount_gives_a_negative_difference()
    {
        var difference = new Money(315m, Currency.USD) - new Money(432m, Currency.USD);

        Assert.Equal(new Money(-117m, Currency.USD), difference);
    }

    [Fact]
    public void Subtracting_different_currencies_throws()
    {
        var euros = new Money(10m, Currency.EUR);
        var dollars = new Money(10m, Currency.USD);

        Assert.Throws<CurrencyMismatchException>(() => euros - dollars);
    }

    [Fact]
    public void Multiplies_by_a_scalar_on_either_side()
    {
        var price = new Money(14.95m, Currency.EUR);

        Assert.Equal(new Money(44.85m, Currency.EUR), price * 3);
        Assert.Equal(new Money(44.85m, Currency.EUR), 3 * price);
    }

    [Fact]
    public void Keeps_full_precision()
    {
        var discounted = new Money(14.95m, Currency.USD) * 0.333m;

        Assert.Equal(new Money(4.97835m, Currency.USD), discounted);
    }

    [Theory]
    [InlineData(9.99, 10.00, true, true, false, false)]
    [InlineData(10.00, 9.99, false, false, true, true)]
    [InlineData(10.00, 10.00, false, true, false, true)]
    public void Compares_amounts_in_the_same_currency(
        double left, double right, bool less, bool lessOrEqual, bool greater, bool greaterOrEqual)
    {
        var a = new Money((decimal)left, Currency.EUR);
        var b = new Money((decimal)right, Currency.EUR);

        Assert.Equal(less, a < b);
        Assert.Equal(lessOrEqual, a <= b);
        Assert.Equal(greater, a > b);
        Assert.Equal(greaterOrEqual, a >= b);
    }

    [Fact]
    public void Sorts_from_cheapest_to_most_expensive()
    {
        Money[] prices = [new(19.99m, Currency.USD), new(4.99m, Currency.USD), new(9.99m, Currency.USD)];

        Assert.Equal(
            [new(4.99m, Currency.USD), new(9.99m, Currency.USD), new(19.99m, Currency.USD)],
            prices.Order());
        Assert.Equal(new Money(4.99m, Currency.USD), prices.Min());
    }

    [Fact]
    public void Ordering_different_currencies_throws()
    {
        var euros = new Money(10m, Currency.EUR);
        var dollars = new Money(12m, Currency.USD);

        Assert.Throws<CurrencyMismatchException>(() => euros < dollars);
        Assert.Throws<CurrencyMismatchException>(() => euros <= dollars);
        Assert.Throws<CurrencyMismatchException>(() => euros > dollars);
        Assert.Throws<CurrencyMismatchException>(() => euros >= dollars);
        Assert.Throws<CurrencyMismatchException>(() => euros.CompareTo(dollars));
    }

    [Fact]
    public void The_same_amount_in_different_currencies_is_not_equal()
    {
        Assert.NotEqual(new Money(10m, Currency.EUR), new Money(10m, Currency.USD));
    }
}

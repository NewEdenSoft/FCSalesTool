namespace FCSalesTool.Domain.Pricing;

/// <summary>An amount in one currency: real money, or PLEX.</summary>
/// <remarks>
/// Amounts keep full <see cref="decimal"/> precision: arithmetic and storage never round.
/// Round only for display (docs/PLAN.md §2.2). Negative amounts are valid, for price differences.
/// </remarks>
public sealed record Money(decimal Amount, Currency Currency) : IComparable<Money>
{
    public static Money operator +(Money left, Money right)
    {
        RequireSameCurrency(left, right);
        return left with { Amount = left.Amount + right.Amount };
    }

    public static Money operator -(Money left, Money right)
    {
        RequireSameCurrency(left, right);
        return left with { Amount = left.Amount - right.Amount };
    }

    public static Money operator *(Money money, decimal factor) =>
        money with { Amount = money.Amount * factor };

    public static Money operator *(decimal factor, Money money) => money * factor;

    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;

    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;

    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;

    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;

    /// <summary>Orders by amount; any amount comes after <c>null</c>.</summary>
    public int CompareTo(Money? other)
    {
        if (other is null)
        {
            return 1;
        }

        RequireSameCurrency(this, other);
        return Amount.CompareTo(other.Amount);
    }

    private static void RequireSameCurrency(Money left, Money right)
    {
        if (left.Currency != right.Currency)
        {
            throw new CurrencyMismatchException(left.Currency, right.Currency);
        }
    }
}

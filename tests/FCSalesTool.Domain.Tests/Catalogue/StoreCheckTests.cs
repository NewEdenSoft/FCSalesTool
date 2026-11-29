using FCSalesTool.Domain.Catalogue;

namespace FCSalesTool.Domain.Tests.Catalogue;

public sealed class StoreCheckTests
{
    private static readonly DateTimeOffset Noon = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_check_records_which_store_was_confirmed_and_when()
    {
        var check = new StoreCheck(Store.NewEdenStore, Noon);

        Assert.Equal(
            (Store.NewEdenStore, Noon, (Guid?)null),
            (check.Store, check.CheckedAt, check.CheckedBy));
    }

    [Fact]
    public void A_check_can_name_the_admin_who_confirmed_it()
    {
        var admin = Guid.NewGuid();

        var check = new StoreCheck(Store.AccountStore, Noon, checkedBy: admin);

        Assert.Equal(admin, check.CheckedBy);
    }

    [Fact]
    public void The_time_of_a_check_is_kept_in_utc()
    {
        var twoHoursAhead = new DateTimeOffset(2026, 11, 28, 14, 0, 0, TimeSpan.FromHours(2));

        var check = new StoreCheck(Store.AccountStore, twoHoursAhead);

        // Compared as text: two DateTimeOffsets for the same instant are equal whatever their offsets.
        Assert.Equal("2026-11-28T12:00:00.0000000+00:00", check.CheckedAt.ToString("O"));
    }
}

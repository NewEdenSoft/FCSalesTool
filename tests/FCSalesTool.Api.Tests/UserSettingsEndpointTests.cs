using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

namespace FCSalesTool.Api.Tests;

public sealed class UserSettingsEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Path = "/api/me/settings";

    private static CancellationToken Ct => TestApi.Ct;

    [Fact]
    public async Task A_user_who_never_saved_gets_the_built_in_defaults()
    {
        using var client = await SignedInClient();

        var settings = await Read(client);

        Assert.Equal(new Settings("USD", 1, 12, 0), settings);
    }

    [Fact]
    public async Task Saved_settings_follow_the_user_to_another_device()
    {
        var email = TestApi.NewEmail();
        using var desktop = await SignedInClient(email);

        var response = await Save(desktop, new { currency = "EUR", accountCount = 3, months = 24, plexOnHand = 1200 });

        var expected = new Settings("EUR", 3, 24, 1200);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expected, await response.Content.ReadFromJsonAsync<Settings>(Ct));

        using var phone = factory.CreateBrowserClient();
        var login = await phone.Post("/api/auth/login", new { email, password = TestApi.Password, rememberMe = false });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(expected, await Read(phone));
    }

    [Fact]
    public async Task Each_user_reads_and_replaces_only_their_own_settings()
    {
        using var first = await SignedInClient();
        using var second = await SignedInClient();

        await Save(first, new { currency = "EUR", accountCount = 3, months = 24, plexOnHand = 1200 });
        Assert.Equal(new Settings("USD", 1, 12, 0), await Read(second));

        await Save(second, new { currency = "USD", accountCount = 7, months = 3, plexOnHand = 50 });
        Assert.Equal(new Settings("EUR", 3, 24, 1200), await Read(first));

        await Save(first, new { currency = "USD", accountCount = 2, months = 6, plexOnHand = 0 });
        Assert.Equal(new Settings("USD", 2, 6, 0), await Read(first));
        Assert.Equal(new Settings("USD", 7, 3, 50), await Read(second));
    }

    [Fact]
    public async Task Anonymous_requests_are_unauthorized()
    {
        using var client = factory.CreateBrowserClient();

        var read = await client.GetAsync(Path, Ct);
        var save = await Save(client, new { currency = "EUR", accountCount = 3, months = 24, plexOnHand = 0 });

        Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, save.StatusCode);
    }

    [Theory]
    [InlineData("currency", "null")]
    [InlineData("currency", "\"GBP\"")]
    [InlineData("currency", "\"PLEX\"")]
    [InlineData("currency", "\"usd\"")]
    [InlineData("currency", "\"1\"")]
    [InlineData("accountCount", "null")]
    [InlineData("accountCount", "0")]
    [InlineData("accountCount", "-1")]
    [InlineData("accountCount", "51")]
    [InlineData("accountCount", "1.5")]
    [InlineData("months", "null")]
    [InlineData("months", "0")]
    [InlineData("months", "-12")]
    [InlineData("months", "37")]
    [InlineData("months", "2.5")]
    [InlineData("plexOnHand", "null")]
    [InlineData("plexOnHand", "-1")]
    [InlineData("plexOnHand", "0.5")]
    [InlineData("plexOnHand", "1000000001")]
    [InlineData("plexOnHand", "10000000000")]
    public async Task Invalid_values_are_rejected_with_a_reason_and_nothing_is_saved(string field, string value)
    {
        using var client = await SignedInClient();
        var body = new JsonObject
        {
            ["currency"] = "EUR",
            ["accountCount"] = 3,
            ["months"] = 24,
            ["plexOnHand"] = 1200,
        };
        body[field] = JsonNode.Parse(value);

        var response = await Save(client, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await response.FieldErrors(field));
        Assert.Equal(new Settings("USD", 1, 12, 0), await Read(client));
    }

    [Fact]
    public async Task Every_invalid_field_is_reported_at_once()
    {
        using var client = await SignedInClient();

        var response = await Save(client, new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotEmpty(await response.FieldErrors("currency"));
        Assert.NotEmpty(await response.FieldErrors("accountCount"));
        Assert.NotEmpty(await response.FieldErrors("months"));
        Assert.NotEmpty(await response.FieldErrors("plexOnHand"));
    }

    [Theory]
    [InlineData("USD", 1, 1, 0)]
    [InlineData("EUR", 50, 36, 1_000_000_000)]
    public async Task The_limits_themselves_are_accepted(string currency, int accountCount, int months, int plexOnHand)
    {
        using var client = await SignedInClient();

        var response = await Save(client, new { currency, accountCount, months, plexOnHand });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new Settings(currency, accountCount, months, plexOnHand), await Read(client));
    }

    [Theory]
    [InlineData("""{ "currency": "EUR", "accountCount": "many", "months": 1, "plexOnHand": 0 }""")]
    [InlineData("not json")]
    [InlineData("")]
    public async Task A_body_that_cannot_be_read_is_a_bad_request_problem(string body)
    {
        using var client = await SignedInClient();

        var response = await client.PutAsync(Path, new StringContent(body, Encoding.UTF8, "application/json"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private async Task<HttpClient> SignedInClient(string? email = null)
    {
        var client = factory.CreateBrowserClient();
        await client.SignUpAndSignIn(factory, email ?? TestApi.NewEmail());
        return client;
    }

    private static Task<HttpResponseMessage> Save(HttpClient client, object settings) =>
        client.PutAsJsonAsync(Path, settings, Ct);

    private static async Task<Settings> Read(HttpClient client) =>
        (await client.GetFromJsonAsync<Settings>(Path, Ct))!;

    /// <summary>The JSON shape the API promises, independent of its own DTO.</summary>
    private sealed record Settings(string Currency, int AccountCount, int Months, int PlexOnHand);
}

using FCSalesTool.Domain.Catalogue;

namespace FCSalesTool.Domain.Tests.Catalogue;

public sealed class ProductTests
{
    [Fact]
    public void A_product_is_sold_in_one_store_with_its_contents()
    {
        var product = new Product(
            "omega-1-month-plex",
            "1 month Omega + 100 PLEX",
            Store.AccountStore,
            ProductKind.Bundle,
            [ProductContent.Of(ContentType.OmegaDays, 30), ProductContent.Of(ContentType.Plex, 100)]);

        Assert.Equal("omega-1-month-plex", product.Slug);
        Assert.Equal("1 month Omega + 100 PLEX", product.Name);
        Assert.Equal(Store.AccountStore, product.Store);
        Assert.Equal(ProductKind.Bundle, product.Kind);
        Assert.Equal(
            [(ContentType.OmegaDays, 30), (ContentType.Plex, 100)],
            product.Contents.Select(c => (c.ContentType, c.Quantity)));
        Assert.True(product.IsActive);
        Assert.Null(product.PurchaseLimitPerAccount);
    }

    [Fact]
    public void A_starter_pack_can_be_limited_per_account()
    {
        var product = new Product(
            "starter-pack",
            "Starter Pack",
            Store.AccountStore,
            ProductKind.StarterPack,
            [ProductContent.Of(ContentType.OmegaDays, 30)],
            purchaseLimitPerAccount: 1);

        Assert.Equal(1, product.PurchaseLimitPerAccount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_purchase_limit_allows_at_least_one(int limit)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewProduct(purchaseLimitPerAccount: limit));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Omega")]
    [InlineData("omega 1 month")]
    [InlineData("-omega")]
    [InlineData("omega--1")]
    [InlineData("omega-1\n")]
    public void A_slug_is_lowercase_words_joined_by_single_hyphens(string slug)
    {
        Assert.Throws<ArgumentException>(() => NewProduct(slug: slug));
    }

    [Fact]
    public void A_slug_and_a_name_have_a_maximum_length()
    {
        var longestSlug = new string('a', Product.SlugMaxLength);
        var longestName = new string('a', Product.NameMaxLength);

        Assert.Equal(longestSlug, NewProduct(slug: longestSlug, name: longestName).Slug);
        Assert.Throws<ArgumentException>(() => NewProduct(slug: longestSlug + "a"));
        Assert.Throws<ArgumentException>(() => NewProduct(name: longestName + "a"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_product_needs_a_name(string name)
    {
        Assert.Throws<ArgumentException>(() => NewProduct(name: name));
    }

    [Fact]
    public void A_name_is_trimmed()
    {
        Assert.Equal("1 month Omega", NewProduct(name: "  1 month Omega ").Name);
    }

    [Fact]
    public void A_product_needs_contents()
    {
        Assert.Throws<ArgumentException>(
            () => new Product("empty-pack", "Empty pack", Store.AccountStore, ProductKind.Other, []));
    }

    [Fact]
    public void Changing_the_list_it_was_made_from_does_not_change_a_products_contents()
    {
        List<ProductContent> contents = [ProductContent.Of(ContentType.OmegaDays, 30)];
        var product = new Product("omega-1-month", "1 month Omega", Store.AccountStore, ProductKind.OmegaSub, contents);

        contents.Add(ProductContent.Of(ContentType.Plex, 500));

        Assert.Single(product.Contents);
    }

    private static Product NewProduct(
        string slug = "omega-1-month", string name = "1 month Omega", int? purchaseLimitPerAccount = null) =>
        new(slug, name, Store.AccountStore, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)], purchaseLimitPerAccount);
}

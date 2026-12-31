namespace ShopApiAggregator.Domain.Offers;

/// <summary>The shop systems we can read.</summary>
public enum ShopKind
{
    /// <summary>A shop that runs on Shopify.</summary>
    Shopify,

    /// <summary>A shop that runs on WooCommerce.</summary>
    WooCommerce
}

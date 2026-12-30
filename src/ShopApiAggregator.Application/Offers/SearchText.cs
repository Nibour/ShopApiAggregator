namespace ShopApiAggregator.Application.Offers;

/// <summary>Prepares the text users search for.</summary>
internal static class SearchText
{
    /// <summary>Removes differences in letter case and spaces, which don't change what is searched for.</summary>
    /// <param name="search">The text as the user wrote it.</param>
    /// <returns>The text in lower case, with single spaces between words.</returns>
    /// <remarks>Equal searches then share one cached result instead of each asking the shops again.</remarks>
    public static string Normalise(string search) =>
        string.Join(' ', search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
}

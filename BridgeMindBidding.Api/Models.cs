using System.Text.Json.Serialization;

namespace BridgeMindBidding.Api;

/// <summary>
/// Body of POST /suggest-bid. Only deal and vulnerable are mandatory; the bidding-system and
/// convention fields fall back to the library default when omitted, so a request written
/// before conventions existed keeps its exact previous meaning.
/// </summary>
public sealed class SuggestBidRequest
{
    [JsonPropertyName("deal")]
    public string? Deal { get; set; }

    [JsonPropertyName("vulnerable")]
    public string? Vulnerable { get; set; }

    [JsonPropertyName("auction")]
    public string? Auction { get; set; }

    [JsonPropertyName("bidSystemNS")]
    public string? BidSystemNS { get; set; }

    [JsonPropertyName("bidSystemEW")]
    public string? BidSystemEW { get; set; }

    /// <summary>
    /// Optional convention identifiers for North/South, comma separated. Recognised values
    /// are "Cappelletti" (alias "Hamilton") and "ModifiedCappelletti". The two are mutually
    /// exclusive and are rejected together with a 400; an unrecognised token is also a 400,
    /// never a silent fallback. Omitted or null means no optional conventions.
    /// </summary>
    [JsonPropertyName("conventionsNS")]
    public string? ConventionsNS { get; set; }

    /// <summary>Optional convention identifiers for East/West. See <see cref="ConventionsNS"/>.</summary>
    [JsonPropertyName("conventionsEW")]
    public string? ConventionsEW { get; set; }
}

public sealed record HealthResponse(
    [property: JsonPropertyName("status")] string Status);

public sealed record BidResponse(
    [property: JsonPropertyName("bid")] string Bid);

public sealed record ErrorResponse(
    [property: JsonPropertyName("error")] string Error);

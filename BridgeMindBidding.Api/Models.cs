using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using BridgeBidding;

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

// ── GET /bidding-options ────────────────────────────────────────────────────────────────
// The machine-readable half of the cross-repository contract.  A front end (or the Live
// Coach) reads the vocabulary from here instead of hard-coding identifiers, so the two can
// never drift: every field below is derived from BridgeBidding.BiddingIdentifiers, which is
// the same registry POST /suggest-bid validates against.  Nothing in this shape is
// hand-written twice - see BiddingOptionsResponse.Build.

/// <summary>One bidding system this build recognises.</summary>
/// <param name="Id">Canonical identifier, the exact string to send as bidSystemNS/bidSystemEW.</param>
/// <param name="Aliases">Other accepted spellings; each resolves to <see cref="Id"/>.</param>
/// <param name="Selectable">False when the token is accepted on input but must not be offered as a choice.</param>
/// <param name="Support">"full" or "partial". Partial still returns a legal call everywhere.</param>
/// <param name="UnsupportedContinuations">Named positions that are NOT part of the agreement.</param>
/// <param name="Note">Why a non-selectable token exists, or null.</param>
public sealed record SystemDescriptor(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("aliases")] IReadOnlyList<string> Aliases,
    [property: JsonPropertyName("selectable")] bool Selectable,
    [property: JsonPropertyName("support")] string Support,
    [property: JsonPropertyName("unsupportedContinuations")] IReadOnlyList<string> UnsupportedContinuations,
    [property: JsonPropertyName("note")] string? Note);

/// <summary>One optional convention this build recognises.</summary>
public sealed record ConventionDescriptor(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("aliases")] IReadOnlyList<string> Aliases,
    [property: JsonPropertyName("selectable")] bool Selectable,
    [property: JsonPropertyName("support")] string Support,
    [property: JsonPropertyName("incompatibleWith")] IReadOnlyList<string> IncompatibleWith,
    [property: JsonPropertyName("unsupportedContinuations")] IReadOnlyList<string> UnsupportedContinuations);

/// <summary>A token that is refused with a 400, and why.</summary>
public sealed record RejectedTokenDescriptor(
    [property: JsonPropertyName("token")] string Token,
    [property: JsonPropertyName("reason")] string Reason);

/// <summary>What explanation text exists, in which languages, and whether it reaches the wire.</summary>
public sealed record ExplanationsDescriptor(
    [property: JsonPropertyName("languages")] IReadOnlyList<string> Languages,
    [property: JsonPropertyName("onSuggestBidResponse")] bool OnSuggestBidResponse,
    [property: JsonPropertyName("note")] string Note);

public sealed record BiddingOptionsResponse(
    [property: JsonPropertyName("systems")] IReadOnlyList<SystemDescriptor> Systems,
    [property: JsonPropertyName("conventions")] IReadOnlyList<ConventionDescriptor> Conventions,
    [property: JsonPropertyName("rejectedTokens")] IReadOnlyList<RejectedTokenDescriptor> RejectedTokens,
    [property: JsonPropertyName("explanations")] ExplanationsDescriptor Explanations)
{
    /// <summary>
    /// Builds the descriptor from the registry alone.  Adding a system or convention to
    /// BiddingIdentifiers is enough for it to appear here; there is no second list to update.
    /// </summary>
    public static BiddingOptionsResponse Build() => new(
        BiddingIdentifiers.SelectableSystems
            .Select(id => new SystemDescriptor(
                id,
                BiddingIdentifiers.AliasesForSystem(id),
                Selectable: true,
                SupportForSystem(id),
                BiddingIdentifiers.UnsupportedContinuationsForSystem(id),
                Note: null))
            .ToList(),
        // Distinct canonical conventions only: Conventions also carries aliases, and an alias is
        // listed under the identifier it resolves to rather than as an entry of its own.
        BiddingIdentifiers.Conventions
            .Select(BiddingIdentifiers.CanonicalConvention)
            .Distinct(StringComparer.Ordinal)
            .Select(id => new ConventionDescriptor(
                id,
                BiddingIdentifiers.AliasesForConvention(id),
                Selectable: true,
                SupportForConvention(id),
                BiddingIdentifiers.IncompatibleWith(id),
                BiddingIdentifiers.UnsupportedContinuationsForConvention(id)))
            .ToList(),
        BiddingIdentifiers.RejectedTokens
            .Select(r => new RejectedTokenDescriptor(r.Token, r.Reason))
            .ToList(),
        new ExplanationsDescriptor(
            Languages: new[] { "en" },
            OnSuggestBidResponse: false,
            Note: "POST /suggest-bid answers with {\"bid\":\"...\"} only. English alert, announce and " +
                  "convention text is produced inside the engine (BridgeBidding.UserText, surfaced as " +
                  "CallAnnotation) but is not on the wire yet, and no Greek explanation text exists " +
                  "anywhere in the engine. A caller must not present an explanation it did not receive."));

    private static string SupportForSystem(string canonicalSystemId) =>
        BiddingIdentifiers.SupportForSystem(canonicalSystemId).ToString().ToLowerInvariant();

    private static string SupportForConvention(string canonicalConventionId) =>
        BiddingIdentifiers.SupportForConvention(canonicalConventionId).ToString().ToLowerInvariant();
}

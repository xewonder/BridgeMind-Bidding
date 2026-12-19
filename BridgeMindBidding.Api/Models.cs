using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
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

    /// <summary>
    /// OPTIONAL CAPABILITY, off by default.  Declared as <see cref="JsonElement"/> rather than
    /// <c>bool?</c> so the endpoint can distinguish "absent" and "false" (both mean the legacy
    /// bid-only response) from "present but not a boolean" (a 400 naming the field).  A <c>bool?</c>
    /// would turn <c>"explain":"yes"</c> into a generic deserialization failure whose message says
    /// the body is not a JSON object - which is not what is wrong with it.
    ///
    /// When true, the response keeps <c>bid</c> and adds a closed <c>explain</c> object - see
    /// <see cref="BidExplanation"/>.  When absent or false the response is byte-identical to the
    /// one this endpoint returned before the field existed.
    /// </summary>
    [JsonPropertyName("explain")]
    public JsonElement? Explain { get; set; }

    /// <summary>
    /// True only for an explicit boolean <c>true</c>.  Anything else - absent, null, false, or a
    /// non-boolean the caller must be told about - is not an opt-in.
    /// </summary>
    public bool ExplainRequested => Explain is { ValueKind: JsonValueKind.True };

    /// <summary>
    /// True when the field is present and is NOT a JSON boolean.  Null is treated as absent, which
    /// is what every other optional field on this body already does.
    /// </summary>
    public bool ExplainIsNotBoolean =>
        Explain is { } e && e.ValueKind is not (JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null);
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
/// <param name="SupportDerivedFrom">Where <see cref="Support"/> comes from. Never a constant.</param>
/// <param name="ReportedGapCount">How many positions the engine says it does not bid.</param>
/// <param name="ReportedGapSource">The engine member the gap list is read from.</param>
/// <param name="UnsupportedContinuations">Named positions that are NOT part of the agreement.</param>
/// <param name="Note">Why a non-selectable token exists, or null.</param>
public sealed record SystemDescriptor(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("aliases")] IReadOnlyList<string> Aliases,
    [property: JsonPropertyName("selectable")] bool Selectable,
    [property: JsonPropertyName("support")] string Support,
    [property: JsonPropertyName("supportDerivedFrom")] string SupportDerivedFrom,
    [property: JsonPropertyName("reportedGapCount")] int ReportedGapCount,
    [property: JsonPropertyName("reportedGapSource")] string ReportedGapSource,
    [property: JsonPropertyName("unsupportedContinuations")] IReadOnlyList<string> UnsupportedContinuations,
    [property: JsonPropertyName("note")] string? Note);

/// <summary>One optional convention this build recognises.</summary>
/// <param name="TriggerScope">
/// Which auctions the convention is the agreement for, and which it is not.  Null for an
/// identifier that has no scope to publish.  This is the field that stops a consumer inferring
/// scope from the absence of a rule: a 1NT overcall, a 2NT opening and a strong-club opening are
/// all named here as non-triggers, and the engine does not fire there.
/// </param>
public sealed record ConventionDescriptor(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("aliases")] IReadOnlyList<string> Aliases,
    [property: JsonPropertyName("selectable")] bool Selectable,
    [property: JsonPropertyName("support")] string Support,
    [property: JsonPropertyName("supportDerivedFrom")] string SupportDerivedFrom,
    [property: JsonPropertyName("reportedGapCount")] int ReportedGapCount,
    [property: JsonPropertyName("reportedGapSource")] string ReportedGapSource,
    [property: JsonPropertyName("incompatibleWith")] IReadOnlyList<string> IncompatibleWith,
    [property: JsonPropertyName("unsupportedContinuations")] IReadOnlyList<string> UnsupportedContinuations,
    [property: JsonPropertyName("triggerScope")] TriggerScopeDescriptor? TriggerScope,
    [property: JsonPropertyName("fundamentals")] ConventionFundamentalsDescriptor? Fundamentals);

/// <summary>The engine's own statement of which auctions a convention covers.</summary>
public sealed record TriggerScopeDescriptor(
    [property: JsonPropertyName("conditions")] IReadOnlyList<string> Conditions,
    [property: JsonPropertyName("triggersOn")] IReadOnlyList<string> TriggersOn,
    [property: JsonPropertyName("doesNotTriggerOn")] IReadOnlyList<string> DoesNotTriggerOn,
    [property: JsonPropertyName("evaluatedBy")] string EvaluatedBy,
    [property: JsonPropertyName("reportedBy")] string ReportedBy);

/// <summary>
/// The engine's measured per-position completeness claim for one convention.
///
/// THIS IS THE FIELD THAT MAKES AVAILABILITY LIVE RATHER THAN PINNED. A front end used to have to
/// carry its own copy of "is every position this agreement can reach actually modelled", because
/// the only completeness signal on this wire was <c>support</c>, and <c>support</c> is derived from
/// the gap list - so an agreement with two legitimate SCOPE exclusions reports <c>partial</c>
/// forever and can never answer the question. Here the two facts are separated and both are
/// computed by the engine: <c>complete</c> replays the reachable-position table through the same
/// gate <c>POST /suggest-bid</c> bids through, and <c>scopeExclusions</c> names what the pair never
/// agreed rather than what this build cannot do.
///
/// Null on a descriptor the engine makes no claim for. Absent and <c>complete: false</c> are
/// deliberately DIFFERENT statements, and a consumer must treat absent as no claim at all.
/// </summary>
/// <param name="Complete">True only when every reachable position named a modelled position.</param>
/// <param name="Modelled">Position names the replay produced, in table order.</param>
/// <param name="Unmodelled">Rows the replay could not name. Non-empty forces <see cref="Complete"/> false.</param>
/// <param name="ScopeExclusions">Positions outside the agreement by design, not gaps in it.</param>
/// <param name="ReachablePositionCount">Size of the table the claim was measured over.</param>
/// <param name="MeasuredBy">The engine member that computed it, so a reader can verify rather than trust.</param>
public sealed record ConventionFundamentalsDescriptor(
    [property: JsonPropertyName("complete")] bool Complete,
    [property: JsonPropertyName("modelled")] IReadOnlyList<string> Modelled,
    [property: JsonPropertyName("unmodelled")] IReadOnlyList<string> Unmodelled,
    [property: JsonPropertyName("scopeExclusions")] IReadOnlyList<string> ScopeExclusions,
    [property: JsonPropertyName("reachablePositionCount")] int ReachablePositionCount,
    [property: JsonPropertyName("measuredBy")] string MeasuredBy);

/// <summary>A token that is refused with a 400, and why.</summary>
public sealed record RejectedTokenDescriptor(
    [property: JsonPropertyName("token")] string Token,
    [property: JsonPropertyName("reason")] string Reason);

/// <summary>What explanation text exists, in which languages, and whether it reaches the wire.</summary>
/// <param name="OnSuggestBidResponse">
/// Whether the DEFAULT POST /suggest-bid response carries explanation text.  False, and it stays
/// false: the default response is <c>{"bid":"..."}</c> only.  Explanation text reaches the wire
/// only through the opt-in described by <see cref="OptIn"/>.
/// </param>
public sealed record ExplanationsDescriptor(
    [property: JsonPropertyName("languages")] IReadOnlyList<string> Languages,
    [property: JsonPropertyName("onSuggestBidResponse")] bool OnSuggestBidResponse,
    [property: JsonPropertyName("optIn")] ExplainOptInDescriptor OptIn,
    [property: JsonPropertyName("note")] string Note);

/// <summary>How a caller asks for an explanation, and exactly what it then receives.</summary>
/// <param name="ResponseShape">
/// The CLOSED set of fields the expanded response may contain.  Published so a consumer can
/// validate against it, and pinned by test so the endpoint cannot grow a field nobody documented.
/// </param>
public sealed record ExplainOptInDescriptor(
    [property: JsonPropertyName("endpoint")] string Endpoint,
    [property: JsonPropertyName("requestField")] string RequestField,
    [property: JsonPropertyName("requestFieldType")] string RequestFieldType,
    [property: JsonPropertyName("nonBooleanIsRejectedWith")] int NonBooleanIsRejectedWith,
    [property: JsonPropertyName("legacyResponseWhenOmittedOrFalse")] string LegacyResponseWhenOmittedOrFalse,
    [property: JsonPropertyName("legacyResponseIsByteIdentical")] bool LegacyResponseIsByteIdentical,
    [property: JsonPropertyName("responseShape")] IReadOnlyList<string> ResponseShape,
    [property: JsonPropertyName("note")] string Note);

/// <summary>
/// The four capability words this service uses.  They are NOT synonyms and a consumer that
/// collapses them will over-claim: an agreement can be selected and still not apply to this
/// auction, and it can apply and still not be supported at this call.
/// </summary>
public sealed record CapabilityTermDescriptor(
    [property: JsonPropertyName("term")] string Term,
    [property: JsonPropertyName("meaning")] string Meaning,
    [property: JsonPropertyName("reportedOn")] string ReportedOn);

public sealed record CapabilityModelDescriptor(
    [property: JsonPropertyName("terms")] IReadOnlyList<CapabilityTermDescriptor> Terms,
    [property: JsonPropertyName("supportIsDerived")] bool SupportIsDerived,
    [property: JsonPropertyName("supportDerivation")] string SupportDerivation,
    [property: JsonPropertyName("note")] string Note);

public sealed record BiddingOptionsResponse(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("systems")] IReadOnlyList<SystemDescriptor> Systems,
    [property: JsonPropertyName("conventions")] IReadOnlyList<ConventionDescriptor> Conventions,
    [property: JsonPropertyName("rejectedTokens")] IReadOnlyList<RejectedTokenDescriptor> RejectedTokens,
    [property: JsonPropertyName("capabilityModel")] CapabilityModelDescriptor CapabilityModel,
    [property: JsonPropertyName("explanations")] ExplanationsDescriptor Explanations)
{
    /// <summary>
    /// Bumped whenever a field is ADDED to this response.  Additive changes do not break a
    /// consumer that reads the fields it knows, but a consumer that pins the shape needs to be
    /// able to tell the two apart.  1 is the shape published before capability reporting existed.
    /// 2 added <c>support</c>/<c>supportDerivedFrom</c>/<c>reportedGap*</c>/<c>triggerScope</c>
    /// and the capability model.  3 adds <c>conventions[].fundamentals</c>, the engine's measured
    /// per-position completeness claim - purely additive, and null rather than defaulted for an
    /// identifier the engine makes no claim about, so a consumer that reads version 2 fields still
    /// reads exactly what it used to.
    /// </summary>
    public const int CurrentSchemaVersion = 3;

    /// <summary>
    /// Builds the descriptor from the registry alone.  Adding a system or convention to
    /// BiddingIdentifiers is enough for it to appear here; there is no second list to update.
    /// Every value - support, gap list, gap count, trigger scope - is read from the engine, so
    /// nothing on this wire can advertise a capability the engine does not have.
    /// </summary>
    public static BiddingOptionsResponse Build() => new(
        CurrentSchemaVersion,
        BiddingIdentifiers.SelectableSystems
            .Select(id => new SystemDescriptor(
                id,
                BiddingIdentifiers.AliasesForSystem(id),
                Selectable: true,
                SupportForSystem(id),
                SupportDerivation,
                BiddingIdentifiers.UnsupportedContinuationsForSystem(id).Length,
                "BridgeBidding.BiddingIdentifiers.UnsupportedContinuationsForSystem -> " +
                GapSourceForSystem(id),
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
                SupportDerivation,
                BiddingIdentifiers.UnsupportedContinuationsForConvention(id).Length,
                ConventionGapSource,
                BiddingIdentifiers.IncompatibleWith(id),
                BiddingIdentifiers.UnsupportedContinuationsForConvention(id),
                TriggerScopeOf(id),
                FundamentalsOf(id)))
            .ToList(),
        BiddingIdentifiers.RejectedTokens
            .Select(r => new RejectedTokenDescriptor(r.Token, r.Reason))
            .ToList(),
        BuildCapabilityModel(),
        new ExplanationsDescriptor(
            Languages: new[] { "en" },
            OnSuggestBidResponse: false,
            OptIn: new ExplainOptInDescriptor(
                Endpoint: "POST /suggest-bid",
                RequestField: "explain",
                RequestFieldType: "boolean",
                NonBooleanIsRejectedWith: 400,
                LegacyResponseWhenOmittedOrFalse: "{\"bid\":\"...\"}",
                LegacyResponseIsByteIdentical: true,
                ResponseShape: BidExplanation.ClosedFieldSet,
                Note: "Send {\"explain\": true} in the request body to receive the expanded object. " +
                      "Omitting it, sending false, or sending null returns exactly the legacy " +
                      "{\"bid\":\"...\"} body - same fields, same order, same bytes. A non-boolean " +
                      "value is rejected with 400 rather than coerced, because guessing at an opt-in " +
                      "would silently change the response shape for a client that did not ask."),
            Note: "The DEFAULT POST /suggest-bid response is {\"bid\":\"...\"} only. English alert, " +
                  "announce and convention text is produced inside the engine (BridgeBidding.UserText, " +
                  "surfaced as CallAnnotation) and reaches the wire only through the explain opt-in " +
                  "described above. No Greek explanation text exists anywhere in the engine, so \"en\" " +
                  "is the only language published. A caller must not present an explanation it did " +
                  "not receive."));

    private const string SupportDerivation =
        "BridgeBidding.BiddingIdentifiers.SupportForSystem / SupportForConvention: Full when the " +
        "engine reports zero gaps for the identifier, Partial when it reports any. Derived from the " +
        "same ReportedGaps array published as unsupportedContinuations, so `support` cannot claim a " +
        "completeness the gap list contradicts.";

    private const string ConventionGapSource =
        "BridgeBidding.BiddingIdentifiers.UnsupportedContinuationsForConvention -> " +
        "BridgeBidding.Cappelletti.ReportedGaps";

    private static string SupportForSystem(string canonicalSystemId) =>
        BiddingIdentifiers.SupportForSystem(canonicalSystemId).ToString().ToLowerInvariant();

    /// <summary>
    /// The engine member a system's gap list is read from, named so a consumer can verify the
    /// published list rather than trust it.  Each partially supported system names its OWN
    /// ReportedGaps array; a system that reports no gaps says so.
    /// </summary>
    private static string GapSourceForSystem(string canonicalSystemId) => canonicalSystemId switch
    {
        BiddingIdentifiers.PrecisionClub => "BridgeBidding.PrecisionClub.ReportedGaps",
        BiddingIdentifiers.SAYC => "BridgeBidding.Sayc.ReportedGaps",
        _ => "(none: this system reports no gaps)",
    };

    private static string SupportForConvention(string canonicalConventionId) =>
        BiddingIdentifiers.SupportForConvention(canonicalConventionId).ToString().ToLowerInvariant();

    private static TriggerScopeDescriptor? TriggerScopeOf(string canonicalConventionId)
    {
        var scope = BiddingIdentifiers.TriggerScopeForConvention(canonicalConventionId);
        return scope == null
            ? null
            : new TriggerScopeDescriptor(
                scope.Conditions, scope.TriggersOn, scope.DoesNotTriggerOn,
                scope.EvaluatedBy, scope.ReportedBy);
    }

    /// <summary>
    /// The engine's per-position fundamentals claim for one convention, projected without being
    /// re-derived.  Null for an identifier the engine publishes no claim for, which is a real
    /// third state and is NOT written as <c>complete: false</c> - an older caller reading this
    /// endpoint must be able to tell "this build never says" from "this build says incomplete".
    /// </summary>
    private static ConventionFundamentalsDescriptor? FundamentalsOf(string canonicalConventionId)
    {
        var claim = BiddingIdentifiers.FundamentalsForConvention(canonicalConventionId);
        return claim == null
            ? null
            : new ConventionFundamentalsDescriptor(
                claim.Complete, claim.Modelled, claim.Unmodelled, claim.ScopeExclusions,
                claim.ReachablePositionCount, claim.MeasuredBy);
    }

    private static CapabilityModelDescriptor BuildCapabilityModel() => new(
        Terms: new[]
        {
            new CapabilityTermDescriptor(
                "selected",
                "The partnership asked for this identifier on the request. Says nothing about " +
                "whether it applies to the auction or whether the engine implements the position.",
                "GET /bidding-options: every entry is selectable. POST /suggest-bid?explain=true: " +
                "explain.conventions[].selected and explain.system.selected"),
            new CapabilityTermDescriptor(
                "applicable",
                "This auction is inside the agreement's trigger scope, so a call here can be an " +
                "instance of the agreement. Evaluated per position by the engine's own gate, not " +
                "by the caller.",
                "POST /suggest-bid?explain=true: explain.conventions[].applicable, with " +
                "applicabilityReason naming the gate condition that decided it"),
            new CapabilityTermDescriptor(
                "supported",
                "The engine actually implements this position: the convention is applicable AND " +
                "the returned call carries no unsupported-position stamp.",
                "POST /suggest-bid?explain=true: explain.conventions[].supported and " +
                "explain.system.supported"),
            new CapabilityTermDescriptor(
                "unsupported",
                "Outside the agreement, or an unimplemented continuation of it. The engine still " +
                "returns a legal call, and names the gap on it, so a caller can report the " +
                "position instead of presenting the answer as part of the agreement.",
                "GET /bidding-options: unsupportedContinuations and reportedGapCount. " +
                "POST /suggest-bid?explain=true: explain.conventions[].gap, explain.system.gap " +
                "and explain.caveats"),
        },
        SupportIsDerived: true,
        SupportDerivation: SupportDerivation,
        Note: "The four terms are not synonyms and must not be collapsed. A convention can be " +
              "selected and not applicable (a passed hand defending a 1NT), applicable and not " +
              "supported (interference over our artificial bid), or neither. `support` on this " +
              "endpoint is the STATIC half - how much of the agreement the build implements at " +
              "all; `applicable` and `supported` on the explain response are the PER-AUCTION half.");
}

// ── POST /suggest-bid with {"explain": true} ────────────────────────────────────────────────────
// A CLOSED shape.  These records are the entire contract: nothing else may be added to the
// expanded response without also adding it to BidExplanation.ClosedFieldSet, which is published
// by GET /bidding-options and pinned by ExplainCapabilityApiTests.  A field that is not in that
// list is not part of the contract and a consumer is entitled to reject it.

/// <summary>The expanded response.  <c>bid</c> is always present and always the legacy value.</summary>
public sealed record ExplainBidResponse(
    [property: JsonPropertyName("bid")] string Bid,
    [property: JsonPropertyName("explain")] BidExplanation Explain);

/// <summary>
/// What the returned call actually means, and whether any selected agreement is behind it.
/// Every value is measured from the engine's own <see cref="BridgeBidding.CallDetails"/> for the
/// call it chose - see <c>SuggestBidExplanation.Build</c> - so this object cannot describe a
/// meaning the engine did not publish.
/// </summary>
/// <param name="OutsideSelectedConvention">
/// True when a convention was selected for the acting partnership and the returned call is NOT
/// an instance of it.  This is the honest-reporting flag: a consumer must not explain the call as
/// part of the agreement when this is set.
/// </param>
public sealed record BidExplanation(
    [property: JsonPropertyName("seat")] string Seat,
    [property: JsonPropertyName("pair")] string Pair,
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("roleRound")] int RoleRound,
    [property: JsonPropertyName("auction")] string Auction,
    [property: JsonPropertyName("contract")] string Contract,
    [property: JsonPropertyName("meaning")] CallMeaningDescriptor Meaning,
    [property: JsonPropertyName("system")] AgreementApplicabilityDescriptor System,
    [property: JsonPropertyName("conventions")] IReadOnlyList<AgreementApplicabilityDescriptor> Conventions,
    [property: JsonPropertyName("outsideSelectedConvention")] bool OutsideSelectedConvention,
    [property: JsonPropertyName("caveats")] IReadOnlyList<string> Caveats)
{
    /// <summary>The property names at the root of the expanded response.  Closed.</summary>
    public static readonly string[] RootFields = { "bid", "explain" };

    /// <summary>The property names of <c>explain</c>.  Closed.</summary>
    public static readonly string[] ExplainFields =
    {
        "seat", "pair", "role", "roleRound", "auction", "contract",
        "meaning", "system", "conventions", "outsideSelectedConvention", "caveats",
    };

    /// <summary>
    /// The property names of <c>explain.meaning</c>.  Closed.  <c>promisedLengths</c> and
    /// <c>publishedShape</c> are objects keyed by suit name; <c>ruleDescriptions</c> is an array of
    /// arrays of strings; <c>annotations</c> is an array of <see cref="AnnotationFields"/>.
    /// </summary>
    public static readonly string[] MeaningFields =
    {
        "call", "engineToken", "callType", "level", "denomination",
        "suitsShown", "promisedLengths", "publishedShape", "denominationIsAmbiguous",
        "artificial", "natural", "balanced", "pointsMin", "pointsMax", "pointsMeasure",
        "forcingOneRound", "forcingToGame", "forcingKnown", "hasResponses",
        "ruleDescriptions", "annotations",
    };

    /// <summary>The property names of one <c>explain.meaning.annotations</c> entry.  Closed.</summary>
    public static readonly string[] AnnotationFields = { "type", "text" };

    /// <summary>
    /// The property names of <c>explain.system</c> and of each <c>explain.conventions</c> entry.
    /// Closed, and deliberately shared: a consumer reads a system's capability and a convention's
    /// capability the same way.
    /// </summary>
    public static readonly string[] AgreementFields =
    {
        "id", "pair", "kind", "selected", "support",
        "applicable", "applicabilityReason", "nearMissGap", "supported", "gap",
    };

    /// <summary>
    /// The closed field set of the expanded response as dotted paths.  Published by GET
    /// /bidding-options and compared against the actual response body by test, so the endpoint
    /// cannot grow an undocumented field.  Derived from the four lists above rather than typed a
    /// second time, so the published set cannot drift from the one the test walks.
    /// </summary>
    public static readonly string[] ClosedFieldSet =
        RootFields
            .Concat(ExplainFields.Select(f => "explain." + f))
            .Concat(MeaningFields.Select(f => "explain.meaning." + f))
            .Concat(AnnotationFields.Select(f => "explain.meaning.annotations[]." + f))
            .Concat(AgreementFields.Select(f => "explain.system." + f))
            .Concat(AgreementFields.Select(f => "explain.conventions[]." + f))
            .ToArray();
}

/// <summary>
/// The meaning of one call, measured from the engine.  <paramref name="Artificial"/> and
/// <paramref name="Natural"/> are COMPUTED, never asserted: artificial means the engine attached
/// an Alert, or attached a Convention annotation that is not an unsupported-position stamp, or the
/// call is a suit bid whose own published shape does not promise that suit.  Natural means none of
/// those and the call is a bid.  A pass, and a double carrying only an unsupported-position stamp,
/// are neither.
/// </summary>
public sealed record CallMeaningDescriptor(
    [property: JsonPropertyName("call")] string Call,
    [property: JsonPropertyName("engineToken")] string EngineToken,
    [property: JsonPropertyName("callType")] string CallType,
    [property: JsonPropertyName("level")] int? Level,
    [property: JsonPropertyName("denomination")] string? Denomination,
    [property: JsonPropertyName("suitsShown")] IReadOnlyList<string> SuitsShown,
    [property: JsonPropertyName("promisedLengths")] IReadOnlyDictionary<string, string> PromisedLengths,
    [property: JsonPropertyName("publishedShape")] IReadOnlyDictionary<string, string> PublishedShape,
    [property: JsonPropertyName("denominationIsAmbiguous")] bool DenominationIsAmbiguous,
    [property: JsonPropertyName("artificial")] bool Artificial,
    [property: JsonPropertyName("natural")] bool Natural,
    [property: JsonPropertyName("balanced")] bool? Balanced,
    [property: JsonPropertyName("pointsMin")] int? PointsMin,
    [property: JsonPropertyName("pointsMax")] int? PointsMax,
    [property: JsonPropertyName("pointsMeasure")] string? PointsMeasure,
    [property: JsonPropertyName("forcingOneRound")] bool ForcingOneRound,
    [property: JsonPropertyName("forcingToGame")] bool ForcingToGame,
    [property: JsonPropertyName("forcingKnown")] bool ForcingKnown,
    [property: JsonPropertyName("hasResponses")] bool HasResponses,
    [property: JsonPropertyName("ruleDescriptions")] IReadOnlyList<IReadOnlyList<string>> RuleDescriptions,
    [property: JsonPropertyName("annotations")] IReadOnlyList<AnnotationDescriptor> Annotations);

public sealed record AnnotationDescriptor(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("text")] string Text);

/// <summary>
/// One agreement - the bidding system or one convention - and its four capability values for THIS
/// auction.  <paramref name="Kind"/> is "system" or "convention"; the rest of the shape is shared
/// so a consumer reads both the same way.
/// </summary>
/// <param name="Selected">The acting partnership asked for this identifier.</param>
/// <param name="Support">The static registry value, "full" or "partial". Not per-auction.</param>
/// <param name="Applicable">This auction is inside the agreement's trigger scope.</param>
/// <param name="ApplicabilityReason">The gate condition that decided <paramref name="Applicable"/>.</param>
/// <param name="NearMissGap">
/// The named gap when the auction is Cappelletti-shaped but this seat is outside the agreement,
/// otherwise null.  Distinct from <paramref name="Gap"/>: this is about the AUCTION, that one is
/// about the CALL the engine returned.
/// </param>
/// <param name="Supported">Applicable, and the returned call carries no unsupported-position stamp.</param>
/// <param name="Gap">The named gap stamped on the returned call, or null when it is not a gap call.</param>
public sealed record AgreementApplicabilityDescriptor(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("pair")] string Pair,
    [property: JsonPropertyName("kind")] string Kind,
    [property: JsonPropertyName("selected")] bool Selected,
    [property: JsonPropertyName("support")] string Support,
    [property: JsonPropertyName("applicable")] bool Applicable,
    [property: JsonPropertyName("applicabilityReason")] string ApplicabilityReason,
    [property: JsonPropertyName("nearMissGap")] string? NearMissGap,
    [property: JsonPropertyName("supported")] bool Supported,
    [property: JsonPropertyName("gap")] string? Gap);


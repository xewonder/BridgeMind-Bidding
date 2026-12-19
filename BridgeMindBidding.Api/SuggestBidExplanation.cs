using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBidding;

namespace BridgeMindBidding.Api;

/// <summary>
/// Builds the expanded <c>explain</c> object for POST /suggest-bid.
///
/// NOTHING here is asserted about the bid.  Every field is read off the engine's own
/// <see cref="CallDetails"/> for the call it actually chose: the published shape and points from
/// <see cref="CallDetails.ShowHand"/>, the forcing flags from <see cref="CallProperties"/>, the
/// alert/announce/convention text from <see cref="CallAnnotation"/>, and the capability verdicts
/// from <see cref="Cappelletti.EvaluateTrigger"/>, <see cref="Cappelletti.GapNameOf"/> and
/// <see cref="PrecisionClub.GapNameOf"/>.  A meaning the engine did not publish cannot appear here.
///
/// The shape derivation shares <see cref="CappellettiDefinitions.PromisedLengthFloor"/> with the
/// authoritative definitions export, so the two cannot disagree about the difference between a
/// promise of length and a bound produced by <c>HandSummary.TrimShape()</c>.
/// </summary>
public static class SuggestBidExplanation
{
    /// <summary>
    /// Builds the explanation for one suggested call.
    /// </summary>
    /// <param name="details">The engine's CallDetails for the call it chose.</param>
    /// <param name="conventionsForPair">The convention specification string of the ACTING pair.</param>
    /// <param name="systemForPair">The canonical system identifier of the ACTING pair.</param>
    public static BidExplanation Build(CallDetails details, string? conventionsForPair, string systemForPair)
    {
        var ps = details.PositionState;
        var pair = ps.Direction.Pair().ToString();
        var selectedSet = ConventionSet.Parse(conventionsForPair);
        var contract = ps.BiddingState.Contract;

        var meaning = MeasureMeaning(details);

        var systemGap = SystemGapOf(systemForPair, details);
        var system = new AgreementApplicabilityDescriptor(
            Id: systemForPair,
            Pair: pair,
            Kind: "system",
            // A system is always selected: an omitted bidSystemNS/EW resolves to the library
            // default, which is itself a selection rather than an absence of one.
            Selected: true,
            Support: BiddingIdentifiers.SupportForSystem(systemForPair).ToString().ToLowerInvariant(),
            Applicable: systemGap == null,
            ApplicabilityReason: systemGap == null
                ? "the engine routed this position to this system's own structure"
                : "the engine routed this position to the generic competitive ladder and named the gap",
            NearMissGap: null,
            Supported: systemGap == null,
            Gap: systemGap);

        var conventions = BiddingIdentifiers.Conventions
            .Select(BiddingIdentifiers.CanonicalConvention)
            .Distinct(StringComparer.Ordinal)
            .Select(id => DescribeConvention(id, selectedSet, pair, ps, details))
            .ToList();

        var caveats = BuildCaveats(system, conventions);
        var outsideSelectedConvention = conventions.Any(c => c.Selected && (c.Gap != null || c.NearMissGap != null));

        return new BidExplanation(
            Seat: ps.Direction.ToString(),
            Pair: pair,
            Role: ps.Role.ToString(),
            RoleRound: ps.RoleRound,
            Auction: RenderAuction(ps.BiddingState),
            Contract: RenderContract(contract),
            Meaning: meaning,
            System: system,
            Conventions: conventions,
            OutsideSelectedConvention: outsideSelectedConvention,
            Caveats: caveats);
    }

    /// <summary>
    /// The named gap stamped on the returned call by the acting partnership's SYSTEM, or null
    /// when the call is part of that system (or the system reports no gaps).  Dispatched by the
    /// canonical system identifier so each system reads its OWN stamp: Precision and SAYC each
    /// have a distinct unsupported-continuation prefix, and the standard structure reports none.
    /// </summary>
    private static string? SystemGapOf(string systemId, CallDetails details) => systemId switch
    {
        BiddingIdentifiers.PrecisionClub => PrecisionClub.GapNameOf(details),
        BiddingIdentifiers.SAYC => Sayc.GapNameOf(details),
        _ => null,
    };

    private static AgreementApplicabilityDescriptor DescribeConvention(
        string id, ConventionSet selectedSet, string pair, PositionState ps, CallDetails details)
    {
        var selected = selectedSet.CanonicalNames().Contains(id, StringComparer.Ordinal);
        var support = BiddingIdentifiers.SupportForConvention(id).ToString().ToLowerInvariant();

        if (!selected)
        {
            // Not selected for the acting partnership, so nothing about this auction can be an
            // instance of it.  Reported as such rather than silently omitted: a consumer reading
            // the full registry list can see every identifier that was NOT in force.
            return new AgreementApplicabilityDescriptor(
                id, pair, "convention", Selected: false, support,
                Applicable: false,
                ApplicabilityReason: $"not selected for {pair}",
                NearMissGap: null, Supported: false, Gap: null);
        }

        var evaluation = Cappelletti.EvaluateTrigger(ps);
        // The stamp on the call belongs to whichever variant this partnership selected; only one
        // can be active, so there is no ambiguity about which agreement the gap names.
        var gap = Cappelletti.GapNameOf(details);

        return new AgreementApplicabilityDescriptor(
            id, pair, "convention", Selected: true, support,
            Applicable: evaluation.Applies,
            ApplicabilityReason: evaluation.Reason,
            NearMissGap: evaluation.Gap,
            Supported: evaluation.Applies && gap == null,
            Gap: gap);
    }

    /// <summary>
    /// The sentences a consumer must not have to compose itself.  Only capability statements go
    /// here - the point of the field is that an unsupported auction context is exposed rather than
    /// answered with a natural-looking call and no caveat.  Empty when there is nothing to warn
    /// about, so an absent warning is a positive statement rather than a missing one.
    ///
    /// The two convention caveats are independent, not alternatives.  <c>NearMissGap</c> is about
    /// the AUCTION (it is Cappelletti-shaped but outside the trigger scope) and <c>Gap</c> is about
    /// the CALL the engine actually returned.  A passed hand in the balancing seat triggers both,
    /// and a consumer is entitled to both facts: which scope condition excluded it, and that the
    /// answer it is holding is not the agreement.
    /// </summary>
    private static List<string> BuildCaveats(
        AgreementApplicabilityDescriptor system, List<AgreementApplicabilityDescriptor> conventions)
    {
        var caveats = new List<string>();

        foreach (var c in conventions.Where(c => c.Selected))
        {
            if (c.NearMissGap != null)
            {
                caveats.Add(
                    c.Id + " is selected for " + c.Pair + " but this auction is outside its trigger " +
                    "scope: " + c.NearMissGap + ".");
            }
            if (c.Gap != null)
            {
                caveats.Add(
                    "The returned call is NOT part of " + c.Id + ": " + c.Gap + ". The engine answered " +
                    "with the generic competitive ladder, which is a legal call but not this agreement. " +
                    "Do not explain it as " + c.Id + ".");
            }
        }

        if (system.Gap != null)
        {
            caveats.Add(
                "The returned call is NOT part of " + system.Id + ": " + system.Gap + ". The engine " +
                "answered with the generic competitive ladder. Do not explain it as part of the system.");
        }

        return caveats;
    }

    // ── Meaning of the returned call ─────────────────────────────────────────

    private static CallMeaningDescriptor MeasureMeaning(CallDetails details)
    {
        var shown = details.ShowHand();
        var engineToken = details.Call.ToString() ?? string.Empty;

        var callType = details.Call switch
        {
            Bid { Suit: not null } => "suitBid",
            Bid => "notrumpBid",
            _ when details.Call.Equals(Call.Pass) => "pass",
            _ when details.Call.Equals(Call.Double) => "double",
            _ when details.Call.Equals(Call.Redouble) => "redouble",
            _ => "unknown",
        };

        var denomination = details.Call is Bid bid
            ? (bid.Suit is Suit s ? s.ToString() : "NoTrump")
            : null;

        var suitsShown = new List<string>();
        var promisedLengths = new Dictionary<string, string>(StringComparer.Ordinal);
        var publishedShape = new Dictionary<string, string>(StringComparer.Ordinal);

        // ShowHand() publishes two different kinds of entry and they must not be conflated: a
        // PROMISE of length (5+ hearts) and a BOUND derived by HandSummary.TrimShape() (at most 3
        // clubs, or the 2-5 every suit a balanced hand can hold).  A bound is not a promise, so a
        // suit counts as SHOWN only when its published minimum is a real length.  The full bounds
        // are still emitted under publishedShape so nothing is hidden.
        foreach (var suit in Card.Suits)
        {
            var shape = shown.Suits[suit].Shape;
            if (shape == null) continue;
            publishedShape[suit.ToString()] = shape.Value.Min == shape.Value.Max
                ? shape.Value.Min.ToString()
                : shape.Value.Min + "-" + shape.Value.Max;
            if (shape.Value.Min >= CappellettiDefinitions.PromisedLengthFloor)
            {
                suitsShown.Add(suit.ToString());
                promisedLengths[suit.ToString()] = shape.Value.Min + "+";
            }
        }

        var annotations = details.Annotations
            .Select(a => new AnnotationDescriptor(a.Type.ToString().ToLowerInvariant(), a.Text))
            .ToList();

        var hasAlert = details.Annotations
            .Any(a => a.Type == CallAnnotation.AnnotationType.Alert);
        // A Convention annotation marks a conventional meaning - EXCEPT the two unsupported-position
        // stamps, which describe a hole in our system rather than a meaning the call carries.
        // Counting them would label every fall-through call artificial, including a plain natural
        // overcall in a position the convention does not cover.
        var hasMeaningConvention = details.Annotations.Any(a =>
            a.Type == CallAnnotation.AnnotationType.Convention &&
            !a.Text.StartsWith(UserText.CappellettiUnsupported, StringComparison.Ordinal) &&
            !a.Text.StartsWith(UserText.PrecisionUnsupported, StringComparison.Ordinal) &&
            !a.Text.StartsWith(UserText.SaycUnsupported, StringComparison.Ordinal));
        var promisesBidSuit = denomination != null && denomination != "NoTrump" &&
                              suitsShown.Contains(denomination, StringComparer.Ordinal);

        var artificial = hasAlert || hasMeaningConvention ||
                         (callType == "suitBid" && !promisesBidSuit);
        var natural = !artificial && callType is "suitBid" or "notrumpBid";

        // A suit bid that names a denomination and promises no suit at all is the ambiguous case
        // the definitions export exists to prevent: Modified Cappelletti 2D shows one long suit of
        // unknown denomination and publishes no diamond length whatsoever.
        var denominationIsAmbiguous = callType == "suitBid" && suitsShown.Count == 0;

        string? pointsMeasure = null;
        if (shown.Points != null)
        {
            pointsMeasure = shown.HighCardPoints != null && shown.StartingPoints == null
                ? "highCardPoints"
                : shown.StartingPoints != null && shown.HighCardPoints == null
                    ? "startingPoints"
                    : "points";
        }

        // forcingKnown distinguishes "the engine published that this call is not forcing" from
        // "the engine attached no properties to this call at all", which is not the same claim.
        var forcingKnown = details.Properties != null;

        return new CallMeaningDescriptor(
            Call: Display(engineToken),
            EngineToken: engineToken,
            CallType: callType,
            Level: details.Call is Bid levelBid ? levelBid.Level : null,
            Denomination: denomination,
            SuitsShown: suitsShown,
            PromisedLengths: promisedLengths,
            PublishedShape: publishedShape,
            DenominationIsAmbiguous: denominationIsAmbiguous,
            Artificial: artificial,
            Natural: natural,
            Balanced: shown.IsBalanced,
            PointsMin: shown.Points?.Min,
            PointsMax: shown.Points == null ? null : (shown.Points.Value.Max >= 40 ? null : shown.Points.Value.Max),
            PointsMeasure: pointsMeasure,
            ForcingOneRound: details.Properties?.Forcing1Round ?? false,
            ForcingToGame: details.Properties?.ForcingToGame ?? false,
            ForcingKnown: forcingKnown,
            HasResponses: details.Properties?.PartnerBids != null,
            RuleDescriptions: details.GetCallDescriptions()
                .Select(d => (IReadOnlyList<string>)d)
                .ToList(),
            Annotations: annotations);
    }

    private static string RenderAuction(BiddingState state)
    {
        var calls = state.GetAuction();
        return calls.Count == 0
            ? "(empty)"
            : string.Join(" ", calls.Select(c => Display(c.Call.ToString())));
    }

    private static string RenderContract(ContractState contract)
    {
        var bidText = contract.Bid?.ToString();
        var bid = string.IsNullOrEmpty(bidText) ? "(passed out)" : bidText;
        var risk = contract.Risk switch
        {
            Risk.Doubled => " doubled",
            Risk.Redoubled => " redoubled",
            _ => string.Empty,
        };
        return bid + risk;
    }

    /// <summary>
    /// The engine renders a double as "X" and a redouble as "XX", and <see cref="Call.Parse"/>
    /// accepts ONLY those tokens.  Both forms are published: <c>call</c> is readable and
    /// <c>engineToken</c> is what to send back.
    /// </summary>
    private static string Display(string? engineToken) =>
        engineToken switch
        {
            "X" => "Double",
            "XX" => "Redouble",
            null => string.Empty,
            _ => engineToken,
        };
}

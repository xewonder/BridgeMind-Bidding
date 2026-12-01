using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using BridgeBidding;

namespace BridgeMindBidding.Api;

/// <summary>
/// The AUTHORITATIVE Cappelletti / Modified Cappelletti definitions document, derived by
/// driving the BridgeBidding engine and reading back what it published.
///
/// ══ WHY THIS EXISTS ══════════════════════════════════════════════════════════
/// A front-end interpreter that hand-codes a convention will drift from the engine that
/// actually bids it.  The most damaging drift observed on this project was an interpreter
/// reading a Modified Cappelletti 2D as a natural diamond overcall, because the two
/// variants assign the SAME hand types to DIFFERENT denominations.  This class exists so a
/// consumer reads the engine's own answer instead of re-deriving it.
///
/// ══ HOW EVERY STRUCTURAL FACT IS OBTAINED ════════════════════════════════════
/// Nothing about WHICH call shows WHAT is written down here.  Each of the following is
/// measured at generation time:
///
///   1. ROLE PROBE.  Nine archetypal overcaller hands are fed to
///      <see cref="BridgeBidding.BridgeBidder.SuggestBid"/> for each variant, and the call
///      the engine actually returns is recorded.  Grouping the probes by the call they
///      produced is what yields each call's ROLE (one long suit / both majors / major and a
///      minor / both minors / penalty).  This is why the role-to-denomination mapping in
///      this document cannot be wrong in the way a hand-written table can: it is the
///      engine's output, inverted.
///   2. PUBLISHED SHAPE.  For every call the engine offers in the trigger position,
///      <see cref="CallDetails.ShowHand"/> is read.  That is the engine's own intersection
///      of the rules behind the call, so an ambiguous bid (the one-suited overcall, whose
///      four rules show four different suits) honestly publishes NOTHING, and a bid that
///      promises a suit partner can act on (2H, hearts and a minor) publishes hearts.
///   3. NATURALNESS.  Computed by comparing the denomination bid against the suits
///      <see cref="CallDetails.ShowHand"/> published.  Not asserted, not typed in.
///   4. FORCING.  Read from <see cref="CallProperties.Forcing1Round"/> /
///      <see cref="CallProperties.ForcingToGame"/> on the call the engine registered.
///   5. EXPLANATION TEXT (English).  Read from the <see cref="CallAnnotation"/> list the
///      engine attaches to the call - the same alert/announce/convention strings an
///      opponent would be shown.  No English sentence in this document is authored here.
///   6. RESPONSES AND CONTINUATIONS.  Obtained by replaying a real auction
///      (1NT - overcall - Pass, and 1NT - overcall - Pass - relay - Pass) and enumerating
///      the <see cref="PositionCalls"/> the engine offers the next seat.  The relay answer
///      is measured per suit, which is how the Modified variant's PASS-the-relay-with-hearts
///      behaviour is captured rather than described.
///   7. REGISTRY VALUES.  support / selectable / aliases / incompatibleWith /
///      unsupportedContinuations come from <see cref="BiddingIdentifiers"/>, and the
///      Precision gap list from <see cref="PrecisionClub.ReportedGaps"/>.  Verbatim.
///
/// The only content authored in this file is the GREEK explanation copy, which is data
/// (see <see cref="GreekCopy"/>) and is flagged as new, un-reviewed copy in the document
/// itself.  The engine carries no Greek strings of any kind.
///
/// ══ PINNING ══════════════════════════════════════════════════════════════════
/// CappellettiDefinitionsExportTests regenerates this document and compares it, byte for
/// byte, against the checked-in golden copy.  Changing the engine therefore changes the
/// export and reddens the pin; changing the export by hand reddens it too.
/// </summary>
public static class CappellettiDefinitions
{
    /// <summary>Bumped only on a breaking change to the document shape.</summary>
    public const int SchemaVersion = 1;

    /// <summary>The file name the golden copy is checked in as.</summary>
    public const string GoldenFileName = "cappelletti-definitions.json";

    private const string Sys = "TwoOverOneGameForce";

    /// <summary>Builds the document and returns it as canonical, indented JSON.</summary>
    public static string BuildJson()
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions
        {
            Indented = true,
            // Deterministic: no reordering, no encoder surprises for the Greek text.
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }))
        {
            WriteDocument(json);
        }
        // Normalise to LF so the golden file is byte-identical on every platform.
        return Encoding.UTF8.GetString(buffer.ToArray()).Replace("\r\n", "\n");
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Document
    // ══════════════════════════════════════════════════════════════════════════

    private static void WriteDocument(Utf8JsonWriter json)
    {
        var variants = new[] { BiddingIdentifiers.Cappelletti, BiddingIdentifiers.ModifiedCappelletti };
        var measured = variants.ToDictionary(v => v, MeasureVariant, StringComparer.Ordinal);

        json.WriteStartObject();

        json.WriteString("document", "bridgemind.cappelletti-definitions");
        json.WriteNumber("schemaVersion", SchemaVersion);
        json.WriteString("title", "Cappelletti / Modified Cappelletti defence over an opponent's 1NT opening");

        WriteProvenance(json);
        WriteVariantDiscriminator(json);
        WriteMutualExclusion(json);
        WriteRoleVersusDenomination(json, measured);

        json.WriteStartArray("variants");
        foreach (var id in variants) WriteVariant(json, id, measured[id]);
        json.WriteEndArray();

        WriteUnsupported(json);
        WriteGreekProvenance(json);

        json.WriteEndObject();
    }

    private static void WriteProvenance(Utf8JsonWriter json)
    {
        json.WriteStartObject("generatedFrom");
        json.WriteString("engine", "BridgeBidding (BridgeBidder, netstandard2.0) - the same library POST /suggest-bid bids with");
        json.WriteString("generator", "BridgeMindBidding.Api.CappellettiDefinitions.BuildJson()");
        json.WriteString("pinnedBy", "BridgeMindBidding.Api.Tests/CappellettiDefinitionsExportTests.cs");
        json.WriteString("goldenCopy", $"BridgeMindBidding.Api/{GoldenFileName}");
        json.WriteString("regenerate",
            "set BRIDGEMIND_REGENERATE_DEFINITIONS=1 && dotnet test Bridgit.sln " +
            "--filter FullyQualifiedName~CappellettiDefinitionsExportTests");
        json.WriteBoolean("handWritten", false);
        // schemaVersion is bumped only on a BREAKING change to the document shape, so it stays at
        // 1: everything added since the first publication is additive.  The one field whose VALUES
        // changed is named here so a consumer pinning the old text can find it without diffing.
        json.WriteStartArray("additiveChangesSinceSchemaVersion1");
        json.WriteStringValue("trigger.engineConditions is now Cappelletti.TriggerConditions verbatim - the descriptive conditions the gate is documented against. The previous hand-written list named 'ps.RoleRound == 1' and '!ps.RightHandOpponent.Doubled'; the gate now reads ps.BiddingState.Contract.Risk, because only our own side may double the opponents' contract and the RHO test was unreachable.");
        json.WriteStringValue("trigger.triggersOn / trigger.doesNotTriggerOn - the explicit trigger scope, engine-sourced.");
        json.WriteStringValue("trigger.nearMissGapsStampedOnTheCall / stampPrefix / readableThrough / onTheWireThrough - the positions where the engine now names the gap on the call itself.");
        json.WriteStringValue("trigger.probedPositions[] gained reason and nearMissGap, and five new probed positions (a 2NT opening, a 1NT overcall, a redoubled 1NT twice, and interference over our overcall).");
        json.WriteStringValue("variants[].registry gained supportDerivedFrom, reportedGapSource and reportedGapCount.");
        json.WriteStringValue("unsupported.cappellettiFamily gained source, reportedGapCount, stampedGaps, scopeGaps, continuationGaps and their meanings, and its support value is now derived from Cappelletti.ReportedGaps rather than declared.");
        json.WriteStringValue("THE FUNDAMENTALS. variants[].registry.fundamentals is new: { complete, modelled[], scopeExclusions[], unmodelled[], reachablePositionCount, measuredBy, invariant, supportRelationship }. complete is COMPUTED by replaying Cappelletti.ReachablePositions through Cappelletti.EvaluateTrigger, never declared and never read off the emptiness of the gap list. registry.support is unchanged and stays 'partial' while the two scope exclusions remain - fundamentals.complete and support answer different questions, which is the point of publishing both.");
        json.WriteStringValue("Cappelletti.ReportedGaps shrank from five names to two: a passed hand, opponent interference over our convention calls, and a doubled or redoubled 1NT are modelled positions now, not gaps. stampedGaps is accordingly empty, and Cappelletti.GapNameOf returns null for every call the engine can produce.");
        json.WriteStringValue("The passed hand is a trigger when the CappellettiAfterPass agreement is on, and its double is takeout of the unbid suits with no penalty rung offered; with the agreement off - the default, so every existing request is byte-identical - the natural ladder governs and the call is annotated 'Cappelletti not agreed for a passed hand' under a prefix distinct from the unsupported-gap prefix, so the annotation is not readable as a gap.");
        json.WriteStringValue("Ordinary interference is now answered by an agreed ladder in both directions: double = takeout of the unbid suits, pass = nothing to describe, new suit = natural 5+ non-forcing, cue-bid of their suit = the relay/ask made in their suit (only at or below the three level), 2NT = natural competitive invite, and over their DOUBLE the convention stays on with redouble = 10+.");
        json.WriteStringValue("The doubled and redoubled 1NT gained positions over their redouble (pass = to play, new suit = natural weak run-out 5+, 2NT = both minors run-out) and on the doubler's second turn (pass = leave it in, new suit = light natural escape). No artificial meaning is forced onto those auctions, and double-of-the-redouble is not offered because it is an illegal call.");
        json.WriteStringValue("variantDiscriminator gained subAgreements[] - CappellettiAfterPass with its requiresExactlyOneOf, defaultWhenAbsent, rejectedWhen, engine-measured changesPositions and changesAuctionExamples - because the token is illegal on its own. It is NOT in BiddingIdentifiers.Conventions and so is not advertised as a selectable convention with a support value of its own; the published listedInConventionsRegistry flag states that, and is pinned by test.");
        json.WriteStringValue("trigger.engineConditions reordered to match the gate, triggersOn gained the two agreed passed-hand seats, doesNotTriggerOn now says what the doubled/reordered and passed-hand positions ARE rather than that they are unsupported, and trigger.probedPositions[] gained modelledPosition plus three new probed positions (after-pass agreement on, their double of our overcall, their bid over our relay).");
        json.WriteEndArray();
        json.WriteString("method",
            "Every structural field is measured from the engine: roles by probing nine archetypal " +
            "overcaller hands through BridgeBidding.BridgeBidder.SuggestBid and inverting the result; " +
            "shown suits and strength from CallDetails.ShowHand(); forcing from CallProperties; English " +
            "explanation text from the CallAnnotation list the engine attaches to each call; responses and " +
            "continuations by replaying real auctions and enumerating the PositionCalls the engine offers; " +
            "registry values (support, selectable, aliases, incompatibleWith, unsupportedContinuations) " +
            "read from BiddingIdentifiers, and the Precision gap list from PrecisionClub.ReportedGaps. " +
            "The only authored content is the Greek copy, which is flagged as new and un-reviewed.");
        json.WriteEndObject();
    }

    /// <summary>
    /// The discriminator a consumer MUST read before applying any semantics in this document.
    /// Without it, a Modified Cappelletti 2C would be explained as one long suit - which is
    /// what standard Cappelletti's 2C means - and the partnership would be told the wrong thing.
    /// </summary>
    private static void WriteVariantDiscriminator(Utf8JsonWriter json)
    {
        json.WriteStartObject("variantDiscriminator");
        json.WriteString("requestField", "conventionsNS / conventionsEW on POST /suggest-bid");
        json.WriteString("parsedBy", "BridgeBidding.ConventionSet.Parse");
        json.WriteBoolean("requiredBeforeApplyingSemantics", true);
        json.WriteString("defaultWhenAbsent", "neither variant: every 2-level call keeps its natural overcall meaning");

        json.WriteStartArray("canonicalValues");
        foreach (var id in BiddingIdentifiers.Conventions
                          .Select(BiddingIdentifiers.CanonicalConvention)
                          .Distinct(StringComparer.Ordinal))
        {
            json.WriteStartObject();
            json.WriteString("id", id);
            json.WriteStartArray("aliases");
            foreach (var alias in BiddingIdentifiers.AliasesForConvention(id)) json.WriteStringValue(alias);
            json.WriteEndArray();
            json.WriteEndObject();
        }
        json.WriteEndArray();

        // SUB-AGREEMENTS: tokens that change WHICH seats an agreement reaches rather than selecting
        // a new one.  Deliberately published here and NOT inside canonicalValues[] / not in
        // BiddingIdentifiers.Conventions: a consumer enumerates Conventions to build the list of
        // agreements a user may choose, each with its own support value, and a sub-agreement in that
        // list would be advertised as a standalone convention - reading support Full, because no gap
        // list is keyed on it - and offered as a second checkbox for one agreement.
        json.WriteStartArray("subAgreements");
        foreach (var sub in BiddingIdentifiers.CappellettiSubAgreements)
        {
            json.WriteStartObject();
            json.WriteString("id", sub);
            json.WriteString("kind", "sub-agreement");
            json.WriteString("notASelectableConvention", "true");
            json.WriteBoolean("listedInConventionsRegistry",
                BiddingIdentifiers.Conventions.Contains(sub, StringComparer.OrdinalIgnoreCase));
            json.WriteString("modifies",
                "exactly one of the Cappelletti variants; it has no calls of its own and means " +
                "nothing on its own");
            json.WriteStartArray("requiresExactlyOneOf");
            foreach (var required in BiddingIdentifiers.RequiresExactlyOneOf(sub))
                json.WriteStringValue(required);
            json.WriteEndArray();
            json.WriteString("defaultWhenAbsent", "false");
            json.WriteString("defaultValueMeaning",
                "false is what keeps every request that never sends the token byte-identical to the " +
                "same request before the token existed: the passed hand is answered by the natural " +
                "ladder, exactly as a pair with no convention configured.");
            json.WriteString("rejectedWhen",
                "sent on its own, or sent alongside both variants. ConventionSet.Parse refuses it " +
                "(BiddingIdentifiers.SubAgreementDependencies, enforced next to IncompatiblePairs) " +
                "and the ConventionSet constructor refuses it a second time, so it cannot be built " +
                "directly either; POST /suggest-bid surfaces the refusal as HTTP 400 naming the " +
                "token. Stated here as well as in the exception so a front end can render the rule " +
                "instead of discovering it at bid time.");
            json.WriteStartArray("changesPositions");
            // Engine-measured: the reachability table is replayed with and without the token and the
            // position names that differ are what the agreement actually moves.
            foreach (var position in Cappelletti.SubAgreementPositions(sub))
                json.WriteStringValue(position);
            json.WriteEndArray();
            json.WriteStartArray("changesAuctionExamples");
            foreach (var example in Cappelletti.SubAgreementAuctionExamples(sub))
                json.WriteStringValue(example);
            json.WriteEndArray();
            json.WriteString("unreachableSeatNote",
                "The DIRECT seat of a passed hand - P-(1NT)-(?) immediately after the opener - is not " +
                "reachable in this engine: reaching that turn requires all four seats to have passed " +
                "the previous round, and four passes end the auction. The sub-agreement therefore " +
                "moves the passed-hand balancing seat, P-(1NT)-P-(P)-(?), and the published position " +
                "list says so rather than claiming a seat the engine can never be asked to bid.");
            json.WriteString("meaning",
                "Whether the artificial Cappelletti rungs also apply to a seat that opened with Pass, " +
                "defending an opponent's 1NT. It is a separate partnership agreement, not a setting of " +
                "the variant: pairs differ, and applying it unasked would redefine 2C/2D for the pairs " +
                "that never agreed it. Off (the default): the natural/competitive ladder governs and " +
                "the engine annotates the call as such - a modelled answer, not a gap. On: the rungs " +
                "apply exactly as for an unpassed hand of that variant, with one principled " +
                "difference - the passed hand's DOUBLE IS TAKEOUT of the unbid suits and the " +
                "penalty/values rung is never offered, because the pass already denied opening values.");
            json.WriteEndObject();
        }
        json.WriteEndArray();

        json.WriteString("warning",
            "The two variants are DISTINCT agreements, not settings of one agreement. A consumer that " +
            "has not resolved the variant must not explain any call in this family: the same " +
            "denomination carries a different hand type under each. Resolve through " +
            "BiddingIdentifiers.CanonicalConvention, which collapses the alias 'Hamilton' onto " +
            "'Cappelletti' and never merges the two variants.");
        json.WriteEndObject();
    }

    private static void WriteMutualExclusion(Utf8JsonWriter json)
    {
        json.WriteStartObject("mutualExclusion");
        json.WriteStartArray("incompatiblePairs");
        foreach (var pair in BiddingIdentifiers.IncompatiblePairs)
        {
            json.WriteStartObject();
            json.WriteString("a", pair.A);
            json.WriteString("b", pair.B);
            json.WriteString("reason",
                "Both assign meanings to the same calls over an opponent's 1NT, and they disagree on " +
                "which denomination shows one long suit and which shows both majors.");
            json.WriteEndObject();
        }
        json.WriteEndArray();

        json.WriteString("enforcedBy", "BridgeBidding.ConventionSet.Parse - throws ArgumentException, which POST /suggest-bid surfaces as HTTP 400");
        json.WriteString("enforcedAtConstruction", "BridgeBidding.ConventionSet constructor also throws, so an inconsistent set cannot be built directly either");
        json.WriteString("uiGuidance",
            "Selecting one variant must disable the other in the UI rather than allowing both to be " +
            "submitted and reporting the 400. BiddingIdentifiers.IncompatibleWith(id) is derived from the " +
            "same IncompatiblePairs table the parser enforces, so greying out from this list cannot drift " +
            "from the rule that is actually applied.");
        json.WriteEndObject();
    }

    /// <summary>
    /// The table that answers the question the interpreter got wrong: for each ROLE, which
    /// denomination does each variant use?  Built from the role probe, not typed in.
    /// </summary>
    private static void WriteRoleVersusDenomination(
        Utf8JsonWriter json, Dictionary<string, VariantMeasurement> measured)
    {
        var std = measured[BiddingIdentifiers.Cappelletti];
        var mod = measured[BiddingIdentifiers.ModifiedCappelletti];

        json.WriteStartObject("roleVersusDenomination");
        json.WriteString("summary",
            "STANDARD Cappelletti is read off the DENOMINATION: 2C is the one-suited bid and 2D shows both " +
            "majors. MODIFIED Cappelletti dispatches on the ROLE the partnership assigned, and swaps exactly " +
            "those two: 2C shows both majors and 2D is the one-suited bid. The remaining denominations " +
            "(Double, 2H, 2S, 2NT) carry the same role in both variants. A consumer that reads the " +
            "denomination alone will explain a Modified 2D as a natural diamond overcall; it is artificial " +
            "and promises no diamonds at all.");

        json.WriteStartArray("roles");
        foreach (var role in RoleOrder)
        {
            var stdCall = std.CallProducingRole(role);
            var modCall = mod.CallProducingRole(role);
            json.WriteStartObject();
            json.WriteString("role", role);
            json.WriteString("standard", stdCall);
            json.WriteString("modified", modCall);
            json.WriteBoolean("swappedBetweenVariants",
                !string.Equals(stdCall, modCall, StringComparison.Ordinal));
            json.WriteEndObject();
        }
        json.WriteEndArray();

        json.WriteStartObject("definingDetails");
        json.WriteString("standardRelay", std.RelayCall);
        json.WriteString("modifiedRelay", mod.RelayCall);
        json.WriteString("modifiedRelayPassedWithHearts", mod.RelayPassedWithHearts.ToString());
        json.WriteString("standardRelayPassedWithHearts", std.RelayPassedWithHearts.ToString());
        json.WriteString("note",
            "The Modified one-suited bid is 2D, so its cheapest relay is 2H - which is above hearts. The " +
            "overcaller therefore PASSES the relay to show hearts, because there is no room to name it. " +
            "That pass is the defining continuation of the Modified variant and is measured here, not " +
            "described. Under the standard treatment the relay is 2D and every suit can be named above it, " +
            "so the relay is never passed.");
        json.WriteEndObject();
        json.WriteEndObject();
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Per-variant output
    // ══════════════════════════════════════════════════════════════════════════

    private static void WriteVariant(Utf8JsonWriter json, string id, VariantMeasurement m)
    {
        json.WriteStartObject();
        json.WriteString("id", id);
        json.WriteString("displayName", id == BiddingIdentifiers.ModifiedCappelletti
            ? UserText.ModifiedCappelletti
            : UserText.Cappelletti);

        json.WriteStartObject("registry");
        json.WriteStartArray("aliases");
        foreach (var alias in BiddingIdentifiers.AliasesForConvention(id)) json.WriteStringValue(alias);
        json.WriteEndArray();
        // Verbatim from the registry. Selectable is what GET /bidding-options publishes; it is
        // NOT derived here and must not be tuned to suit a front-end requirement.
        json.WriteBoolean("selectable", SelectableForConvention(id));
        json.WriteString("support",
            BiddingIdentifiers.SupportForConvention(id).ToString().ToLowerInvariant());
        json.WriteString("supportDerivedFrom",
            "BridgeBidding.Cappelletti.ReportedGaps - Full when the engine reports zero gaps, Partial " +
            "when it reports any. Derived, not declared.");
        json.WriteString("reportedGapSource", "BridgeBidding.Cappelletti.ReportedGaps");
        json.WriteNumber("reportedGapCount",
            BiddingIdentifiers.UnsupportedContinuationsForConvention(id).Length);
        json.WriteStartArray("incompatibleWith");
        foreach (var other in BiddingIdentifiers.IncompatibleWith(id)) json.WriteStringValue(other);
        json.WriteEndArray();
        json.WriteStartArray("unsupportedContinuations");
        foreach (var gap in BiddingIdentifiers.UnsupportedContinuationsForConvention(id)) json.WriteStringValue(gap);
        json.WriteEndArray();

        // ── fundamentals: the independently measured completeness fact ──
        // NOT derived from the emptiness of the gap list, and NOT declared.  The engine replays its
        // own reachable-position table through EvaluateTrigger and reports which positions it
        // actually names; complete is the outcome of that replay.  A consumer's gate reads this
        // instead of `support`, because support stays partial while the two legitimate scope
        // exclusions exist - those exclusions are agreements the pair never made, not holes.
        var fundamentals = Cappelletti.FundamentalsReport(id);
        json.WriteStartObject("fundamentals");
        json.WriteBoolean("complete", fundamentals.complete);
        json.WriteStartArray("modelled");
        foreach (var position in fundamentals.modelled) json.WriteStringValue(position);
        json.WriteEndArray();
        json.WriteStartArray("scopeExclusions");
        foreach (var exclusion in fundamentals.scopeExclusions) json.WriteStringValue(exclusion);
        json.WriteEndArray();
        json.WriteNumber("reachablePositionCount", Cappelletti.ReachablePositions.Length);
        json.WriteStartArray("unmodelled");
        foreach (var gap in fundamentals.unmodelled) json.WriteStringValue(gap);
        json.WriteEndArray();
        json.WriteString("measuredBy",
            "BridgeBidding.Cappelletti.FundamentalsReport(variantId) - it replays " +
            "BridgeBidding.Cappelletti.ReachablePositions through Cappelletti.EvaluateTrigger and " +
            "reports the positions the gate actually names. Computed, never declared.");
        json.WriteString("invariant",
            "complete is true exactly when every reachable position names a position, every name " +
            "produced is in Cappelletti.ModelledPositions, and the table covers that set. An unmodelled " +
            "reachable position therefore makes this false by itself, and a variant with an unmodelled " +
            "position must not be selectable.");
        json.WriteString("supportRelationship",
            "fundamentals.complete and registry.support answer different questions and must not be " +
            "collapsed: support stays 'partial' while the two scope exclusions remain, because " +
            "support is derived from Cappelletti.ReportedGaps and those exclusions are positions the " +
            "pair legitimately never agreed, not gaps in what this build bids.");
        json.WriteEndObject();
        json.WriteEndObject();


        WriteTrigger(json, m);

        // The probe table, once per variant. This IS the evidence for the role column above:
        // nine archetypal hands were fed to BridgeBidding.BridgeBidder.SuggestBid and the call
        // the engine actually returned is recorded. Inverting it yields each call's role.
        json.WriteStartArray("roleProbe");
        foreach (var p in m.OvercallProbes)
        {
            json.WriteStartObject();
            json.WriteString("handType", p.HandType);
            json.WriteString("role", p.Role);
            json.WriteString("pbn", p.Pbn);
            json.WriteString("engineCalled", p.Call);
            json.WriteEndObject();
        }
        json.WriteEndArray();

        json.WriteStartArray("calls");
        foreach (var call in m.OvercallOrder)
        {
            WriteOvercall(json, id, m, call);
        }
        json.WriteEndArray();

        WriteContinuations(json, id, m);
        json.WriteEndObject();
    }

    /// <summary>
    /// Mirrors GET /bidding-options, which lists every canonical convention as selectable.
    /// Kept as one small function so the export and the endpoint cannot disagree silently.
    /// </summary>
    private static bool SelectableForConvention(string id) =>
        BiddingIdentifiers.Conventions
            .Select(BiddingIdentifiers.CanonicalConvention)
            .Contains(id, StringComparer.Ordinal);

    private static void WriteTrigger(Utf8JsonWriter json, VariantMeasurement m)
    {
        json.WriteStartObject("trigger");
        json.WriteString("description",
            "An opponent has OPENED 1NT, 1NT is still the contract, it is still the opponents' contract, " +
            "it has not been doubled or redoubled, and this seat is making its FIRST non-pass call as the " +
            "overcaller - direct seat or balancing seat, unpassed hand. Outside that position nothing in " +
            "this document applies and the natural overcall structure is used unchanged.");

        // ENGINE-SOURCED, not a hand-kept list.  These are the same arrays
        // Cappelletti.EvaluateTrigger is documented against and BiddingIdentifiers publishes
        // through TriggerScopeForConvention, so this document cannot state a scope the gate does
        // not enforce.  A mutation plant reddens if the arrays are replaced with literals here.
        json.WriteStartArray("engineConditions");
        foreach (var condition in Cappelletti.TriggerConditions) json.WriteStringValue(condition);
        json.WriteEndArray();

        json.WriteStartArray("triggersOn");
        foreach (var t in Cappelletti.TriggersOn) json.WriteStringValue(t);
        json.WriteEndArray();

        json.WriteStartArray("doesNotTriggerOn");
        foreach (var t in Cappelletti.DoesNotTriggerOn) json.WriteStringValue(t);
        json.WriteEndArray();

        json.WriteString("evaluatedBy", "BridgeBidding.Cappelletti.EvaluateTrigger");
        json.WriteString("appliesAt", "BridgeBidding.Cappelletti.AppliesAt - true when the call IS a Cappelletti agreement");

        // The near-miss set: auctions that LOOK like Cappelletti but are outside the trigger
        // scope.  In exactly these positions the engine stamps the named gap onto the call it
        // returns, so a consumer can tell a natural answer from an agreement.  Everywhere else
        // (a 1H opening, say) nothing is stamped, because a Cappelletti caveat on every overcall
        // would be noise that hides the caveats that matter.
        json.WriteStartArray("nearMissGapsStampedOnTheCall");
        foreach (var gap in Cappelletti.StampedGaps) json.WriteStringValue(gap);
        json.WriteEndArray();
        json.WriteString("stampPrefix", UserText.CappellettiUnsupported);
        json.WriteString("readableThrough", "BridgeBidding.Cappelletti.GapNameOf(CallDetails)");
        json.WriteString("onTheWireThrough", "POST /suggest-bid with {\"explain\": true} -> explain.conventions[].gap / nearMissGap / supported, and explain.caveats");

        json.WriteStartArray("probedPositions");
        foreach (var probe in m.TriggerProbes)
        {
            json.WriteStartObject();
            json.WriteString("label", probe.Label);
            json.WriteString("dealer", probe.Dealer);
            json.WriteString("auction", probe.Auction);
            json.WriteString("seat", probe.Seat);
            json.WriteBoolean("cappellettiApplies", probe.Applies);
            json.WriteString("reason", probe.Reason);
            if (probe.NearMissGap != null) json.WriteString("nearMissGap", probe.NearMissGap);
            else json.WriteNull("nearMissGap");
            // The position the engine says it is bidding.  Null means this family has nothing to say
            // about the seat, which after the fundamentals work is only ever a non-1NT opening or an
            // unpassed-seat statement - never an interference or doubled-1NT position.
            if (probe.ModelledPosition != null) json.WriteString("modelledPosition", probe.ModelledPosition);
            else json.WriteNull("modelledPosition");
            json.WriteEndObject();
        }
        json.WriteEndArray();

        json.WriteString("reachedByProbe",
            m.TriggerProbes.Any(p => p.Applies)
                ? "The trigger fires in both the direct and the balancing seat, and - only with the " +
                  "CappellettiAfterPass agreement - for a passed hand in the balancing seat. It does not " +
                  "fire for a passed hand without that agreement, over a suit opening, over a 1NT that is " +
                  "no longer the contract or is our own, on the overcaller's second call, or over a " +
                  "doubled or redoubled 1NT."
                : "No probed position reached the trigger; the engine gate has changed.");
        json.WriteString("probeColumns",
            "cappellettiApplies says whether the ARTIFICIAL rungs are the agreement for this seat. " +
            "modelledPosition names what the engine does bid here when the family reaches it, so a " +
            "position that is answered by the interference ladder or the defensive agreement is still " +
            "reported even though cappellettiApplies is false; nearMissGap is the published gap this " +
            "seat falls into, and is null for every modelled position.");
        json.WriteEndObject();
    }

    private static void WriteOvercall(Utf8JsonWriter json, string variantId, VariantMeasurement m, string call)
    {
        var e = m.Overcalls[call];
        var role = m.RoleOf(call);

        json.WriteStartObject();
        json.WriteString("call", call);
        json.WriteString("engineToken", Token(call));
        json.WriteString("role", role);

        // ── Artificial vs natural: computed from what ShowHand published ──
        json.WriteString("denominationBid", e.DenominationBid);
        json.WriteStartArray("suitsShown");
        foreach (var suit in e.SuitsShown) json.WriteStringValue(suit);
        json.WriteEndArray();
        json.WriteString("naturalness", e.Naturalness);
        json.WriteBoolean("artificial", e.Naturalness == "artificial");
        json.WriteBoolean("denominationIsAmbiguous", e.SuitsShown.Count == 0 && e.DenominationBid != null);

        json.WriteStartObject("shows");
        json.WriteString("strength", e.StrengthSummary);
        if (e.PointsMin != null) json.WriteNumber("pointsMin", e.PointsMin.Value); else json.WriteNull("pointsMin");
        if (e.PointsMax != null) json.WriteNumber("pointsMax", e.PointsMax.Value); else json.WriteNull("pointsMax");
        json.WriteString("pointsMeasure", e.PointsMeasure);
        json.WriteStartObject("promisedLengths");
        foreach (var kv in e.PromisedLengths) json.WriteString(kv.Key, kv.Value);
        json.WriteEndObject();
        // Every bound the engine published, including the trim bounds that are NOT promises, so
        // a consumer can see exactly what ShowHand() returned rather than only the digest of it.
        json.WriteStartObject("publishedShape");
        foreach (var kv in e.PublishedShape) json.WriteString(kv.Key, kv.Value);
        json.WriteEndObject();
        if (e.IsBalanced != null) json.WriteBoolean("balanced", e.IsBalanced.Value); else json.WriteNull("balanced");
        json.WriteEndObject();

        // The engine's own per-rule text. One entry per rule behind the call, so an ambiguous
        // bid shows one entry per possible holding - which is the honest public meaning.
        json.WriteStartArray("ruleDescriptions");
        foreach (var d in e.RuleDescriptions) json.WriteStringValue(d);
        json.WriteEndArray();

        json.WriteStartObject("forcing");
        json.WriteBoolean("oneRound", e.Forcing1Round);
        json.WriteBoolean("toGame", e.ForcingToGame);
        json.WriteString("note", e.ForcingNote);
        json.WriteEndObject();

        // ── English text straight off the engine's own annotations ──
        json.WriteStartObject("explanation");
        json.WriteStartObject("en");
        json.WriteString("source", "BridgeBidding.CallAnnotation attached by the engine");
        json.WriteStartArray("annotations");
        foreach (var a in e.Annotations) json.WriteStringValue(a);
        json.WriteEndArray();
        json.WriteString("alert", e.Alert);
        json.WriteString("convention", e.Convention);
        json.WriteEndObject();

        // Greek: keyed by the MEASURED role, never by the denomination, so one table is correct
        // for both variants.  Composed from measured data wherever a sentence can be.
        var greek = GreekCopy.ForOvercall(role, m.DisplayName);
        json.WriteStartObject("el");
        json.WriteString("source", "NEW COPY - not engine-sourced, requires owner review (see greekCopyProvenance)");
        json.WriteBoolean("engineSourced", false);
        json.WriteBoolean("reviewedByOwner", false);
        json.WriteString("keyedByRole", role);
        json.WriteString("alert", greek.Alert);
        json.WriteString("short", greek.Short);
        json.WriteString("measured", GreekCopy.ComposeOvercall(
            e.Naturalness, e.SuitsShown, e.DenominationBid, e.PointsMin, e.PointsMax,
            e.IsBalanced, e.Forcing1Round));
        json.WriteEndObject();
        json.WriteEndObject();

        // ── Which probe hands the engine answered with THIS call ──
        json.WriteStartArray("selectedByProbeHands");
        foreach (var p in m.OvercallProbes.Where(p => string.Equals(p.Call, call, StringComparison.Ordinal)))
        {
            json.WriteStringValue(p.HandType);
        }
        json.WriteEndArray();

        json.WriteBoolean("hasResponses", e.HasResponses);
        json.WriteEndObject();
    }

    private static void WriteContinuations(Utf8JsonWriter json, string variantId, VariantMeasurement m)
    {
        json.WriteStartArray("continuations");
        foreach (var cont in m.Continuations)
        {
            json.WriteStartObject();
            json.WriteString("key", cont.Key);
            json.WriteString("after", cont.After);
            json.WriteString("seat", cont.Seat);
            json.WriteString("auction", cont.Auction);
            json.WriteString("auctionForEngine", cont.AuctionForEngine);
            if (cont.Purpose != null) json.WriteString("purpose", cont.Purpose);

            json.WriteStartArray("calls");
            foreach (var call in cont.Calls)
            {
                json.WriteStartObject();
                json.WriteString("call", call.Name);
                json.WriteString("engineToken", Token(call.Name));
                json.WriteString("shows", call.Shows);
                json.WriteBoolean("forcingOneRound", call.Forcing1Round);
                json.WriteBoolean("forcingToGame", call.ForcingToGame);
                json.WriteStartArray("suitsShown");
                foreach (var s in call.SuitsShown) json.WriteStringValue(s);
                json.WriteEndArray();
                json.WriteStartObject("publishedShape");
                foreach (var kv in call.PublishedShape) json.WriteString(kv.Key, kv.Value);
                json.WriteEndObject();
                if (call.PointsMin != null) json.WriteNumber("pointsMin", call.PointsMin.Value); else json.WriteNull("pointsMin");
                if (call.PointsMax != null) json.WriteNumber("pointsMax", call.PointsMax.Value); else json.WriteNull("pointsMax");

                json.WriteStartObject("explanation");
                json.WriteStartObject("en");
                json.WriteString("source", "BridgeBidding.CallAnnotation attached by the engine");
                json.WriteStartArray("annotations");
                foreach (var a in call.Annotations) json.WriteStringValue(a);
                json.WriteEndArray();
                json.WriteEndObject();
                json.WriteStartObject("el");
                json.WriteString("source", "NEW COPY - not engine-sourced, requires owner review (see greekCopyProvenance)");
                json.WriteBoolean("engineSourced", false);
                json.WriteBoolean("reviewedByOwner", false);
                json.WriteString("short", GreekCopy.Compose(
                    cont.Key + "|" + (call.GreekKey ?? (call.IsRelayAsk ? "relay" : call.Name)),
                    call.Name, call.SuitsShown,
                    call.PointsMin, call.PointsMax, call.Forcing1Round, call.ForcingToGame));
                json.WriteEndObject();
                json.WriteEndObject();

                json.WriteBoolean("isRelayAsk", call.IsRelayAsk);
                json.WriteBoolean("isMinorSuitAsk", call.IsMinorSuitAsk);
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    private static void WriteUnsupported(Utf8JsonWriter json)
    {
        json.WriteStartObject("unsupported");

        json.WriteStartObject("cappellettiFamily");
        json.WriteString("support",
            BiddingIdentifiers.SupportForConvention(BiddingIdentifiers.Cappelletti).ToString().ToLowerInvariant());
        json.WriteString("supportDerivedFrom",
            "BridgeBidding.Cappelletti.ReportedGaps: Full when the engine reports zero gaps, Partial when " +
            "it reports any. Not a constant - empty the array by actually implementing the positions and " +
            "this value changes by itself.");
        json.WriteString("source",
            "BridgeBidding.Cappelletti.ReportedGaps - the same array the registry publishes through " +
            "BiddingIdentifiers.UnsupportedContinuationsForConvention");
        json.WriteString("meaning",
            "'partial' does NOT mean unselectable. Every position still returns a legal call; the positions " +
            "listed below fall through to the generic competitive ladder and must not be presented to a " +
            "user as part of the convention. Since this document was first published the engine also STAMPS " +
            "the gap name onto the call it returns in those positions, readable through " +
            "Cappelletti.GapNameOf and on the wire through POST /suggest-bid {\"explain\": true}.");
        json.WriteStartArray("gaps");
        foreach (var gap in BiddingIdentifiers.UnsupportedContinuationsForConvention(BiddingIdentifiers.Cappelletti))
        {
            json.WriteStringValue(gap);
        }
        json.WriteEndArray();
        json.WriteNumber("reportedGapCount", Cappelletti.ReportedGaps.Length);

        // The classification tells a consumer what it can DO with each name: a stamped gap can be
        // read back off a suggested call, a scope gap explains why the convention never fired, and
        // a continuation gap names an agreement this build does not bid at all.
        json.WriteStartArray("stampedGaps");
        foreach (var gap in Cappelletti.StampedGaps) json.WriteStringValue(gap);
        json.WriteEndArray();
        json.WriteStartArray("scopeGaps");
        foreach (var gap in Cappelletti.ScopeGaps) json.WriteStringValue(gap);
        json.WriteEndArray();
        json.WriteStartArray("continuationGaps");
        foreach (var gap in Cappelletti.ContinuationGaps) json.WriteStringValue(gap);
        json.WriteEndArray();
        json.WriteString("stampedGapsMeaning",
            "The gaps the engine can stamp onto a call, i.e. exactly the set Cappelletti.GapNameOf can " +
            "return. Each is produced by a reachable position and pinned by test.");
        json.WriteString("scopeGapsMeaning",
            "Trigger-scope statements reported by Cappelletti.EvaluateTrigger as the reason a position is " +
            "outside the agreement. Deliberately NOT stamped on the call.");
        json.WriteString("continuationGapsMeaning",
            "Unimplemented continuations of an otherwise applicable agreement. Published so no consumer " +
            "describes them as part of the treatment; never claimed by an annotation.");
        json.WriteEndObject();

        // Included so this document is self-describing about the sibling system that shares the
        // same POST /suggest-bid request. Verbatim from the engine's own list.
        json.WriteStartObject("precisionClubSystem");
        json.WriteString("support",
            BiddingIdentifiers.SupportForSystem(BiddingIdentifiers.PrecisionClub).ToString().ToLowerInvariant());
        json.WriteString("source", "BridgeBidding.PrecisionClub.ReportedGaps - the names the fall-through can actually attach to a call");
        json.WriteStartArray("reportedGaps");
        foreach (var gap in PrecisionClub.ReportedGaps) json.WriteStringValue(gap);
        json.WriteEndArray();
        json.WriteNumber("reportedGapCount", PrecisionClub.ReportedGaps.Length);
        json.WriteString("interaction",
            "Precision Club shares its defence to an opponent's opening with the standard system, so a " +
            "partnership may configure PrecisionClub AND one Cappelletti variant: it gets Precision openings " +
            "and Cappelletti defence over the opponents' 1NT.");
        json.WriteEndObject();

        json.WriteEndObject();
    }

    private static void WriteGreekProvenance(Utf8JsonWriter json)
    {
        json.WriteStartObject("greekCopyProvenance");
        json.WriteBoolean("engineCarriesGreek", false);
        json.WriteString("engineEvidence",
            "GET /bidding-options publishes explanations.languages = [\"en\"] and states that no Greek " +
            "explanation text exists anywhere in the engine. BridgeBidding.UserText holds English strings " +
            "only. Every Greek string in this document is therefore NEW COPY.");
        json.WriteBoolean("requiresOwnerReview", true);
        json.WriteString("status",
            "DRAFT. Authored for this export as data in GreekCopy, not invented to look authoritative. " +
            "It must not be shipped to Tutor or Live Coach as final copy until the owner has reviewed it.");
        json.WriteString("registerMatchedAgainst",
            "greta-bidding-integration/src/locales/el/settings.json (read-only). Terminology reused from " +
            "that file: major = 'mazer', minor = 'miner', double = 'kontr', redouble = 'rekontr', pass = " +
            "'Pas', overcall = 'paremvasi', advancer = 'synehizomenos', game = 'grem'/'mans', slam = " +
            "'slam', run-out = 'fygi', artificial = 'tehnito', suit = 'hroma', long suit = 'makry hroma', " +
            "ask = 'rotima', opening = 'anoigma', rebid = 'epanadilosi'. Greek is written in the Greek " +
            "alphabet in the JSON; this transliteration is only a note for reviewers.");
        json.WriteString("whatIsNotTranslated",
            "The engine's own English alert strings are reproduced verbatim under explanation.en and are " +
            "NOT translated, so a consumer can always fall back to the authoritative text.");
        json.WriteEndObject();
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Measurement
    // ══════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// The order calls are written in: the family in bidding order, Double first.  Each entry
    /// carries BOTH the readable name used in this document and the token the engine parses,
    /// because <see cref="Call.Parse"/> accepts only "X" for a double and throws on "Double".
    /// </summary>
    private static readonly (string Name, Call Token)[] FamilyCalls =
    {
        ("Double", Call.Double),
        ("2C", Bid._2C),
        ("2D", Bid._2D),
        ("2H", Bid._2H),
        ("2S", Bid._2S),
        ("2NT", Bid._2NT),
    };

    /// <summary>The roles, in the order the family describes them.</summary>
    private static readonly string[] RoleOrder =
    {
        RolePenalty, RoleOneSuited, RoleBothMajors, RoleHeartsAndMinor, RoleSpadesAndMinor, RoleBothMinors,
    };

    private const string RolePenalty = "penaltyDouble";
    private const string RoleOneSuited = "oneLongSuit";
    private const string RoleBothMajors = "bothMajors";
    private const string RoleHeartsAndMinor = "majorAndMinor:hearts";
    private const string RoleSpadesAndMinor = "majorAndMinor:spades";
    private const string RoleBothMinors = "bothMinors";
    private const string RoleUnassigned = "unassigned";

    /// <summary>
    /// Archetypal overcaller hands. Taken from the measured fixtures in
    /// TestBridgeBidder/CappellettiTests.cs so the probe exercises hands the engine is
    /// already tested against, not hands invented for this document.
    /// </summary>
    private static readonly (string HandType, string Pbn)[] OvercallProbeHands =
    {
        ("oneLongSuit:spades",   "AQJ987.62.54.432"),
        ("oneLongSuit:hearts",   "632.AQJ987.54.43"),
        ("oneLongSuit:diamonds", "62.543.AKQJ987.3"),
        ("oneLongSuit:clubs",    "62.543.3.AKQJ987"),
        ("bothMajors",           "KQJ98.AQ987.5.43"),
        ("majorAndMinor:hearts", "6.AQJ98.73.KQJ98"),
        ("majorAndMinor:spades", "AQJ98.62.KQJ98.4"),
        ("bothMinors",           "62.5.AQJ98.KQJ98"),
        ("penaltyDouble",        "KQJ9.AQT.KJ9.T87"),
    };

    private const string AdvancerProbeHand = "KJ98.987.5432.76";

    private sealed class VariantMeasurement
    {
        public string Id = "";
        public string DisplayName = "";
        public string OneSuitedCall = "";
        public string BothMajorsCall = "";
        public string RelayCall = "";
        public string RelayPassedWithHearts = "";
        public List<string> OvercallOrder = new();
        public Dictionary<string, OvercallMeasurement> Overcalls = new(StringComparer.Ordinal);
        public List<ProbeResult> OvercallProbes = new();
        public List<TriggerProbe> TriggerProbes = new();
        public List<ContinuationMeasurement> Continuations = new();

        public string CallProducingRole(string role) =>
            OvercallProbes
                .Where(p => p.Role == role)
                .Select(p => p.Call)
                .Distinct(StringComparer.Ordinal)
                .SingleOrDefault() ?? "(none)";

        public string RoleOf(string call)
        {
            var roles = OvercallProbes.Where(p => p.Call == call)
                                      .Select(p => p.Role)
                                      .Distinct(StringComparer.Ordinal)
                                      .ToList();
            if (roles.Count == 0) return RoleUnassigned;
            if (roles.Count == 1) return roles[0];
            // Several one-suited hands share a call by definition; they all carry the same role.
            return roles[0];
        }
    }

    private sealed record ProbeResult(string HandType, string Pbn, string Role, string Call);

    private sealed record TriggerProbe(
        string Label, string Dealer, string Seat, string Auction, bool Applies,
        string Reason, string? NearMissGap, string? ModelledPosition);

    private sealed class OvercallMeasurement
    {
        public string Call = "";
        public string? DenominationBid;
        /// <summary>Suits the engine PROMISES length in (published minimum >= 3).</summary>
        public List<string> SuitsShown = new();
        /// <summary>Promised minimum length per promised suit.</summary>
        public Dictionary<string, string> PromisedLengths = new();
        /// <summary>Every bound ShowHand() published, promises and trim bounds alike.</summary>
        public Dictionary<string, string> PublishedShape = new();
        public List<string> RuleDescriptions = new();
        public string Naturalness = "";
        public int? PointsMin;
        public int? PointsMax;
        public string PointsMeasure = "unspecified";
        public string StrengthSummary = "";
        public bool? IsBalanced;
        public bool Forcing1Round;
        public bool ForcingToGame;
        public string ForcingNote = "";
        public List<string> Annotations = new();
        public string? Alert;
        public string? Convention;
        public bool HasResponses;
    }

    private sealed class ContinuationMeasurement
    {
        public string Key = "";
        public string After = "";
        public string Seat = "";
        public string Auction = "";
        /// <summary>The same auction in the tokens <see cref="Call.Parse"/> accepts.</summary>
        public string AuctionForEngine = "";
        public string? Purpose;
        public List<ContinuationCall> Calls = new();
    }

    private sealed class ContinuationCall
    {
        public string Name = "";
        public string Shows = "";
        public List<string> SuitsShown = new();
        public Dictionary<string, string> PublishedShape = new();
        public int? PointsMin;
        public int? PointsMax;
        public bool Forcing1Round;
        public bool ForcingToGame;
        public List<string> Annotations = new();
        public bool IsRelayAsk;
        public bool IsMinorSuitAsk;
        /// <summary>
        /// Set only when the same call NAME carries two different meanings inside one block, so
        /// the Greek copy can tell them apart.  The relay answer is the case: Pass means "hearts"
        /// under the Modified treatment and is a pure safety fallback under the standard one.
        /// </summary>
        public string? GreekKey;
    }

    private static VariantMeasurement MeasureVariant(string variantId)
    {
        var m = new VariantMeasurement
        {
            Id = variantId,
            DisplayName = variantId == BiddingIdentifiers.ModifiedCappelletti
                ? UserText.ModifiedCappelletti
                : UserText.Cappelletti,
        };

        // ── 1. Probe the overcall with archetypal hands and invert the result ──
        foreach (var (handType, pbn) in OvercallProbeHands)
        {
            var call = Suggest(DealFor("N", 2, pbn), "1NT", variantId);
            m.OvercallProbes.Add(new ProbeResult(handType, pbn, RoleOfHandType(handType), call));
        }

        m.OneSuitedCall = m.CallProducingRole(RoleOneSuited);
        m.BothMajorsCall = m.CallProducingRole(RoleBothMajors);

        // ── 2. Enumerate everything the engine offers in the trigger position ──
        var choices = ChoicesFor(DealFor("N", 2, AdvancerProbeHand), "1NT", variantId);
        foreach (var (familyCall, familyToken) in FamilyCalls)
        {
            if (!choices.TryGetValue(familyToken, out var details)) continue;
            var measured = MeasureOvercall(familyCall, details);
            // Naturalness depends on the measured ROLE as well as the published suits, and the
            // role is only known once every probe has been inverted - so it is finalised here.
            measured.Naturalness = NaturalnessOf(measured, m.RoleOf(familyCall));
            m.Overcalls[familyCall] = measured;
        }
        m.OvercallOrder = m.Overcalls.Keys.ToList();

        // ── 3. The relay: measured, including the Modified pass-with-hearts ──
        m.RelayCall = FindRelayCall(variantId, m);
        foreach (var (handType, pbn) in OvercallProbeHands)
        {
            if (!handType.StartsWith("oneLongSuit:", StringComparison.Ordinal)) continue;
            var auction = $"1NT {m.OneSuitedCall} Pass {m.RelayCall} Pass";
            var answer = Suggest(DealFor("N", 2, pbn), auction, variantId);
            if (handType == "oneLongSuit:hearts") m.RelayPassedWithHearts = answer;
        }

        // ── 4. Trigger positions, including the ones that must NOT fire ──
        m.TriggerProbes = ProbeTriggerPositions(variantId);

        // ── 5. Responses after each overcall, and the overcaller's relay answer ──
        foreach (var familyCall in m.OvercallOrder)
        {
            m.Continuations.Add(MeasureAdvancer(variantId, familyCall, m));
        }
        m.Continuations.Add(MeasureRelayAnswer(variantId, m));
        m.Continuations.Add(MeasureCorrectionAfterPass(variantId, m));
        m.Continuations.Add(MeasureMinorAskAnswer(variantId, m));
        m.Continuations.Add(MeasureMajorInviteAnswer(variantId, m));

        return m;
    }

    private static string RoleOfHandType(string handType) => handType switch
    {
        "bothMajors" => RoleBothMajors,
        "bothMinors" => RoleBothMinors,
        "penaltyDouble" => RolePenalty,
        "majorAndMinor:hearts" => RoleHeartsAndMinor,
        "majorAndMinor:spades" => RoleSpadesAndMinor,
        _ when handType.StartsWith("oneLongSuit:", StringComparison.Ordinal) => RoleOneSuited,
        _ => RoleUnassigned,
    };

    private static OvercallMeasurement MeasureOvercall(string callName, CallDetails details)
    {
        var shown = details.ShowHand();
        var e = new OvercallMeasurement { Call = callName };

        if (details.Call is Bid bid && bid.Suit is Suit suit) e.DenominationBid = suit.ToString();

        // Two different things are published by ShowHand() and they must not be conflated:
        //   - a PROMISE of length, e.g. 5+ hearts behind the both-majors bid;
        //   - a BOUND derived by HandSummary.TrimShape(), e.g. "at most 3 clubs" once 10 cards
        //     are accounted for elsewhere, or the 2-5 every suit a balanced hand can hold.
        // A bound is not a promise, so a suit counts as SHOWN only when its published minimum
        // is a real length. The full bounds are still emitted under publishedShape.
        foreach (var s in Card.Suits)
        {
            var shape = shown.Suits[s].Shape;
            if (shape == null) continue;
            var range = shape.Value.Min == shape.Value.Max
                ? shape.Value.Min.ToString()
                : $"{shape.Value.Min}-{shape.Value.Max}";
            e.PublishedShape[s.ToString()] = range;
            if (shape.Value.Min >= PromisedLengthFloor)
            {
                e.SuitsShown.Add(s.ToString());
                e.PromisedLengths[s.ToString()] = $"{shape.Value.Min}+";
            }
        }

        // Naturalness is COMPUTED from the promised suits and the measured role, never asserted.
        e.Naturalness = NaturalnessOf(e, role: null);

        if (shown.Points != null)
        {
            e.PointsMin = shown.Points.Value.Min;
            e.PointsMax = shown.Points.Value.Max == 40 ? (int?)null : shown.Points.Value.Max;
            e.PointsMeasure = shown.HighCardPoints != null && shown.StartingPoints == null
                ? "highCardPoints"
                : shown.StartingPoints != null && shown.HighCardPoints == null
                    ? "startingPoints"
                    : "points";
        }
        e.IsBalanced = shown.IsBalanced;

        if (details.Properties != null)
        {
            e.Forcing1Round = details.Properties.Forcing1Round;
            e.ForcingToGame = details.Properties.ForcingToGame;
            e.HasResponses = details.Properties.PartnerBids != null;
        }
        e.ForcingNote = e.Forcing1Round
            ? "The engine registered this call with Forcing1Round: partner must answer."
            : e.ForcingToGame
                ? "The engine registered this call with ForcingToGame."
                : "Not forcing. An overcall in this family does not oblige partner to bid; the " +
                  "advances below are offered, not demanded, except where a response is itself " +
                  "marked forcingOneRound.";

        foreach (var annotation in details.Annotations)
        {
            var text = $"{annotation.Type}: {annotation.Text}";
            if (!e.Annotations.Contains(text, StringComparer.Ordinal)) e.Annotations.Add(text);
            if (annotation.Type == CallAnnotation.AnnotationType.Alert && e.Alert == null)
                e.Alert = annotation.Text;
            if (annotation.Type == CallAnnotation.AnnotationType.Convention && e.Convention == null)
                e.Convention = annotation.Text;
        }

        // Descriptions and strength come last: both read the annotations and the promised suits.
        e.RuleDescriptions = details.GetCallDescriptions()
            .SelectMany(d => d)
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        e.StrengthSummary = DescribeStrength(e, shown);
        return e;
    }

    /// <summary>
    /// The published minimum length that counts as a promise rather than as a trim bound.
    /// Three is the floor: the balanced constraint publishes 2-5 in every suit (a bound, not a
    /// promise), while every genuine suit promise in this family is 3+ or longer.
    ///
    /// INTERNAL, not private, because the POST /suggest-bid explain capability derives
    /// artificial-vs-natural from the same distinction and must not be allowed to use a different
    /// floor: two floors would mean the wire and the authoritative document disagree about whether
    /// a Modified Cappelletti 2D promises diamonds.
    /// </summary>
    internal const int PromisedLengthFloor = 3;

    private static string NaturalnessOf(OvercallMeasurement e, string? role)
    {
        if (e.DenominationBid == null)
        {
            // A double or a notrump call names no suit, so it is artificial unless it is the
            // penalty double, whose meaning IS the denomination it sits on.
            return e.Call == "Double" ? "natural" : "artificial";
        }
        var promisesBidSuit = e.SuitsShown.Contains(e.DenominationBid, StringComparer.Ordinal);
        if (!promisesBidSuit) return "artificial";
        // It shows the suit it names, but the role promises a second suit that is NOT named.
        return role != null && role.StartsWith("majorAndMinor:", StringComparison.Ordinal)
            ? "naturalPlusUndisclosedSuit"
            : "natural";
    }

    private static string DescribeStrength(OvercallMeasurement e, HandSummary shown)
    {
        var parts = new List<string>();
        if (shown.Points != null)
        {
            var max = shown.Points.Value.Max >= 40 ? "no upper limit" : $"up to {shown.Points.Value.Max}";
            parts.Add($"{shown.Points.Value.Min}+ points ({max})");
        }
        if (shown.HighCardPoints != null)
        {
            var max = shown.HighCardPoints.Value.Max >= 40 ? "no upper limit" : $"up to {shown.HighCardPoints.Value.Max}";
            parts.Add($"{shown.HighCardPoints.Value.Min}+ HCP ({max})");
        }
        if (shown.StartingPoints != null) parts.Add("measured in starting points");
        if (shown.IsBalanced == true) parts.Add("balanced");
        if (shown.IsBalanced == false) parts.Add("unbalanced");
        foreach (var s in e.SuitsShown) parts.Add($"{e.PromisedLengths[s]} {s.ToLowerInvariant()}");
        return parts.Count == 0 ? "no strength or shape published by the intersection of the engine's rules" : string.Join("; ", parts);
    }

    /// <summary>
    /// Finds the relay ask the engine actually offers, by looking for the advancer's call that
    /// the engine marked forcing with the relay convention text - not by hard-coding 2D or 2H.
    /// </summary>
    private static string FindRelayCall(string variantId, VariantMeasurement m)
    {
        var auction = $"1NT {m.OneSuitedCall} Pass";
        var choices = ChoicesFor(DealFor("N", 4, AdvancerProbeHand), auction, variantId);
        foreach (var kv in choices)
        {
            var props = kv.Value.Properties;
            if (props == null || !props.Forcing1Round) continue;
            var isRelay = kv.Value.Annotations.Any(a =>
                a.Type == CallAnnotation.AnnotationType.Convention &&
                a.Text == UserText.CappellettiRelay);
            if (isRelay) return Display(kv.Key);
        }
        return "(none)";
    }

    private static List<TriggerProbe> ProbeTriggerPositions(string variantId)
    {
        // Labels are load-bearing: CappellettiDefinitionsExportTests selects the passed-hand, the
        // after-pass and the balancing-seat probes by substring, so those phrases may appear in one
        // label each.  The toggle rows say "after-pass" rather than "passed hand" for that reason.
        // The fifth field overrides the convention specification; empty means this variant alone.
        var probes = new (string Label, string Dealer, int Seat, string Auction, string Modifiers)[]
        {
            ("direct seat, dealer North", "N", 2, "1NT", ""),
            ("direct seat, dealer East", "E", 2, "1NT", ""),
            ("direct seat, dealer South", "S", 2, "1NT", ""),
            ("direct seat, dealer West", "W", 2, "1NT", ""),
            ("balancing seat", "N", 4, "1NT Pass Pass", ""),
            ("passed hand: opened with Pass, RoleRound is 2", "W", 1, "Pass 1NT Pass Pass", ""),
            ("after-pass agreement ON: the same seat with the toggle agreed", "W", 1, "Pass 1NT Pass Pass", "CappellettiAfterPass"),
            ("opponent opened 1H, not 1NT", "N", 2, "1H", ""),
            ("opponent opened 1C, not 1NT", "N", 2, "1C", ""),
            ("opponent opened 2NT, not 1NT", "N", 2, "2NT", ""),
            ("the opponents' 1NT is an OVERCALL of our opening, not an opening", "N", 4, "1D Pass 1NT", ""),
            ("1NT is no longer the contract: they transferred", "N", 2, "1NT Pass 2H", ""),
            ("overcaller's second call, not the first", "N", 2, "1NT Pass Pass 2C Pass Pass", ""),
            ("our side opened: 1NT is our contract", "N", 1, "1NT Pass", ""),
            ("the opponents redoubled our penalty double", "N", 2, "1NT X Pass Pass XX", ""),
            ("advancer facing a redouble of the penalty double", "N", 4, "1NT X XX", ""),
            ("an opponent bid over our artificial overcall", "N", 4, "1NT 2C 2D", ""),
            ("an opponent doubled our artificial overcall", "N", 4, "1NT 2C X", ""),
            ("an opponent bid over our relay", "N", 2, "1NT 2C Pass 2D 3C", ""),
        };

        var result = new List<TriggerProbe>();
        foreach (var (label, dealer, seat, auction, modifiers) in probes)
        {
            var conventions = string.IsNullOrEmpty(modifiers) ? variantId : variantId + "," + modifiers;
            try
            {
                var ps = PositionFor(DealFor(dealer, seat, AdvancerProbeHand), auction, conventions);
                var evaluation = Cappelletti.EvaluateTrigger(ps);
                result.Add(new TriggerProbe(label, dealer, SeatName(dealer, seat), auction,
                    evaluation.Applies, evaluation.Reason, evaluation.Gap, evaluation.Position));
            }
            catch (Exception ex)
            {
                // A position the engine cannot even parse is not a trigger; record it honestly.
                result.Add(new TriggerProbe(
                    label + " [probe raised " + ex.GetType().Name + "]", dealer, SeatName(dealer, seat),
                    auction, false, "the engine could not evaluate this position: " + ex.GetType().Name,
                    null, null));
            }
        }
        return result;
    }

    private static string SeatName(string dealer, int seat)
    {
        // Direction is { N, E, S, W } in clockwise order, so seat 1 is the dealer, seat 2 the
        // dealer's left-hand opponent, and so on.
        var order = new[] { Direction.N, Direction.E, Direction.S, Direction.W };
        var start = Array.IndexOf(order, Enum.Parse<Direction>(dealer));
        return FullSeatName(order[(start + seat - 1) % 4]);
    }

    private static string FullSeatName(Direction d) => d switch
    {
        Direction.N => "North",
        Direction.E => "East",
        Direction.S => "South",
        _ => "West",
    };

    private static ContinuationMeasurement MeasureAdvancer(string variantId, string overcall, VariantMeasurement m)
    {
        var auction = $"1NT {overcall} Pass";
        var cont = new ContinuationMeasurement
        {
            Key = "advancerAfter" + AdvancerKeySuffix(m, overcall),
            After = overcall,
            Seat = "advancer (partner of the overcaller)",
            Auction = auction,
            AuctionForEngine = Tokenize(auction),
            Purpose = PurposeOf(m, overcall),
        };
        var choices = ChoicesFor(DealFor("N", 4, AdvancerProbeHand), Tokenize(auction), variantId);
        foreach (var kv in Ordered(choices))
        {
            cont.Calls.Add(MeasureContinuationCall(kv.Value));
        }
        return cont;
    }

    /// <summary>
    /// Names a continuation block by the ROLE the overcall carries, resolved from the probe.
    /// Keying by role rather than by denomination is what keeps the Greek copy correct for
    /// both variants: "advancerAfterOneSuited" means 2C under the standard treatment and 2D
    /// under the modified one, and the copy is the same for both because the role is.
    /// </summary>
    private static string AdvancerKeySuffix(VariantMeasurement m, string overcall) =>
        m.RoleOf(overcall) switch
        {
            RoleOneSuited => "OneSuited",
            RoleBothMajors => "BothMajors",
            RoleHeartsAndMinor => "HeartsAndMinor",
            RoleSpadesAndMinor => "SpadesAndMinor",
            RoleBothMinors => "BothMinors",
            RolePenalty => "PenaltyDouble",
            _ => "Unknown:" + overcall,
        };

    private static string? PurposeOf(VariantMeasurement m, string overcall)
    {
        if (overcall == m.OneSuitedCall)
            return $"Responses to the ONE-LONG-SUIT overcall. The relay ask is {m.RelayCall}; it is forcing " +
                   "one round and obliges the overcaller to name the suit. Passing the overcall shows " +
                   "length in the denomination actually bid and asks partner to correct if that is not " +
                   "their suit.";
        if (overcall == m.BothMajorsCall)
            return "Responses to the BOTH-MAJORS overcall. Note that passing promises length in the " +
                   "denomination partner bid - which is NOT either of the majors the call describes.";
        if (overcall == "2H" || overcall == "2S")
            return "Responses to a MAJOR-AND-A-MINOR overcall. 2NT asks for the minor and is forcing one round.";
        if (overcall == "2NT")
            return "Responses to the BOTH-MINORS overcall.";
        if (overcall == "Double")
            return "Responses to the PENALTY DOUBLE. Pass defends; a two-level suit is a weak run-out.";
        return null;
    }

    private static ContinuationMeasurement MeasureRelayAnswer(string variantId, VariantMeasurement m)
    {
        var auction = $"1NT {m.OneSuitedCall} Pass {m.RelayCall} Pass";
        var cont = new ContinuationMeasurement
        {
            Key = "overcallerRelayAnswer",
            After = $"{m.OneSuitedCall} then the {m.RelayCall} relay",
            Seat = "overcaller",
            Auction = auction,
            AuctionForEngine = Tokenize(auction),
            Purpose = "The overcaller names the six-card suit in answer to the relay. The suit comes from " +
                      "the hand, not from the bid - this is the point of the convention.",
        };

        var byHand = new List<(string HandType, string Pbn, string Call)>();
        foreach (var (handType, pbn) in OvercallProbeHands)
        {
            if (!handType.StartsWith("oneLongSuit:", StringComparison.Ordinal)) continue;
            var call = Suggest(DealFor("N", 2, pbn), auction, variantId);
            byHand.Add((handType, pbn, call));
        }

        // The offered set is the same whichever one-suited hand is held, so enumerate once.
        var choices = ChoicesFor(DealFor("N", 2, byHand[0].Pbn), auction, variantId);
        // MEASURED, not assumed: does the hearts hand answer the relay with Pass?  That is the
        // defining detail of the Modified treatment and it is what decides the Greek copy below.
        var passShowsHearts = byHand.Any(b => b.HandType == "oneLongSuit:hearts" && b.Call == "Pass");
        foreach (var kv in Ordered(choices))
        {
            var call = MeasureContinuationCall(kv.Value);
            var suit = byHand.FirstOrDefault(b => b.Call == Display(kv.Key)).HandType;
            if (suit != null)
            {
                call.Shows = $"named in answer to the relay by a hand holding {suit.Replace("oneLongSuit:", "")}";
            }
            if (kv.Key.Equals(Call.Pass))
            {
                call.GreekKey = passShowsHearts ? "heartsPassModified" : "relayFallbackPass";
                if (passShowsHearts)
                {
                    call.Shows = $"PASS of the {m.RelayCall} relay shows HEARTS. The one-suited bid is " +
                                 $"{m.OneSuitedCall}, so its cheapest relay is {m.RelayCall} - above hearts " +
                                 "- and there is no room to name hearts. Measured: a hand holding " +
                                 "oneLongSuit:hearts answers the relay with Pass.";
                }
            }
            cont.Calls.Add(call);
        }

        // Record the measured hand-by-hand answer, which is the evidence for the pass above.
        foreach (var (handType, pbn, call) in byHand)
        {
            var existing = cont.Calls.FirstOrDefault(c => c.Name == call);
            if (existing == null) continue;
            existing.Annotations = existing.Annotations
                .Concat(new[] { $"probe {handType} ({pbn}) -> {call}" })
                .ToList();
        }
        return cont;
    }

    private static ContinuationMeasurement MeasureCorrectionAfterPass(string variantId, VariantMeasurement m)
    {
        // The overcaller only gets this turn when the 1NT opener has reopened, so the auction is
        // necessarily contested. 1NT - overcall - Pass - Pass - Double puts us there.
        var auction = $"1NT {m.OneSuitedCall} Pass Pass Double";
        var cont = new ContinuationMeasurement
        {
            Key = "overcallerCorrectionAfterPass",
            After = $"{m.OneSuitedCall} passed by partner, then reopened by the opponents",
            Seat = "overcaller",
            Auction = auction,
            AuctionForEngine = Tokenize(auction),
            Purpose = "The overcaller's correction after partner passed the one-suited bid. Partner's pass " +
                      "promised length in the denomination WE bid; if that is not our suit we must say so, " +
                      "which is the whole reason the bid is artificial.",
        };
        var choices = ChoicesFor(DealFor("N", 2, OvercallProbeHands[1].Pbn), Tokenize(auction), variantId);
        foreach (var kv in Ordered(choices))
        {
            cont.Calls.Add(MeasureContinuationCall(kv.Value));
        }
        return cont;
    }

    private static ContinuationMeasurement MeasureMinorAskAnswer(string variantId, VariantMeasurement m)
    {
        // Over a major-and-a-minor bid, 2NT asks for the minor. Hearts is the same denomination in
        // both variants, so 2H is a valid major-and-minor overcall for either.
        var auction = "1NT 2H Pass 2NT Pass";
        var cont = new ContinuationMeasurement
        {
            Key = "overcallerMinorAskAnswer",
            After = "2H (hearts and a minor) then the 2NT minor-suit ask",
            Seat = "overcaller",
            Auction = auction,
            AuctionForEngine = Tokenize(auction),
            Purpose = "The overcaller names the minor in answer to the 2NT ask. The ask is forcing one " +
                      "round, so this position must always produce a call.",
        };
        var choices = ChoicesFor(DealFor("N", 2, OvercallProbeHands[5].Pbn), auction, variantId);
        foreach (var kv in Ordered(choices))
        {
            cont.Calls.Add(MeasureContinuationCall(kv.Value));
        }
        return cont;
    }

    private static ContinuationMeasurement MeasureMajorInviteAnswer(string variantId, VariantMeasurement m)
    {
        var auction = $"1NT {m.BothMajorsCall} Pass 2NT Pass";
        var cont = new ContinuationMeasurement
        {
            Key = "overcallerMajorInviteAnswer",
            After = $"{m.BothMajorsCall} (both majors) then the 2NT balanced game invitation",
            Seat = "overcaller",
            Auction = auction,
            AuctionForEngine = Tokenize(auction),
            Purpose = "The overcaller answers partner's balanced game invitation: sign off in 3H on a " +
                      "minimum, accept in 4H on a maximum. Only hearts is offered, because the " +
                      "both-majors overcall is unreachable with a six-card major - the one-suited rung " +
                      "for that suit is declared first and always wins - so this position is always " +
                      "exactly 5-5.",
        };
        var choices = ChoicesFor(DealFor("N", 2, OvercallProbeHands[4].Pbn), auction, variantId);
        foreach (var kv in Ordered(choices))
        {
            cont.Calls.Add(MeasureContinuationCall(kv.Value));
        }
        return cont;
    }

    private static ContinuationCall MeasureContinuationCall(CallDetails details)
    {
        var shown = details.ShowHand();
        var c = new ContinuationCall { Name = Display(details.Call) };

        foreach (var s in Card.Suits)
        {
            var shape = shown.Suits[s].Shape;
            if (shape == null) continue;
            c.PublishedShape[s.ToString()] = shape.Value.Min == shape.Value.Max
                ? shape.Value.Min.ToString()
                : $"{shape.Value.Min}-{shape.Value.Max}";
            // Same floor as the overcalls: a trim bound is not a promise of length.
            if (shape.Value.Min >= PromisedLengthFloor) c.SuitsShown.Add(s.ToString());
        }
        if (shown.Points != null)
        {
            c.PointsMin = shown.Points.Value.Min;
            c.PointsMax = shown.Points.Value.Max >= 40 ? null : shown.Points.Value.Max;
        }

        var descriptors = details.GetCallDescriptions()
            .SelectMany(d => d)
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        c.Shows = descriptors.Count > 0
            ? string.Join(" | ", descriptors)
            : (c.SuitsShown.Count > 0
                ? string.Join(", ", c.SuitsShown.Select(s => $"{shown.Suits[Enum.Parse<Suit>(s)].Shape!.Value.Min}+ {s.ToLowerInvariant()}"))
                : "no hand requirement: this is the rung that always answers");

        if (shown.IsBalanced == true) c.Shows += " (balanced)";

        if (details.Properties != null)
        {
            c.Forcing1Round = details.Properties.Forcing1Round;
            c.ForcingToGame = details.Properties.ForcingToGame;
        }
        foreach (var annotation in details.Annotations)
        {
            var text = $"{annotation.Type}: {annotation.Text}";
            if (!c.Annotations.Contains(text, StringComparer.Ordinal)) c.Annotations.Add(text);
            if (annotation.Type == CallAnnotation.AnnotationType.Convention)
            {
                if (annotation.Text == UserText.CappellettiRelay) c.IsRelayAsk = true;
                if (annotation.Text == UserText.CappellettiMinorAsk) c.IsMinorSuitAsk = true;
            }
        }
        return c;
    }

    /// <summary>Deterministic order: Pass, Double, Redouble, then bids ascending.</summary>
    private static IEnumerable<KeyValuePair<Call, CallDetails>> Ordered(PositionCalls choices) =>
        choices.OrderBy(kv => kv.Key is Bid b ? (3 + b.Level * 5 + (int)b.Strain) : kv.Key.Equals(Call.Pass) ? 0 : 1);

    // ── Engine driving ─────────────────────────────────────────────────────────

    /// <summary>
    /// The engine renders a double as "X" and a redouble as "XX", and <see cref="Call.Parse"/>
    /// accepts ONLY those tokens - it throws on "Double".  This document renders them as
    /// "Double" and "Redouble" because that is what a reader expects, so every call string
    /// crosses this boundary exactly once in each direction.  Both forms are emitted: <c>call</c>
    /// is the readable name and <c>engineToken</c> / <c>auctionForEngine</c> is what to send back.
    /// </summary>
    private static string Display(Call call)
    {
        var text = call.ToString();
        return text == "X" ? "Double" : text == "XX" ? "Redouble" : text;
    }

    private static string Token(string displayName) =>
        displayName == "Double" ? "X" : displayName == "Redouble" ? "XX" : displayName;

    /// <summary>Re-tokenises a whole readable auction string for the engine's parser.</summary>
    private static string Tokenize(string auction) =>
        string.Join(" ", auction.Split(' ').Select(Token));

    private static string DealFor(string dealer, int seat, string hand)
    {
        var slots = new[] { "-", "-", "-", "-" };
        slots[seat - 1] = hand;
        return $"{dealer}:{string.Join(" ", slots)}";
    }

    private static Game GameFor(string deal, string auction, string conventions)
    {
        var game = Game.Parse(deal, "None");
        game.BidSystemNS = Sys;
        game.BidSystemEW = Sys;
        game.ConventionsNS = conventions;
        game.ConventionsEW = conventions;
        game.ParseAuction(auction);
        return game;
    }

    private static PositionCalls ChoicesFor(string deal, string auction, string conventions) =>
        new BiddingState(GameFor(deal, auction, conventions)).GetCallChoices();

    private static PositionState PositionFor(string deal, string auction, string conventions) =>
        new BiddingState(GameFor(deal, auction, conventions)).NextToAct;

    private static string Suggest(string deal, string auction, string conventions) =>
        Display(Call.Parse(global::BridgeBidding.BridgeBidder.SuggestBid(
            deal, "None", auction, Sys, Sys, conventions, conventions)));
}

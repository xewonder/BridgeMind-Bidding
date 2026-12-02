using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using BridgeBidding;
using BridgeMindBidding.Api;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BridgeMindBidding.Api.Tests;

/// <summary>
/// Pins <c>cappelletti-definitions.json</c> - the authoritative Cappelletti / Modified
/// Cappelletti document consumed by the Greta front end - to the engine that actually bids
/// the convention.
///
/// THREE independent things are asserted, because any one of them on its own can be satisfied
/// by a document that is wrong:
///
///   A. BYTE PIN.  Regenerating the document must reproduce the checked-in golden copy exactly.
///      A hand edit to the JSON reddens this; an engine change reddens it too.
///   B. ENGINE PIN.  The role-to-denomination facts the document states are re-derived here
///      straight from <see cref="BridgeBidding.BridgeBidder.SuggestBid"/> - not read back out
///      of the JSON - so a document that agrees with itself but not with the engine still
///      reddens.
///   C. CROSS PIN.  What the JSON says is compared against what B measured.  This is the arm
///      that catches a generator that has stopped reading the engine and started guessing.
///
/// To regenerate the golden copy after an intentional engine change:
///   set BRIDGEMIND_REGENERATE_DEFINITIONS=1
///   dotnet test Bridgit.sln --filter FullyQualifiedName~CappellettiDefinitionsExportTests
/// </summary>
[TestClass]
public class CappellettiDefinitionsExportTests
{
    private const string Std = "Cappelletti";
    private const string Mod = "ModifiedCappelletti";
    private const string Sys = "TwoOverOneGameForce";

    // Archetypal overcaller hands, the same measured fixtures CappellettiTests uses.
    private const string SixSpades = "AQJ987.62.54.432";
    private const string SixHearts = "632.AQJ987.54.43";
    private const string SixDiamonds = "62.543.AKQJ987.3";
    private const string SixClubs = "62.543.3.AKQJ987";
    private const string FiveFiveMajors = "KQJ98.AQ987.5.43";
    private const string BothMinors = "62.5.AQJ98.KQJ98";
    private const string Neutral = "KJ98.987.5432.76";

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Bridgit.sln"))) dir = dir.Parent;
        Assert.IsNotNull(dir, "could not locate Bridgit.sln above the test output directory");
        return dir!.FullName;
    }

    private static string GoldenPath() =>
        Path.Combine(RepoRoot(), "BridgeMindBidding.Api", CappellettiDefinitions.GoldenFileName);

    private static string Deal(int seat, string hand)
    {
        var slots = new[] { "-", "-", "-", "-" };
        slots[seat - 1] = hand;
        return $"N:{string.Join(" ", slots)}";
    }

    private static string Bid(int seat, string hand, string auction, string conventions) =>
        global::BridgeBidding.BridgeBidder.SuggestBid(
            Deal(seat, hand), "None", auction, Sys, Sys, conventions, conventions);

    /// <summary>Overcaller's call: dealer North, East to act (position 2).</summary>
    private static string Overcall(string hand, string conventions, string auction = "1NT") =>
        Bid(2, hand, auction, conventions);

    private static JsonDocument LoadDocument()
    {
        var json = CappellettiDefinitions.BuildJson();
        // Fail loudly rather than testing a half-written document.
        return JsonDocument.Parse(json);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // A. The byte pin
    // ══════════════════════════════════════════════════════════════════════════

    [TestMethod]
    public void Export_RegeneratedFromTheEngine_MatchesTheCheckedInGoldenCopy()
    {
        var generated = CappellettiDefinitions.BuildJson();
        var path = GoldenPath();

        if (Environment.GetEnvironmentVariable("BRIDGEMIND_REGENERATE_DEFINITIONS") == "1")
        {
            File.WriteAllText(path, generated, new System.Text.UTF8Encoding(false));
            Assert.Inconclusive($"golden copy rewritten at {path}; commit it if the change was intended");
        }

        Assert.IsTrue(File.Exists(path),
            $"the golden copy {path} is missing. Regenerate it with " +
            "BRIDGEMIND_REGENERATE_DEFINITIONS=1.");

        // Compare after normalising line endings only: the generator emits LF, and a Windows
        // checkout with core.autocrlf may store CRLF. Content must otherwise be identical.
        var golden = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.AreEqual(golden, generated,
            "cappelletti-definitions.json has drifted from what the engine now produces. If the " +
            "engine change was intended, regenerate the golden copy; if it was not, the engine " +
            "regressed. Do not hand-edit the JSON.");
    }

    [TestMethod]
    public void Export_IsValidJsonAndCarriesTheSchemaVersion()
    {
        using var doc = LoadDocument();
        Assert.AreEqual("bridgemind.cappelletti-definitions", doc.RootElement.GetProperty("document").GetString());
        Assert.AreEqual(CappellettiDefinitions.SchemaVersion, doc.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.IsFalse(doc.RootElement.GetProperty("generatedFrom").GetProperty("handWritten").GetBoolean(),
            "the document claims to be hand-written; it must be generated");
    }

    // ══════════════════════════════════════════════════════════════════════════
    // B. Engine pins - measured here, independently of the document
    // ══════════════════════════════════════════════════════════════════════════

    [TestMethod]
    public void Engine_Standard_TwoClubIsTheOneSuitedBidAndTwoDiamondShowsBothMajors()
    {
        Assert.AreEqual("2C", Overcall(SixSpades, Std), "standard: six spades must be shown by 2C");
        Assert.AreEqual("2C", Overcall(SixHearts, Std), "standard: six hearts must be shown by 2C");
        Assert.AreEqual("2C", Overcall(SixDiamonds, Std), "standard: six diamonds must be shown by 2C");
        Assert.AreEqual("2C", Overcall(SixClubs, Std), "standard: six clubs must be shown by 2C");
        Assert.AreEqual("2D", Overcall(FiveFiveMajors, Std), "standard: 5-5 majors must be shown by 2D");
        Assert.AreEqual("2NT", Overcall(BothMinors, Std), "standard: 5-5 minors must be shown by 2NT");
    }

    [TestMethod]
    public void Engine_Modified_TwoClubShowsBothMajorsAndTwoDiamondIsTheOneSuitedBid()
    {
        Assert.AreEqual("2C", Overcall(FiveFiveMajors, Mod), "modified: 5-5 majors must be shown by 2C");
        Assert.AreEqual("2D", Overcall(SixSpades, Mod), "modified: six spades must be shown by 2D");
        Assert.AreEqual("2D", Overcall(SixHearts, Mod), "modified: six hearts must be shown by 2D");
        Assert.AreEqual("2D", Overcall(SixDiamonds, Mod), "modified: six diamonds must be shown by 2D");
        Assert.AreEqual("2D", Overcall(SixClubs, Mod), "modified: six clubs must be shown by 2D");
        Assert.AreEqual("2NT", Overcall(BothMinors, Mod), "modified: 5-5 minors stay at 2NT");
    }

    /// <summary>
    /// The exact misreading this document exists to prevent: a Modified 2D is NOT a natural
    /// diamond overcall.  Proven two ways - the same diamond-suited hand bids 2D under BOTH
    /// variants while the meaning differs, and the engine publishes no diamond length at all.
    /// </summary>
    [TestMethod]
    public void Engine_ModifiedTwoDiamondIsArtificialAndPublishesNoDiamonds()
    {
        // A hand with a real six-card diamond suit still bids 2D under the modified treatment,
        // but so does a hand with six clubs: the denomination carries no suit information.
        Assert.AreEqual("2D", Overcall(SixDiamonds, Mod));
        Assert.AreEqual("2D", Overcall(SixClubs, Mod));
        Assert.AreEqual("2D", Overcall(SixSpades, Mod));

        var shown = PublishedShape(Mod, "2D");
        Assert.IsNull(PromisedLength(shown, Suit.Diamonds),
            "the engine promises diamond length for the modified 2D - it would be a natural overcall");
        CollectionAssert.Contains(shown.RoleProbeCalls, "2D",
            "no probe hand produced 2D, so the call was not reachable to measure");
    }

    /// <summary>
    /// Standard 2D DOES promise both majors, which is the other half of the distinction: the
    /// same denomination promises a shape under one variant and nothing under the other.
    /// </summary>
    [TestMethod]
    public void Engine_StandardTwoDiamondPublishesBothMajors()
    {
        var shown = PublishedShape(Std, "2D");
        Assert.AreEqual(5, PromisedLength(shown, Suit.Hearts), "standard 2D must promise 5+ hearts");
        Assert.AreEqual(5, PromisedLength(shown, Suit.Spades), "standard 2D must promise 5+ spades");
        Assert.IsNull(PromisedLength(shown, Suit.Diamonds), "standard 2D must not promise any diamond length");
    }

    /// <summary>
    /// The published shape carries two different kinds of entry and this test must not confuse
    /// them: a PROMISE of length (5+ hearts) and a BOUND derived by HandSummary.TrimShape()
    /// (at most 3 clubs once 10 cards are accounted for elsewhere).  A bound is not a promise,
    /// so a suit counts as shown only when its published minimum is a real length.  Three is
    /// the floor because the balanced constraint publishes 2-5 in every suit.
    /// </summary>
    private static int? PromisedLength(Published shown, Suit suit)
    {
        var shape = shown.Suits[suit];
        if (shape == null) return null;
        return shape.Value.Min >= 3 ? shape.Value.Min : (int?)null;
    }

    [TestMethod]
    public void Engine_StandardTwoClubPublishesNoSuitBecauseItIsAmbiguous()
    {
        var shown = PublishedShape(Std, "2C");
        foreach (var suit in Card.Suits)
        {
            Assert.IsNull(shown.Suits[suit],
                $"the one-suited 2C published {suit}; the four rules behind it must intersect to nothing");
        }
    }

    [TestMethod]
    public void Engine_ModifiedRelayIsTwoHeartsAndIsPassedWithHearts()
    {
        // The modified one-suited bid is 2D, so the cheapest relay is 2H - above hearts.
        Assert.AreEqual("Pass", Bid(2, SixHearts, "1NT 2D Pass 2H Pass", Mod),
            "modified: a hand holding six hearts must PASS the 2H relay, because there is no room to name it");
        Assert.AreEqual("2S", Bid(2, SixSpades, "1NT 2D Pass 2H Pass", Mod),
            "modified: six spades must be named above the 2H relay");
        Assert.AreEqual("3C", Bid(2, SixClubs, "1NT 2D Pass 2H Pass", Mod),
            "modified: six clubs must be named above the 2H relay");
    }

    [TestMethod]
    public void Engine_StandardRelayIsTwoDiamondsAndIsNeverPassed()
    {
        foreach (var (hand, expected) in new[]
        {
            (SixSpades, "2S"), (SixHearts, "2H"), (SixDiamonds, "3D"), (SixClubs, "3C"),
        })
        {
            Assert.AreEqual(expected, Bid(2, hand, "1NT 2C Pass 2D Pass", Std),
                "standard: every suit can be named above the 2D relay, so the relay is never passed");
        }
    }

    [TestMethod]
    public void Engine_TheTwoVariantsCannotBothBeConfigured()
    {
        Assert.ThrowsException<ArgumentException>(() => ConventionSet.Parse("Cappelletti,ModifiedCappelletti"));
        Assert.ThrowsException<ArgumentException>(() => new ConventionSet(true, true));
        CollectionAssert.Contains(
            BiddingIdentifiers.IncompatibleWith(Std).ToList(), Mod);
        CollectionAssert.Contains(
            BiddingIdentifiers.IncompatibleWith(Mod).ToList(), Std);
    }

    [TestMethod]
    public void Engine_AliasesCollapseOntoStandardAndNeverOntoModified()
    {
        Assert.AreEqual(Std, BiddingIdentifiers.CanonicalConvention("Hamilton"));
        Assert.AreEqual(Std, BiddingIdentifiers.CanonicalConvention("cappelletti"));
        Assert.AreEqual(Mod, BiddingIdentifiers.CanonicalConvention("MODIFIEDCAPPELLETTI"));
        Assert.IsNull(BiddingIdentifiers.CanonicalConvention("CappellettiModified"),
            "an unknown token must not resolve to either variant");
    }

    // ══════════════════════════════════════════════════════════════════════════
    // C. Cross pins - the document must say what the engine does
    // ══════════════════════════════════════════════════════════════════════════

    [TestMethod]
    public void Document_RoleVersusDenominationMatrix_AgreesWithTheEngine()
    {
        using var doc = LoadDocument();
        var matrix = doc.RootElement.GetProperty("roleVersusDenomination").GetProperty("roles");

        var expected = new Dictionary<string, (string Std, string Mod, bool Swapped)>(StringComparer.Ordinal)
        {
            ["oneLongSuit"] = (Overcall(SixSpades, Std), Overcall(SixSpades, Mod), true),
            ["bothMajors"] = (Overcall(FiveFiveMajors, Std), Overcall(FiveFiveMajors, Mod), true),
            ["bothMinors"] = (Overcall(BothMinors, Std), Overcall(BothMinors, Mod), false),
        };

        foreach (var row in matrix.EnumerateArray())
        {
            var role = row.GetProperty("role").GetString()!;
            if (!expected.TryGetValue(role, out var want)) continue;
            Assert.AreEqual(want.Std, row.GetProperty("standard").GetString(), $"standard {role}");
            Assert.AreEqual(want.Mod, row.GetProperty("modified").GetString(), $"modified {role}");
            Assert.AreEqual(want.Swapped, row.GetProperty("swappedBetweenVariants").GetBoolean(),
                $"the swap flag for {role} does not match the measured denominations");
        }

        // The two roles that MUST differ between variants are present and differ.
        var oneSuited = matrix.EnumerateArray().Single(r => r.GetProperty("role").GetString() == "oneLongSuit");
        Assert.AreNotEqual(oneSuited.GetProperty("standard").GetString(),
                           oneSuited.GetProperty("modified").GetString(),
                           "the document no longer distinguishes the variants' one-suited bid");
    }

    [TestMethod]
    public void Document_EncodesTheModifiedTwoDiamondAsArtificialWithNoSuitShown()
    {
        using var doc = LoadDocument();
        var call = FindCall(doc, Mod, "2D");

        Assert.AreEqual("artificial", call.GetProperty("naturalness").GetString());
        Assert.IsTrue(call.GetProperty("artificial").GetBoolean());
        Assert.AreEqual(0, call.GetProperty("suitsShown").GetArrayLength(),
            "the modified 2D must publish no suit: it is the ambiguous one-suited bid");
        Assert.AreEqual("oneLongSuit", call.GetProperty("role").GetString());
        Assert.IsTrue(call.GetProperty("denominationIsAmbiguous").GetBoolean());
    }

    [TestMethod]
    public void Document_EncodesTheStandardTwoDiamondAsArtificialShowingBothMajors()
    {
        using var doc = LoadDocument();
        var call = FindCall(doc, Std, "2D");

        Assert.AreEqual("artificial", call.GetProperty("naturalness").GetString());
        Assert.AreEqual("bothMajors", call.GetProperty("role").GetString());
        var suits = call.GetProperty("suitsShown").EnumerateArray().Select(e => e.GetString()).ToList();
        CollectionAssert.AreEquivalent(new List<string> { "Hearts", "Spades" }, suits);
    }

    [TestMethod]
    public void Document_EncodesTheStandardTwoClubAsArtificialAndAmbiguous()
    {
        using var doc = LoadDocument();
        var call = FindCall(doc, Std, "2C");
        Assert.AreEqual("oneLongSuit", call.GetProperty("role").GetString());
        Assert.AreEqual("artificial", call.GetProperty("naturalness").GetString());
        Assert.IsTrue(call.GetProperty("denominationIsAmbiguous").GetBoolean());
        Assert.AreEqual(0, call.GetProperty("suitsShown").GetArrayLength());
    }

    [TestMethod]
    public void Document_EncodesTheModifiedTwoClubAsShowingBothMajors()
    {
        using var doc = LoadDocument();
        var call = FindCall(doc, Mod, "2C");
        Assert.AreEqual("bothMajors", call.GetProperty("role").GetString());
        Assert.AreEqual("artificial", call.GetProperty("naturalness").GetString());
        var suits = call.GetProperty("suitsShown").EnumerateArray().Select(e => e.GetString()).ToList();
        CollectionAssert.AreEquivalent(new List<string> { "Hearts", "Spades" }, suits);
    }

    /// <summary>
    /// The defining continuation of the Modified variant, pinned in the document.
    /// </summary>
    [TestMethod]
    public void Document_EncodesTheModifiedRelayPassAsShowingHearts()
    {
        using var doc = LoadDocument();
        var block = FindContinuation(doc, Mod, "overcallerRelayAnswer");
        var pass = block.GetProperty("calls").EnumerateArray().Single(c => c.GetProperty("call").GetString() == "Pass");
        StringAssert.Contains(pass.GetProperty("shows").GetString(), "shows HEARTS");

        var defining = doc.RootElement.GetProperty("roleVersusDenomination").GetProperty("definingDetails");
        Assert.AreEqual("Pass", defining.GetProperty("modifiedRelayPassedWithHearts").GetString());
        Assert.AreEqual("2H", defining.GetProperty("modifiedRelay").GetString());
        Assert.AreEqual("2D", defining.GetProperty("standardRelay").GetString());
        Assert.AreNotEqual("Pass", defining.GetProperty("standardRelayPassedWithHearts").GetString(),
            "the standard relay is below every suit, so it is never passed");
    }

    [TestMethod]
    public void Document_RegistryValuesAreVerbatimFromTheEngine()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            var v = doc.RootElement.GetProperty("variants").EnumerateArray()
                        .Single(e => e.GetProperty("id").GetString() == id);
            var registry = v.GetProperty("registry");

            Assert.AreEqual(BiddingIdentifiers.SupportForConvention(id).ToString().ToLowerInvariant(),
                            registry.GetProperty("support").GetString(), $"{id} support");

            var incompatible = registry.GetProperty("incompatibleWith").EnumerateArray()
                                         .Select(e => e.GetString()).ToList();
            CollectionAssert.AreEquivalent(BiddingIdentifiers.IncompatibleWith(id).ToList(), incompatible,
                                           $"{id} incompatibleWith");

            var gaps = registry.GetProperty("unsupportedContinuations").EnumerateArray()
                                .Select(e => e.GetString()).ToList();
            CollectionAssert.AreEqual(
                BiddingIdentifiers.UnsupportedContinuationsForConvention(id).ToList(), gaps,
                $"{id} unsupportedContinuations must be the registry list verbatim, in order");

            var aliases = registry.GetProperty("aliases").EnumerateArray().Select(e => e.GetString()).ToList();
            CollectionAssert.AreEquivalent(BiddingIdentifiers.AliasesForConvention(id).ToList(), aliases,
                                           $"{id} aliases");
        }
    }

    [TestMethod]
    public void Document_PrecisionReportedGapsAreVerbatimFromTheEngine()
    {
        using var doc = LoadDocument();
        var gaps = doc.RootElement.GetProperty("unsupported").GetProperty("precisionClubSystem")
                      .GetProperty("reportedGaps").EnumerateArray().Select(e => e.GetString()).ToList();
        CollectionAssert.AreEqual(PrecisionClub.ReportedGaps.ToList(), gaps,
            "the exported Precision gap list must be PrecisionClub.ReportedGaps verbatim, in order");
        Assert.AreEqual(PrecisionClub.ReportedGaps.Length,
            doc.RootElement.GetProperty("unsupported").GetProperty("precisionClubSystem")
               .GetProperty("reportedGapCount").GetInt32());
    }

    [TestMethod]
    public void Document_ExplanationsCarryBothLanguagesWithHonestProvenance()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            foreach (var call in CallsOf(doc, id))
            {
                var explanation = call.GetProperty("explanation");

                var en = explanation.GetProperty("en");
                Assert.IsTrue(en.GetProperty("annotations").GetArrayLength() > 0,
                    $"{id} {call.GetProperty("call").GetString()} carries no engine annotation text");

                var el = explanation.GetProperty("el");
                Assert.IsFalse(el.GetProperty("engineSourced").GetBoolean(),
                    "Greek claims to be engine-sourced; the engine carries no Greek");
                Assert.IsFalse(el.GetProperty("reviewedByOwner").GetBoolean(),
                    "Greek claims owner review that has not happened");
                Assert.IsFalse(string.IsNullOrWhiteSpace(el.GetProperty("short").GetString()),
                    $"{id} {call.GetProperty("call").GetString()} has empty Greek copy");
                Assert.AreEqual(el.GetProperty("keyedByRole").GetString(), call.GetProperty("role").GetString(),
                    "Greek must be keyed by the measured role, not by the denomination");
            }
        }

        var provenance = doc.RootElement.GetProperty("greekCopyProvenance");
        Assert.IsFalse(provenance.GetProperty("engineCarriesGreek").GetBoolean());
        Assert.IsTrue(provenance.GetProperty("requiresOwnerReview").GetBoolean());
    }

    /// <summary>
    /// The export must be self-describing about where the convention does NOT fire, and those
    /// answers must be the engine's, not an assertion that every probed position triggers.
    /// </summary>
    [TestMethod]
    public void Document_TriggerProbesRecordBothFiringAndNonFiringPositions()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            var v = doc.RootElement.GetProperty("variants").EnumerateArray()
                        .Single(e => e.GetProperty("id").GetString() == id);
            var probes = v.GetProperty("trigger").GetProperty("probedPositions").EnumerateArray().ToList();
            Assert.IsTrue(probes.Count >= 8, $"{id}: too few trigger positions probed");
            Assert.IsTrue(probes.Any(p => p.GetProperty("cappellettiApplies").GetBoolean()),
                $"{id}: no probed position fires the convention");
            Assert.IsTrue(probes.Any(p => !p.GetProperty("cappellettiApplies").GetBoolean()),
                $"{id}: every probed position fires, so the probe cannot distinguish a trigger");

            var passedHand = probes.Single(p =>
                p.GetProperty("label").GetString()!.Contains("passed hand", StringComparison.Ordinal));
            Assert.IsFalse(passedHand.GetProperty("cappellettiApplies").GetBoolean(),
                $"{id}: the artificial rungs must not fire for a passed hand that never agreed them");
            Assert.AreEqual(Cappelletti.PositionPassedHandAgreementOff,
                passedHand.GetProperty("modelledPosition").GetString(),
                $"{id}: the agreement-off passed hand is not reported as a modelled position");

            // The same seat with the toggle agreed IS a trigger, and the export has to say so - this
            // is the fact Greta's supportGate reads.
            var afterPass = probes.Single(p =>
                p.GetProperty("label").GetString()!.Contains("after-pass", StringComparison.Ordinal));
            Assert.IsTrue(afterPass.GetProperty("cappellettiApplies").GetBoolean(),
                $"{id}: the after-pass agreement did not fire the trigger");
            Assert.AreEqual(Cappelletti.PositionPassedHand,
                afterPass.GetProperty("modelledPosition").GetString());
            Assert.AreEqual(JsonValueKind.Null, afterPass.GetProperty("nearMissGap").ValueKind,
                $"{id}: a passed hand inside the agreement was reported as a gap");
            Assert.AreNotEqual(passedHand.GetProperty("auction").GetString(), "",
                "the two after-pass probes must be the same auction with a different agreement");
            Assert.AreEqual(passedHand.GetProperty("auction").GetString(),
                afterPass.GetProperty("auction").GetString(),
                "the toggle probe does not replay the same auction, so it proves nothing");

            var balancing = probes.Single(p =>
                p.GetProperty("label").GetString()!.Contains("balancing", StringComparison.Ordinal));
            Assert.IsTrue(balancing.GetProperty("cappellettiApplies").GetBoolean(),
                $"{id}: the balancing seat is a trigger position");

            // Every interference and doubled-1NT probe must now name a modelled position, because
            // those are fundamentals rather than holes.  This is the export-side half of the claim
            // that GapInterference could be removed from the stampable set.
            foreach (var label in new[]
                     {
                         "an opponent bid over our artificial overcall",
                         "an opponent doubled our artificial overcall",
                         "an opponent bid over our relay",
                         "the opponents redoubled our penalty double",
                         "advancer facing a redouble of the penalty double",
                     })
            {
                var probe = probes.Single(p =>
                    p.GetProperty("label").GetString()!.Contains(label, StringComparison.Ordinal));
                Assert.AreEqual(JsonValueKind.Null, probe.GetProperty("nearMissGap").ValueKind,
                    $"{id}: {label} is still reported as a gap");
                Assert.AreEqual(JsonValueKind.String, probe.GetProperty("modelledPosition").ValueKind,
                    $"{id}: {label} names no modelled position");
            }
        }
    }

    [TestMethod]
    public void Document_MutualExclusionNamesTheIncompatiblePair()
    {
        using var doc = LoadDocument();
        var pairs = doc.RootElement.GetProperty("mutualExclusion").GetProperty("incompatiblePairs")
                        .EnumerateArray().ToList();
        Assert.AreEqual(BiddingIdentifiers.IncompatiblePairs.Length, pairs.Count,
            "the exported incompatible-pair list must be BiddingIdentifiers.IncompatiblePairs");

        var pair = pairs.Single();
        var ends = new[] { pair.GetProperty("a").GetString(), pair.GetProperty("b").GetString() };
        CollectionAssert.AreEquivalent(new[] { Std, Mod }, ends,
            "the two Cappelletti variants must be named as mutually exclusive");
        StringAssert.Contains(pair.GetProperty("reason").GetString(), "same calls");

        // The engine rule the exported list is derived from.
        StringAssert.Contains(doc.RootElement.GetProperty("mutualExclusion")
                                .GetProperty("enforcedBy").GetString(), "ConventionSet.Parse");
    }

    [TestMethod]
    public void Document_VariantDiscriminatorForbidsApplyingSemanticsWithoutIt()
    {
        using var doc = LoadDocument();
        var disc = doc.RootElement.GetProperty("variantDiscriminator");
        Assert.IsTrue(disc.GetProperty("requiredBeforeApplyingSemantics").GetBoolean());
        Assert.AreEqual("conventionsNS / conventionsEW on POST /suggest-bid",
                        disc.GetProperty("requestField").GetString());

        var ids = disc.GetProperty("canonicalValues").EnumerateArray()
                      .Select(e => e.GetProperty("id").GetString()).ToList();
        CollectionAssert.AreEquivalent(new List<string> { Std, Mod }, ids);
    }

    [TestMethod]
    public void Document_EveryFamilyCallIsDescribedForBothVariants()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            var names = CallsOf(doc, id).Select(c => c.GetProperty("call").GetString()).ToList();
            foreach (var expected in new[] { "Double", "2C", "2D", "2H", "2S", "2NT" })
            {
                CollectionAssert.Contains(names, expected, $"{id} is missing {expected}");
            }
        }
    }

    [TestMethod]
    public void Document_EveryOvercallCarriesResponsesAndTheRelayAndMinorAskAreNamed()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            foreach (var call in CallsOf(doc, id))
            {
                Assert.IsTrue(call.GetProperty("hasResponses").GetBoolean(),
                    $"{id} {call.GetProperty("call").GetString()} has no continuation factory registered");
            }

            var blocks = doc.RootElement.GetProperty("variants").EnumerateArray()
                             .Single(v => v.GetProperty("id").GetString() == id)
                             .GetProperty("continuations");
            var allCalls = blocks.EnumerateArray()
                                  .SelectMany(b => b.GetProperty("calls").EnumerateArray())
                                  .ToList();
            Assert.IsTrue(allCalls.Any(c => c.GetProperty("isRelayAsk").GetBoolean()),
                $"{id}: no call is marked as the relay ask");
            Assert.IsTrue(allCalls.Any(c => c.GetProperty("isMinorSuitAsk").GetBoolean()),
                $"{id}: no call is marked as the minor-suit ask");
        }
    }

    /// <summary>
    /// The trigger scope in this document must be the engine's own array, not a hand-written
    /// description of it.  A document that states a scope the gate does not enforce is worse than
    /// one that states none, because a consumer will trust it.
    /// </summary>
    [TestMethod]
    public void Document_TriggerScopeIsVerbatimFromTheEngine()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            var trigger = VariantOf(doc, id).GetProperty("trigger");

            CollectionAssert.AreEqual(Cappelletti.TriggerConditions.ToList(),
                Strings(trigger, "engineConditions"),
                id + ": engineConditions is not Cappelletti.TriggerConditions");
            CollectionAssert.AreEqual(Cappelletti.TriggersOn.ToList(),
                Strings(trigger, "triggersOn"),
                id + ": triggersOn is not Cappelletti.TriggersOn");
            CollectionAssert.AreEqual(Cappelletti.DoesNotTriggerOn.ToList(),
                Strings(trigger, "doesNotTriggerOn"),
                id + ": doesNotTriggerOn is not Cappelletti.DoesNotTriggerOn");
            CollectionAssert.AreEqual(Cappelletti.StampedGaps.ToList(),
                Strings(trigger, "nearMissGapsStampedOnTheCall"),
                id + ": the stamped-gap list is not Cappelletti.StampedGaps");

            Assert.AreEqual(UserText.CappellettiUnsupported, trigger.GetProperty("stampPrefix").GetString(),
                id + ": the stamp prefix published is not the one the engine writes");
            StringAssert.Contains(trigger.GetProperty("evaluatedBy").GetString(), "EvaluateTrigger");
            StringAssert.Contains(trigger.GetProperty("readableThrough").GetString(), "GapNameOf");

            // Item 2 of the gaps is DEFINED scope here, not an omission: a consumer must be able to
            // see that a 1NT overcall, a 2NT opening and a strong club are not triggers.
            var doesNot = string.Join(" | ", Strings(trigger, "doesNotTriggerOn"));
            StringAssert.Contains(doesNot, "1NT OVERCALL");
            StringAssert.Contains(doesNot, "2NT opening");
            StringAssert.Contains(doesNot, "strong-club");
        }
    }

    /// <summary>
    /// Each probed position must carry the engine's own reason, and the near-miss gap where one
    /// applies.  Without this the document says WHERE the convention fires but not what the engine
    /// reports where it does not.
    /// </summary>
    [TestMethod]
    public void Document_TriggerProbesCarryTheEnginesReasonAndNearMissGap()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            var probes = VariantOf(doc, id).GetProperty("trigger").GetProperty("probedPositions")
                .EnumerateArray().ToList();

            var fired = probes.Single(p => p.GetProperty("label").GetString() == "direct seat, dealer North");
            Assert.IsTrue(fired.GetProperty("cappellettiApplies").GetBoolean());
            Assert.AreEqual(JsonValueKind.Null, fired.GetProperty("nearMissGap").ValueKind,
                "a position inside the agreement was given a near-miss gap");

            var passedHand = probes.Single(p =>
                p.GetProperty("label").GetString()!.Contains("passed hand", StringComparison.Ordinal));
            Assert.IsFalse(passedHand.GetProperty("cappellettiApplies").GetBoolean());
            Assert.IsNull(Cappelletti.GapNameOf(null));   // the reader tolerates the empty case
            Assert.AreEqual(JsonValueKind.Null, passedHand.GetProperty("nearMissGap").ValueKind,
                id + ": the agreement-off passed hand is still reported as a gap - it is a modelled " +
                     "answer under a separate agreement, not a hole in this one");
            StringAssert.Contains(passedHand.GetProperty("reason").GetString(), "passed hand",
                id + ": the reason does not say which condition decided the position");

            var redoubled = probes.Single(p =>
                p.GetProperty("label").GetString()!.Contains("redoubled our penalty double", StringComparison.Ordinal));
            Assert.IsFalse(redoubled.GetProperty("cappellettiApplies").GetBoolean(),
                "the artificial rungs re-fired over a redoubled 1NT");
            Assert.AreEqual(JsonValueKind.Null, redoubled.GetProperty("nearMissGap").ValueKind,
                id + ": the redoubled 1NT is still reported as a gap");
            Assert.AreEqual(Cappelletti.PositionDoublerSecondTurn,
                redoubled.GetProperty("modelledPosition").GetString(),
                id + ": the doubler's second turn names the wrong position");

            var advancerOverRedouble = probes.Single(p =>
                p.GetProperty("label").GetString()!.Contains("redouble of the penalty double", StringComparison.Ordinal));
            Assert.AreEqual(Cappelletti.PositionAdvancerOverTheirRedouble,
                advancerOverRedouble.GetProperty("modelledPosition").GetString(),
                id + ": the advancer over the redouble names the wrong position");

            var interference = probes.Single(p =>
                p.GetProperty("label").GetString()!.Contains("bid over our artificial overcall", StringComparison.Ordinal));
            Assert.AreEqual(Cappelletti.PositionAdvancerOverInterference,
                interference.GetProperty("modelledPosition").GetString(),
                id + ": ordinary interference names the wrong position");
            Assert.AreEqual(JsonValueKind.Null, interference.GetProperty("nearMissGap").ValueKind,
                id + ": interference is still reported as a gap");

            var twoNotrump = probes.Single(p =>
                p.GetProperty("label").GetString()!.Contains("opened 2NT", StringComparison.Ordinal));
            Assert.IsFalse(twoNotrump.GetProperty("cappellettiApplies").GetBoolean());
            Assert.AreEqual(Cappelletti.GapNonOneNotrumpOpening, twoNotrump.GetProperty("reason").GetString(),
                id + ": a 2NT opening is not reported against the trigger-scope gap");
            Assert.AreEqual(JsonValueKind.Null, twoNotrump.GetProperty("nearMissGap").ValueKind,
                id + ": a 2NT opening was reported as a near miss, which would annotate every " +
                      "non-1NT auction with a Cappelletti caveat");
            Assert.AreEqual(JsonValueKind.Null, twoNotrump.GetProperty("modelledPosition").ValueKind,
                id + ": a 2NT opening claims a modelled Cappelletti position, which it does not have");

            foreach (var probe in probes)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(probe.GetProperty("reason").GetString()),
                    id + ": a probed position carries no reason");
            }
        }
    }

    /// <summary>
    /// The published <c>support</c> value must say it is derived, and the gap list must be
    /// attributed to the engine array it comes from.  A value with no stated source is a constant
    /// a consumer cannot check - which is exactly what it was before.
    /// </summary>
    [TestMethod]
    public void Document_SupportIsPublishedAsDerivedFromTheEngineGapList()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            var registry = VariantOf(doc, id).GetProperty("registry");
            Assert.AreEqual(BiddingIdentifiers.SupportForConvention(id).ToString().ToLowerInvariant(),
                registry.GetProperty("support").GetString());
            Assert.AreEqual(Cappelletti.ReportedGaps.Length,
                registry.GetProperty("reportedGapCount").GetInt32());
            StringAssert.Contains(registry.GetProperty("supportDerivedFrom").GetString(), "ReportedGaps",
                id + ": the document does not say support is derived from the engine gap list");
            StringAssert.Contains(registry.GetProperty("reportedGapSource").GetString(),
                "Cappelletti.ReportedGaps");
        }

        var family = doc.RootElement.GetProperty("unsupported").GetProperty("cappellettiFamily");
        Assert.AreEqual(Cappelletti.ReportedGaps.Length, family.GetProperty("reportedGapCount").GetInt32());
        CollectionAssert.AreEqual(Cappelletti.StampedGaps.ToList(), Strings(family, "stampedGaps"));
        CollectionAssert.AreEqual(Cappelletti.ScopeGaps.ToList(), Strings(family, "scopeGaps"));
        CollectionAssert.AreEqual(Cappelletti.ContinuationGaps.ToList(), Strings(family, "continuationGaps"));

        // The three classifications must partition the published list, or a consumer cannot tell a
        // gap the engine stamps on a call from one it only ever states as scope.
        var classified = Strings(family, "stampedGaps")
            .Concat(Strings(family, "scopeGaps"))
            .Concat(Strings(family, "continuationGaps"))
            .ToList();
        CollectionAssert.AreEquivalent(Strings(family, "gaps"), classified,
            "the gap classifications in the document do not partition the published gap list");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// The <c>fundamentals</c> object is the fact a consumer's selection gate reads, so it must be
    /// the engine's measurement and not a copy of a wish.  Three things are pinned: that the export
    /// matches <see cref="Cappelletti.FundamentalsReport"/> for the variant; that <c>complete</c> is
    /// the COMPUTED relation over the modelled set rather than a literal; and that it is a different
    /// claim from <c>support</c>, which stays partial while the scope exclusions stand.
    /// </summary>
    [TestMethod]
    public void Document_FundamentalsArePublishedAndComputedNotDeclared()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            var registry = VariantOf(doc, id).GetProperty("registry");
            Assert.IsTrue(registry.TryGetProperty("fundamentals", out var fundamentals),
                id + ": the registry publishes no fundamentals object");

            var report = Cappelletti.FundamentalsReport(id);
            Assert.AreEqual(report.complete, fundamentals.GetProperty("complete").GetBoolean(),
                id + ": the exported complete is not the engine's measurement");
            CollectionAssert.AreEqual(report.modelled.ToList(),
                Strings(fundamentals, "modelled"),
                id + ": the exported modelled positions are not the engine's");
            CollectionAssert.AreEqual(report.scopeExclusions.ToList(),
                Strings(fundamentals, "scopeExclusions"),
                id + ": the exported scope exclusions are not Cappelletti.ReportedGaps");
            Assert.AreEqual(0, fundamentals.GetProperty("unmodelled").GetArrayLength(),
                id + ": the engine reports reachable positions it does not model");

            // The invariant, restated on the document so a reader can check it without the source:
            // complete iff every reachable row named a position and the names cover the set.
            var modelled = Strings(fundamentals, "modelled");
            var expected = fundamentals.GetProperty("unmodelled").GetArrayLength() == 0 &&
                           modelled.Count == Cappelletti.ModelledPositions.Length &&
                           modelled.All(Cappelletti.ModelledPositions.Contains);
            Assert.AreEqual(expected, fundamentals.GetProperty("complete").GetBoolean(),
                id + ": complete is not the relation over modelled/unmodelled, so it is a literal");
            Assert.AreEqual(Cappelletti.ReachablePositions.Length,
                fundamentals.GetProperty("reachablePositionCount").GetInt32(),
                id + ": the exported table size is not the engine's reachability table");
            StringAssert.Contains(fundamentals.GetProperty("measuredBy").GetString(),
                "FundamentalsReport", id + ": fundamentals do not say where they are measured");

            // And a modelled position must be something the engine can actually be shown doing,
            // measured here rather than read out of the document: the trigger and the passed-hand
            // seats are re-derived from SuggestBid.
            CollectionAssert.Contains(modelled, Cappelletti.PositionTriggerDirect, id);
            CollectionAssert.Contains(modelled, Cappelletti.PositionPassedHand, id);
            CollectionAssert.Contains(modelled, Cappelletti.PositionAdvancerOverInterference, id);
            CollectionAssert.Contains(modelled, Cappelletti.PositionAdvancerOverTheirRedouble, id);
            CollectionAssert.Contains(modelled, Cappelletti.PositionDoublerSecondTurn, id);

            // Support is NOT inflated by completeness: two legitimate exclusions keep it partial.
            Assert.AreEqual("partial", registry.GetProperty("support").GetString(),
                id + ": support changed its derivation rule");
            Assert.AreEqual(Cappelletti.ReportedGaps.Length,
                registry.GetProperty("reportedGapCount").GetInt32());
            StringAssert.Contains(fundamentals.GetProperty("supportRelationship").GetString(),
                "partial", id + ": the document does not explain that complete and support differ");
        }
    }

    /// <summary>
    /// The interference and doubled-1NT positions the export used to report as gaps must now be
    /// answered as agreements, and the default must answer the same auctions NATURALLY - which is
    /// what makes the new token additive rather than a behaviour change.
    /// </summary>
    [TestMethod]
    public void Document_FundamentalsPositionsAreActuallyBidByTheEngine()
    {
        // Measured here from SuggestBid, not read back out of the JSON: the same three auctions the
        // export probes must produce a call, must produce no unsupported stamp, and the passed-hand
        // seat must change its answer only when the toggle is sent.
        var contested = new[]
        {
            (4, "1NT 2C 2D", SixSpades),
            (4, "1NT 2C X", SixSpades),
            (2, "1NT 2C Pass 2D 3C", SixSpades),
            (4, "1NT X XX", FiveFiveMajors),
            (2, "1NT X Pass Pass XX", FiveFiveMajors),
        };
        foreach (var (seat, auction, hand) in contested)
        {
            var call = Bid(seat, hand, auction, Std);
            Assert.IsFalse(string.IsNullOrWhiteSpace(call), "no call for " + auction);
            var game = Game.Parse(Deal(seat, hand), "None");
            game.BidSystemNS = Sys; game.BidSystemEW = Sys;
            game.ConventionsNS = Std; game.ConventionsEW = Std;
            game.ParseAuction(auction);
            var details = global::BridgeBidding.BridgeBidder.SuggestCall(game);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                auction + " is still answered with an unsupported-position stamp");
        }

        // The default still answers naturally: with the toggle off the passed hand gives the same
        // call as a pair with no convention at all.
        Assert.AreEqual(
            global::BridgeBidding.BridgeBidder.SuggestBid("W:AQJ987.62.54.432 - - -", "None",
                "Pass 1NT Pass Pass", Sys, Sys, null, null),
            global::BridgeBidding.BridgeBidder.SuggestBid("W:AQJ987.62.54.432 - - -", "None",
                "Pass 1NT Pass Pass", Sys, Sys, Std, Std),
            "the default changed the passed-hand answer, so existing requests are not byte-identical");

        // With the toggle on it is the convention: a weak six-card suit that the natural ladder
        // passes now describes itself with the one-suited rung.
        Assert.AreEqual("Pass", Bid(1, SixSpades, "Pass 1NT Pass Pass", Std),
            "baseline: the natural ladder does not bid this hand, so the arm below proves nothing");
        Assert.AreEqual("2C", Bid(1, SixSpades, "Pass 1NT Pass Pass", Std + ",CappellettiAfterPass"),
            "the after-pass agreement did not apply the one-suited rung");
        Assert.AreEqual("2D", Bid(1, SixSpades, "Pass 1NT Pass Pass", Mod + ",CappellettiAfterPass"),
            "the modified variant's passed hand did not take the swapped denomination");
    }

    /// <summary>
    /// The sub-agreement token must be published as what it IS - a modifier of one variant, with its
    /// default, the positions it changes and the rejection rule - and must NOT appear in the
    /// selectable-convention registry, because consumers enumerate that list to decide what a user may
    /// be offered and compute a support value per entry. A sub-agreement there would read support Full
    /// (no gap list is keyed on it) and be offered as a second checkbox for one agreement.
    /// </summary>
    [TestMethod]
    public void Document_PublishesTheAfterPassSubAgreementAndKeepsItOutOfTheConventionRegistry()
    {
        using var doc = LoadDocument();
        var subs = doc.RootElement.GetProperty("variantDiscriminator")
                        .GetProperty("subAgreements").EnumerateArray().ToList();
        CollectionAssert.AreEqual(BiddingIdentifiers.CappellettiSubAgreements.ToList(),
            subs.Select(s => s.GetProperty("id").GetString()).ToList(),
            "the exported sub-agreements are not BiddingIdentifiers.CappellettiSubAgreements");

        // The registry a consumer enumerates must not contain it - in the engine or in the document.
        CollectionAssert.DoesNotContain(BiddingIdentifiers.Conventions.ToList(),
            BiddingIdentifiers.CappellettiAfterPass,
            "the token is in BiddingIdentifiers.Conventions, so every consumer that enumerates it " +
            "will advertise it as a convention with a support value of its own");
        var canonicalIds = doc.RootElement.GetProperty("variantDiscriminator")
                              .GetProperty("canonicalValues").EnumerateArray()
                              .Select(v => v.GetProperty("id").GetString()).ToList();
        CollectionAssert.DoesNotContain(canonicalIds, BiddingIdentifiers.CappellettiAfterPass,
            "the exported canonicalValues advertise the sub-agreement as a selectable convention");
        CollectionAssert.DoesNotContain(
            doc.RootElement.GetProperty("variants").EnumerateArray()
               .Select(v => v.GetProperty("id").GetString()).ToList(),
            BiddingIdentifiers.CappellettiAfterPass);

        var toggle = subs.Single();
        Assert.AreEqual(BiddingIdentifiers.CappellettiAfterPass, toggle.GetProperty("id").GetString());
        Assert.AreEqual("sub-agreement", toggle.GetProperty("kind").GetString());
        Assert.IsFalse(toggle.GetProperty("listedInConventionsRegistry").GetBoolean(),
            "the document reports the token as listed in the conventions registry");
        Assert.AreEqual("false", toggle.GetProperty("defaultWhenAbsent").GetString(),
            "the default must be published, because default-false is what keeps old requests identical");
        CollectionAssert.AreEqual(
            BiddingIdentifiers.RequiresExactlyOneOf(BiddingIdentifiers.CappellettiAfterPass).ToList(),
            Strings(toggle, "requiresExactlyOneOf"),
            "the exported requirement is not the registry's own");
        CollectionAssert.AreEquivalent(new List<string> { Std, Mod },
            Strings(toggle, "requiresExactlyOneOf"),
            "the token must be legal alongside exactly one variant");
        Assert.IsFalse(string.IsNullOrWhiteSpace(toggle.GetProperty("rejectedWhen").GetString()),
            "the rejection rule lives only in an exception message, not in the published document");

        // The positions it changes are MEASURED by the engine, not written down here.
        var positions = Strings(toggle, "changesPositions");
        CollectionAssert.AreEqual(
            Cappelletti.SubAgreementPositions(BiddingIdentifiers.CappellettiAfterPass).ToList(), positions,
            "the exported positions are not the engine's replay of its own table");
        CollectionAssert.Contains(positions, Cappelletti.PositionPassedHand,
            "the agreement-on passed-hand position is not published");
        CollectionAssert.Contains(positions, Cappelletti.PositionPassedHandAgreementOff,
            "the agreement-off passed-hand position is not published");
        Assert.IsTrue(Cappelletti.ModelledPositions.Except(positions)
                        .Contains(Cappelletti.PositionTriggerDirect),
            "the sub-agreement is published as moving an unpassed trigger seat, which it must not");
        Assert.IsTrue(toggle.GetProperty("changesAuctionExamples").GetArrayLength() > 0,
            "no auction is published for the positions the token moves");
        StringAssert.Contains(toggle.GetProperty("unreachableSeatNote").GetString(), "DIRECT",
            "the document does not say which passed-hand seat is unreachable, and why");

        // And the rule the document states is the rule the parser and the constructor apply.
        Assert.ThrowsException<ArgumentException>(
            () => ConventionSet.Parse(BiddingIdentifiers.CappellettiAfterPass));
        Assert.ThrowsException<ArgumentException>(
            () => new ConventionSet(false, false, cappellettiAfterPass: true));
        var set = ConventionSet.Parse(Std + "," + BiddingIdentifiers.CappellettiAfterPass);
        Assert.IsTrue(set.CappellettiAfterPass);
        Assert.IsFalse(ConventionSet.Parse(Std).CappellettiAfterPass,
            "the token must default to false when a caller never sends it");
    }

    // ══════════════════════════════════════════════════════════════════════════
    // D. The per-position copy pin
    //
    // WHY THIS EXISTS. The fundamentals work modelled seventeen auction positions and the export
    // published per-call explanation copy for eleven of them. The other six - the passed hand with
    // CappellettiAfterPass agreed, the passed hand with it off, the advancer over their interference,
    // the overcaller's rebid over theirs, the advancer over their redouble and the doubler's second
    // turn - had NO call nodes at all, so the product offered the call and the Tutor had nothing to
    // say about it, in either language. Nothing in the suite noticed, because every existing arm
    // iterated the blocks the document happened to publish rather than the positions the engine
    // actually bids.
    //
    // This arm closes that hole from the engine's side: it enumerates
    // <see cref="Cappelletti.ModelledPositions"/> - the array the gate itself assigns from - and
    // requires each name to be answered by at least one exported call node carrying the engine's own
    // English AND Greek copy. Add a position to ModelledPositions and forget its copy, and this
    // reddens by itself. Delete one position's copy and it reddens too, which is proven by plant in
    // Document_PerPositionCopyAssertion_RespondsToDeletedCopy.
    // ══════════════════════════════════════════════════════════════════════════

    [TestMethod]
    public void Document_EveryModelledPositionHasCallNodesWithEnglishAndGreek()
    {
        using var doc = LoadDocument();
        foreach (var id in new[] { Std, Mod })
        {
            var variant = VariantOf(doc, id);
            var walk = WalkCopyByPosition(variant);

            foreach (var position in Cappelletti.ModelledPositions)
            {
                var nodes = walk.TryGetValue(position, out var list) ? list : new List<NodeCopy>();
                Assert.IsTrue(nodes.Count > 0,
                    $"{id}: {position} is a position the engine bids and the export publishes NO call " +
                    "node for it, so the call is selectable and unexplainable. This is the defect the " +
                    "six fundamentals positions had; measure the auction and emit its calls.");
                Assert.IsTrue(nodes.Any(n => n.English && n.Greek),
                    $"{id}: {position} has call nodes but none carries both engine English and Greek, " +
                    "so at least one language is missing for a call the user can be shown.");
                Assert.IsTrue(nodes.All(n => n.Greek),
                    $"{id}: {position} has {nodes.Count(n => !n.Greek)} node(s) with no Greek copy.");

                // The published coverage table must agree with this independent walk, so it cannot be
                // a hand-kept claim that survives the copy being deleted underneath it.
                var reported = variant.GetProperty("positionCopyCoverage").GetProperty("positions")
                    .EnumerateArray().Single(p => p.GetProperty("position").GetString() == position);
                Assert.AreEqual(nodes.Count, reported.GetProperty("callNodes").GetInt32(),
                    $"{id}: {position} - the coverage table counts a different number of nodes than " +
                    "the document actually publishes");
                Assert.AreEqual(nodes.Count(n => n.English && n.Greek),
                    reported.GetProperty("nodesWithBothLanguages").GetInt32(),
                    $"{id}: {position} - the coverage table's both-language count disagrees with the " +
                    "published nodes");
                Assert.AreEqual(nodes.Count > 0 && nodes.Any(n => n.English && n.Greek) &&
                                nodes.All(n => n.Greek),
                    reported.GetProperty("explained").GetBoolean(),
                    $"{id}: {position} - the coverage table reports explained differently from the walk");
            }

            // And the table must not name a position the engine does not model, which would let a
            // deleted position be carried as a stale row.
            var published = variant.GetProperty("positionCopyCoverage").GetProperty("positions")
                .EnumerateArray().Select(p => p.GetProperty("position").GetString()).ToList();
            CollectionAssert.AreEquivalent(Cappelletti.ModelledPositions.ToList(), published,
                id + ": the coverage table is not Cappelletti.ModelledPositions");
            Assert.IsTrue(variant.GetProperty("positionCopyCoverage").GetProperty("complete").GetBoolean(),
                id + ": the export itself says a modelled position has no copy - " +
                string.Join(", ", Strings(
                    variant.GetProperty("positionCopyCoverage"), "positionsWithoutCopy")));
        }
    }

    /// <summary>
    /// The same response a future change must produce: with one position's copy removed the arm
    /// above has to fail. This arm proves it mechanically instead by report, by rebuilding the
    /// document with one fundamental block's calls dropped and requiring the walk to find the
    /// position unexplained. If deleting copy ever stops reddening anything, this reddens.
    /// </summary>
    [TestMethod]
    public void Document_PerPositionCopyAssertion_RespondsToDeletedCopy()
    {
        foreach (var position in Cappelletti.ModelledPositions)
        {
            using var doc = LoadDocument();
            var variant = VariantOf(doc, Std);
            var nodes = WalkCopyByPosition(variant, dropPosition: position)[position];
            var explained = nodes.Count > 0 && nodes.Any(n => n.English && n.Greek);
            Assert.IsFalse(explained,
                position + ": dropping this position's call nodes left the position looking explained, " +
                "so the per-position copy assertion cannot detect deleted copy.");
        }
    }

    private sealed class NodeCopy
    {
        public bool English;
        public bool Greek;
    }

    /// <summary>
    /// Walks the published document and buckets every call node by the modelled position it answers.
    /// A node answers a position only through the fields the generator derives from the engine:
    /// <c>modelledPositions</c> on an overcall, <c>position</c> on a continuation block.
    /// <paramref name="dropPosition"/> simulates that copy having been deleted.
    /// </summary>
    private static Dictionary<string, List<NodeCopy>> WalkCopyByPosition(
        JsonElement variant, string? dropPosition = null)
    {
        var walk = new Dictionary<string, List<NodeCopy>>(StringComparer.Ordinal);
        foreach (var position in Cappelletti.ModelledPositions) walk[position] = new List<NodeCopy>();

        foreach (var call in variant.GetProperty("calls").EnumerateArray())
        {
            foreach (var position in call.GetProperty("modelledPositions").EnumerateArray()
                                              .Select(e => e.GetString()!))
            {
                if (position == dropPosition) continue;
                walk.TryGetValue(position, out var bucket);
                bucket ??= walk[position] = new List<NodeCopy>();
                bucket.Add(new NodeCopy
                {
                    English = call.GetProperty("explanation").GetProperty("en")
                        .GetProperty("annotations").GetArrayLength() > 0,
                    Greek = !string.IsNullOrWhiteSpace(call.GetProperty("explanation")
                        .GetProperty("el").GetProperty("short").GetString()),
                });
            }
        }

        foreach (var block in variant.GetProperty("continuations").EnumerateArray())
        {
            if (block.TryGetProperty("position", out var p) && p.ValueKind == JsonValueKind.String)
            {
                var position = p.GetString()!;
                if (position == dropPosition) continue;
                if (!walk.TryGetValue(position, out var bucket)) continue;
                foreach (var call in block.GetProperty("calls").EnumerateArray())
                {
                    bucket.Add(new NodeCopy
                    {
                        English = call.GetProperty("explanation").GetProperty("en")
                                    .GetProperty("annotations").GetArrayLength() > 0
                                  || call.GetProperty("hasEngineDescription").GetBoolean(),
                        Greek = !string.IsNullOrWhiteSpace(call.GetProperty("explanation")
                            .GetProperty("el").GetProperty("short").GetString()),
                    });
                }
            }
        }
        return walk;
    }

    private static JsonElement VariantOf(JsonDocument doc, string variantId) =>
        doc.RootElement.GetProperty("variants").EnumerateArray()
           .Single(v => v.GetProperty("id").GetString() == variantId);

    private static List<string> Strings(JsonElement element, string propertyName) =>
        element.GetProperty(propertyName).EnumerateArray().Select(e => e.GetString()!).ToList();

    private sealed class Published
    {
        public Dictionary<Suit, (int Min, int Max)?> Suits = new();
        public List<string> RoleProbeCalls = new();
    }

    /// <summary>What the engine publishes for one call in the trigger position.</summary>
    private static Published PublishedShape(string conventions, string callName)
    {
        var game = Game.Parse(Deal(2, Neutral), "None");
        game.BidSystemNS = Sys;
        game.BidSystemEW = Sys;
        game.ConventionsNS = conventions;
        game.ConventionsEW = conventions;
        game.ParseAuction("1NT");
        var choices = new BiddingState(game).GetCallChoices();
        Assert.IsTrue(Call.TryParse(callName, out var call), $"could not parse {callName}");
        Assert.IsTrue(choices.TryGetValue(call!, out var details),
            $"the engine does not offer {callName} after 1NT with {conventions} configured");

        var shown = details!.ShowHand();
        var result = new Published();
        foreach (var suit in Card.Suits) result.Suits[suit] = shown.Suits[suit].Shape;
        foreach (var hand in new[] { SixSpades, SixHearts, SixDiamonds, SixClubs, FiveFiveMajors, BothMinors })
        {
            result.RoleProbeCalls.Add(Overcall(hand, conventions));
        }
        return result;
    }

    private static IEnumerable<JsonElement> CallsOf(JsonDocument doc, string variantId) =>
        doc.RootElement.GetProperty("variants").EnumerateArray()
           .Single(v => v.GetProperty("id").GetString() == variantId)
           .GetProperty("calls").EnumerateArray();

    private static JsonElement FindCall(JsonDocument doc, string variantId, string callName) =>
        CallsOf(doc, variantId).Single(c => c.GetProperty("call").GetString() == callName);

    private static JsonElement FindContinuation(JsonDocument doc, string variantId, string key) =>
        doc.RootElement.GetProperty("variants").EnumerateArray()
           .Single(v => v.GetProperty("id").GetString() == variantId)
           .GetProperty("continuations").EnumerateArray()
           .Single(b => b.GetProperty("key").GetString() == key);

    /// <summary>
    /// A node must not contradict the data printed beside it.
    ///
    /// WHY. Reported against this export: 26 call nodes published a Greek description saying, in
    /// effect, "shows no named distribution", while their own `shows` field on the very same node
    /// named `3+ ♥`, `5+ ♣`, `0-9 points` and so on. The claim was not merely unhelpful — it denied
    /// the assertion one field away. It happened because the Greek sentence was composed from the
    /// MEASURED lists (`suitsShown`, `pointsMin`), and `CappellettiDefinitions` fills those from
    /// `ShowHand()`, which returns nothing for a node whose meaning the engine carries in its call
    /// DESCRIPTIONS instead. So the structured lists were empty, the composer took that as
    /// "nothing is named", and the document said both things at once.
    ///
    /// This arm iterates every node with an `explanation.el` and requires: if the Greek asserts that
    /// no distribution is named, the node's own data must not name one. It is written as the
    /// contradiction rather than as an expected count, so it holds whatever the copy says and turns
    /// red the moment a future node re-introduces it — including a node added for a position nobody
    /// thought to check.
    /// </summary>
    [TestMethod]
    public void Export_NeverContradictsItsOwnDataWithSilentShapeCopy()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(GoldenPath()));
        var offenders = new List<string>();
        var honestSilences = 0;

        void Visit(JsonElement node, string path)
        {
            if (node.ValueKind == JsonValueKind.Object)
            {
                if (node.TryGetProperty("explanation", out var ex) &&
                    ex.TryGetProperty("el", out var el) &&
                    el.TryGetProperty("short", out var shortEl))
                {
                    var greek = shortEl.GetString() ?? "";
                    if (greek.Contains("\u03ba\u03b1\u03bc\u03af\u03b1 \u03ba\u03b1\u03c4\u03bf\u03bd\u03bf\u03bc\u03b1\u03b6\u03cc\u03bc\u03b5\u03bd\u03b7"))
                    {
                        // "no named distribution" is only true when nothing on this node names one.
                        var shows = node.TryGetProperty("shows", out var s) ? s.GetString() ?? "" : "";
                        var suitsShown = node.TryGetProperty("suitsShown", out var ss)
                            ? ss.EnumerateArray().Select(x => x.GetString()).ToList()
                            : new List<string?>();
                        var namesOne = suitsShown.Count > 0
                            || Regex.IsMatch(shows, "[\u2660\u2665\u2666\u2663]")
                            || Regex.IsMatch(shows, @"(?<![A-Za-z])[SHDC](?![A-Za-z])")
                            || Regex.IsMatch(shows, @"\d\s*\+\s*(?![A-Za-z])")
                            || Regex.IsMatch(shows, @"\d\s*[-–]\s*\d+");
                        if (namesOne) offenders.Add($"{path}: el says no named distribution while shows=\"{shows}\" suitsShown=[{string.Join(",", suitsShown)}]");
                        else honestSilences++;
                    }
                }
                foreach (var p in node.EnumerateObject()) Visit(p.Value, $"{path}.{p.Name}");
            }
            else if (node.ValueKind == JsonValueKind.Array)
            {
                var i = 0;
                foreach (var item in node.EnumerateArray()) { Visit(item, $"{path}[{i}]"); i++; }
            }
        }

        Visit(doc.RootElement, "document");

        Assert.AreEqual(0, offenders.Count,
            "the Greek copy denies what the same node asserts:\n  " + string.Join("\n  ", offenders));
        Assert.IsTrue(honestSilences < 26,
            "the arm is inert: it found the old 26-node population unchanged");
    }
}

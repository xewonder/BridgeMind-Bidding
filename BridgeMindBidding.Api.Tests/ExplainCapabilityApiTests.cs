using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BridgeBidding;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BridgeMindBidding.Api.Tests
{
    /// <summary>
    /// The two capability contracts this endpoint owes a consumer:
    ///
    ///   1. POST /suggest-bid answers {"bid":"..."} and NOTHING else unless the caller explicitly
    ///      opts in with {"explain": true}.  The legacy body is pinned byte for byte, because a
    ///      production Greta that rejects an unknown field would otherwise break on deploy.
    ///   2. When a caller does opt in, the expanded object says what the returned call MEANS and
    ///      whether any selected agreement is actually behind it - so an auction outside a
    ///      convention's trigger scope can never be presented as though the convention answered it.
    ///
    /// Plus the capability half of GET /bidding-options: `support` derived from the engine's own
    /// gap lists, the explicit trigger scope, and the four capability terms.
    /// </summary>
    [TestClass]
    public class ExplainCapabilityApiTests
    {
        // East holds 5-5 in the majors: Cappelletti describes it with 2D, the natural ladder with
        // 2S.  Dealer North opens 1NT, so East (position 2) is the overcaller.
        private const string MajorsDeal = "N:- KQJ98.AQ987.5.43 - -";

        // West holds six spades and 7 HCP.  Dealer West passes, North opens 1NT, East passes, South
        // passes: West (position 1) is a PASSED HAND in the balancing seat - the one reachable
        // shape of that position, and the first of the three fundamentals.
        private const string PassedHandDeal = "W:AQJ987.62.54.432 - - -";

        // East holds a balanced 16-count, so East's call over 1NT is the Cappelletti penalty double.
        private const string BalancedEastDeal = "N:- KQJ9.AQT.KJ9.T87 - -";

        // East holds six spades and 7 HCP: one long suit, so Modified Cappelletti describes it with
        // the ambiguous 2D - the exact call a consumer must not read as a natural diamond overcall.
        private const string SixSpadesEastDeal = "N:- AQJ987.62.54.432 - -";

        // West holds 4 spades and 3 hearts with 4 HCP: over partner's 2C it takes the 2D relay.
        private const string AdvancerDeal = "N:- - - KJ98.987.5432.76";

        // North holds a balanced 16-count and is dealer: Precision opens the artificial 1C.
        private const string PrecisionOpenerDeal = "N:KQJ9.AQT.KJ9.T87 - - -";

        // South holds a bust opposite a Precision narrow 1NT opening, which this variant does not
        // implement responses to - a published Precision gap reachable over the wire.
        private const string NarrowNotrumpDeal = "N:- - KQ9.AJT.9876.543 -";

        private static WebApplicationFactory<global::Program> _factory = null!;
        private static HttpClient _client = null!;

        [ClassInitialize]
        public static void StartApp(TestContext context)
        {
            _factory = new WebApplicationFactory<global::Program>();
            _client = _factory.CreateClient();
        }

        [ClassCleanup]
        public static void StopApp()
        {
            _client.Dispose();
            _factory.Dispose();
        }

        // ══════════════════════════════════════════════════════════════════════
        // A. The legacy response is byte-identical for every client that has not opted in
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public async Task Legacy_BodyIsExactlyTheBidFieldAndNothingElse()
        {
            // Pinned as a literal string, not parsed: the point is the bytes.  An extra field, a
            // reordered pair or a stray space is a production-breaking change for a consumer that
            // rejects unknown fields, and parsing would hide all three.
            var body = await PostAsStringAsync(
                Body(MajorsDeal, "None", "1NT", conventionsEW: "Cappelletti"));
            Assert.AreEqual("{\"bid\":\"2D\"}", body);
        }

        [TestMethod]
        public async Task Legacy_OmittedFalseAndNullAllProduceTheIdenticalBody()
        {
            var request = Body(MajorsDeal, "None", "1NT", conventionsEW: "Cappelletti").TrimEnd('}');
            var omitted = await PostAsStringAsync(request + "}");
            var explicitFalse = await PostAsStringAsync(request + ",\"explain\":false}");
            var explicitNull = await PostAsStringAsync(request + ",\"explain\":null}");

            Assert.AreEqual(omitted, explicitFalse, "explain:false changed the legacy body");
            Assert.AreEqual(omitted, explicitNull, "explain:null changed the legacy body");
            Assert.AreEqual("{\"bid\":\"2D\"}", omitted);
        }

        [TestMethod]
        public async Task Legacy_BodyIsIdenticalToTheLibraryAnswerForEveryFixtureAuction()
        {
            // Byte identity is asserted across the positions the explain capability was built for,
            // so the opt-in cannot have leaked into the default path for one shape of auction only.
            var standard = "TwoOverOneGameForce";
            var cases = new[]
            {
                (MajorsDeal, "1NT", "Cappelletti", standard),
                (MajorsDeal, "1NT", "ModifiedCappelletti", standard),
                (MajorsDeal, "1NT", null, standard),
                (PassedHandDeal, "Pass 1NT Pass Pass", "Cappelletti", standard),
                (BalancedEastDeal, "1NT", "Cappelletti", standard),
                (BalancedEastDeal, "1NT X Pass Pass XX", "Cappelletti", standard),
                (AdvancerDeal, "1NT 2C Pass", "Cappelletti", standard),
                (AdvancerDeal, "1NT 2C 2D", "Cappelletti", standard),
                (AdvancerDeal, "1NT X XX", "Cappelletti", standard),
                (MajorsDeal, "1H", "Cappelletti", standard),
                (PrecisionOpenerDeal, "", null, "PrecisionClub"),
                (NarrowNotrumpDeal, "1NT Pass", null, "PrecisionClub"),
            };
            foreach (var (deal, auction, conventions, system) in cases)
            {
                var body = await PostAsStringAsync(
                    Body(deal, "None", auction, bidSystemNS: system, bidSystemEW: system,
                         conventionsEW: conventions));

                using var doc = JsonDocument.Parse(body);
                Assert.AreEqual(1, doc.RootElement.EnumerateObject().Count(),
                    "the default response grew a field for auction '" + auction + "': " + body);
                Assert.IsTrue(doc.RootElement.TryGetProperty("bid", out _),
                    "the default response lost its bid field for auction '" + auction + "'");
                Assert.IsFalse(body.Contains("explain", StringComparison.Ordinal),
                    "the default response mentions explain for auction '" + auction + "': " + body);

                // And it is the library's own answer, so the wrapper is transparent.
                var expected = BridgeBidder.SuggestBid(deal, "None", auction, system, system,
                    conventions, conventions);
                Assert.AreEqual("{\"bid\":\"" + expected + "\"}", body,
                    "the default response is not byte-identical to the library's answer for " + auction);
            }
        }

        [TestMethod]
        public async Task Legacy_ExplainTrueStillCarriesTheIdenticalBidValue()
        {
            // The opt-in ADDS to the response; it never changes the bid.  Asserted across the same
            // fixtures so a divergence between the two code paths cannot slip through.
            var cases = new[]
            {
                (MajorsDeal, "1NT", "Cappelletti"),
                (MajorsDeal, "1NT", "ModifiedCappelletti"),
                (PassedHandDeal, "Pass 1NT Pass Pass", "Cappelletti"),
                (AdvancerDeal, "1NT 2C 2D", "Cappelletti"),
                (AdvancerDeal, "1NT X XX", "Cappelletti"),
                (BalancedEastDeal, "1NT X Pass Pass XX", "Cappelletti"),
                (MajorsDeal, "1H", null),
            };
            foreach (var (deal, auction, conventions) in cases)
            {
                var plain = await PostAsStringAsync(Body(deal, "None", auction, conventionsEW: conventions));
                var explained = await PostAsStringAsync(
                    Body(deal, "None", auction, conventionsEW: conventions).TrimEnd('}') + ",\"explain\":true}");

                var plainBid = JsonDocument.Parse(plain).RootElement.GetProperty("bid").GetString();
                using var doc = JsonDocument.Parse(explained);
                Assert.AreEqual(plainBid, doc.RootElement.GetProperty("bid").GetString(),
                    "explain:true changed the bid for " + auction);
                Assert.AreEqual(plainBid, doc.RootElement.GetProperty("explain")
                    .GetProperty("meaning").GetProperty("engineToken").GetString(),
                    "explain.meaning.engineToken disagrees with bid for " + auction);
                Assert.IsTrue(explained.StartsWith("{\"bid\":", StringComparison.Ordinal),
                    "the expanded response must keep bid as the first field so a prefix reader still works");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // B. The opt-in is explicit and a non-boolean is refused
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("\"yes\"", DisplayName = "a string")]
        [DataRow("1", DisplayName = "a number")]
        [DataRow("0", DisplayName = "zero")]
        [DataRow("{}", DisplayName = "an object")]
        [DataRow("[]", DisplayName = "an array")]
        [DataRow("\"true\"", DisplayName = "the string true")]
        public async Task Explain_NonBooleanValueIsRejectedAs400AndNamesTheField(string value)
        {
            var body = Body(MajorsDeal, "None", "1NT", conventionsEW: "Cappelletti").TrimEnd('}')
                       + ",\"explain\":" + value + "}";
            var response = await PostAsync(body);
            var json = await response.Content.ReadAsStringAsync();

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, json);
            var error = JsonDocument.Parse(json).RootElement.GetProperty("error").GetString()!;
            StringAssert.Contains(error, "explain", "the 400 does not name the offending field");
            StringAssert.Contains(error, "boolean");
            Assert.AreNotEqual("Internal server error.", error, "a bad explain value degraded into a 500");
            Assert.IsFalse(json.Contains("at BridgeBidding"), json);
            Assert.IsFalse(json.Contains("Exception"), json);
        }

        [TestMethod]
        public async Task Explain_BooleanTrueIsAccepted()
        {
            var response = await PostAsync(
                Body(MajorsDeal, "None", "1NT", conventionsEW: "Cappelletti").TrimEnd('}')
                + ",\"explain\":true}");
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode,
                await response.Content.ReadAsStringAsync());
        }

        // ══════════════════════════════════════════════════════════════════════
        // C. The expanded shape is closed
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public async Task Explain_ResponseCarriesExactlyThePublishedClosedFieldSet()
        {
            var json = await ExplainAsync(MajorsDeal, "1NT", "Cappelletti", "TwoOverOneGameForce");
            using var doc = JsonDocument.Parse(json);

            CollectionAssert.AreEqual(
                BidExplanation.RootFields.ToList(),
                doc.RootElement.EnumerateObject().Select(p => p.Name).ToList(),
                "the root of the expanded response is not the published closed set, in order");

            var explain = doc.RootElement.GetProperty("explain");
            CollectionAssert.AreEquivalent(
                BidExplanation.ExplainFields.ToList(),
                explain.EnumerateObject().Select(p => p.Name).ToList(),
                "explain grew or lost a field");

            CollectionAssert.AreEquivalent(
                BidExplanation.MeaningFields.ToList(),
                explain.GetProperty("meaning").EnumerateObject().Select(p => p.Name).ToList(),
                "explain.meaning grew or lost a field");

            CollectionAssert.AreEquivalent(
                BidExplanation.AgreementFields.ToList(),
                explain.GetProperty("system").EnumerateObject().Select(p => p.Name).ToList(),
                "explain.system grew or lost a field");

            var conventions = explain.GetProperty("conventions").EnumerateArray().ToList();
            Assert.IsTrue(conventions.Count > 0, "no conventions were described at all");
            foreach (var convention in conventions)
            {
                CollectionAssert.AreEquivalent(
                    BidExplanation.AgreementFields.ToList(),
                    convention.EnumerateObject().Select(p => p.Name).ToList(),
                    "an explain.conventions entry grew or lost a field");
            }

            foreach (var annotation in explain.GetProperty("meaning").GetProperty("annotations").EnumerateArray())
            {
                CollectionAssert.AreEquivalent(
                    BidExplanation.AnnotationFields.ToList(),
                    annotation.EnumerateObject().Select(p => p.Name).ToList(),
                    "an annotation grew or lost a field");
            }
        }

        [TestMethod]
        public async Task Explain_ThePublishedFieldSetMatchesTheResponseInBothDirections()
        {
            // The set GET /bidding-options publishes must be the set the response actually has:
            // no undocumented field on the wire, and no documented field the wire never sends.
            var options = await GetBiddingOptionsAsync();
            var published = options.GetProperty("explanations").GetProperty("optIn")
                .GetProperty("responseShape").EnumerateArray().Select(e => e.GetString()!).ToList();

            CollectionAssert.AreEqual(
                BidExplanation.ClosedFieldSet.ToList(), published,
                "the published field set is not BidExplanation.ClosedFieldSet");

            var json = await ExplainAsync(MajorsDeal, "1NT", "Cappelletti", "TwoOverOneGameForce");
            using var doc = JsonDocument.Parse(json);
            var actual = new List<string>();
            Walk(doc.RootElement, "", actual);
            actual = actual.Distinct(StringComparer.Ordinal).ToList();

            foreach (var path in actual)
            {
                CollectionAssert.Contains(published, path,
                    "the response carries a field that is not in the published closed set: " + path);
            }
            foreach (var path in published)
            {
                CollectionAssert.Contains(actual, path,
                    "the published closed set advertises a field the response never sends: " + path);
            }
        }

        /// <summary>
        /// Collects every field path of a JSON value.  A path is recorded for each leaf and for each
        /// object- or array-valued field; array indices collapse to "[]" and are only descended into
        /// when the elements are objects, so an array of scalars contributes its own path and nothing
        /// else.  The two suit-keyed maps are treated as single leaves: their keys are data, not
        /// contract, and enumerating them would make the published set depend on the fixture hand.
        /// </summary>
        private static void Walk(JsonElement element, string prefix, List<string> paths)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject())
                    {
                        var path = prefix.Length == 0 ? property.Name : prefix + "." + property.Name;
                        if (path is "explain.meaning.promisedLengths" or "explain.meaning.publishedShape")
                        {
                            paths.Add(path);
                            continue;
                        }
                        if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                        {
                            paths.Add(path);
                        }
                        Walk(property.Value, path, paths);
                    }
                    break;

                case JsonValueKind.Array:
                    var first = element.EnumerateArray().Cast<JsonElement?>().FirstOrDefault();
                    if (first?.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var item in element.EnumerateArray())
                        {
                            Walk(item, prefix + "[]", paths);
                        }
                    }
                    break;

                default:
                    paths.Add(prefix);
                    break;
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // D. The meaning of the returned bid
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public async Task Explain_IdentifiesAnArtificialBidAndNamesNoSuitForIt()
        {
            // Modified Cappelletti 2D is the exact call the interpreter historically misread as a
            // natural diamond overcall.  The explanation must say artificial, promise no suit, and
            // flag the denomination as ambiguous.
            var meaning = await MeaningAsync(
                SixSpadesEastDeal, "1NT", "ModifiedCappelletti", "TwoOverOneGameForce");

            Assert.AreEqual("2D", meaning.GetProperty("engineToken").GetString());
            Assert.AreEqual("2D", meaning.GetProperty("call").GetString());
            Assert.AreEqual("suitBid", meaning.GetProperty("callType").GetString());
            Assert.AreEqual(2, meaning.GetProperty("level").GetInt32());
            Assert.AreEqual("Diamonds", meaning.GetProperty("denomination").GetString());
            Assert.IsTrue(meaning.GetProperty("artificial").GetBoolean(), "an ambiguous 2D was called natural");
            Assert.IsFalse(meaning.GetProperty("natural").GetBoolean());
            Assert.IsTrue(meaning.GetProperty("denominationIsAmbiguous").GetBoolean());
            Assert.AreEqual(0, meaning.GetProperty("suitsShown").GetArrayLength(),
                "the explanation promised a suit the engine never published");
            Assert.AreEqual(0, meaning.GetProperty("promisedLengths").EnumerateObject().Count(),
                "a length was invented for the Modified 2D");

            // The same hand under the STANDARD treatment bids 2C and is equally ambiguous: the
            // denomination carries no suit information under either variant.
            var standard = await MeaningAsync(
                SixSpadesEastDeal, "1NT", "Cappelletti", "TwoOverOneGameForce");
            Assert.AreEqual("2C", standard.GetProperty("engineToken").GetString());
            Assert.IsTrue(standard.GetProperty("denominationIsAmbiguous").GetBoolean());
            Assert.AreEqual(0, standard.GetProperty("suitsShown").GetArrayLength());
        }

        [TestMethod]
        public async Task Explain_TheModifiedBothMajorsBidIsTwoClubsAndNamesBothMajors()
        {
            // The variant discriminator on the wire: the same 5-5 major hand is 2D under the
            // standard treatment and 2C under the modified one, and BOTH publish the two majors.
            var modified = await MeaningAsync(MajorsDeal, "1NT", "ModifiedCappelletti", "TwoOverOneGameForce");
            Assert.AreEqual("2C", modified.GetProperty("engineToken").GetString());
            Assert.IsTrue(modified.GetProperty("artificial").GetBoolean(),
                "Modified 2C shows both majors; it does not promise clubs");
            CollectionAssert.AreEquivalent(new List<string> { "Hearts", "Spades" },
                modified.GetProperty("suitsShown").EnumerateArray().Select(e => e.GetString()).ToList());
            Assert.IsFalse(modified.GetProperty("denominationIsAmbiguous").GetBoolean());

            var standard = await MeaningAsync(MajorsDeal, "1NT", "Cappelletti", "TwoOverOneGameForce");
            Assert.AreEqual("2D", standard.GetProperty("engineToken").GetString());
            Assert.AreNotEqual(
                modified.GetProperty("engineToken").GetString(),
                standard.GetProperty("engineToken").GetString(),
                "the two variants produced the same call for the same hand, so the wire does not discriminate");
        }

        [TestMethod]
        public async Task Explain_IdentifiesTheStandardBothMajorsBidAndNamesBothMajors()
        {
            var meaning = await MeaningAsync(MajorsDeal, "1NT", "Cappelletti", "TwoOverOneGameForce");

            Assert.AreEqual("2D", meaning.GetProperty("engineToken").GetString());
            Assert.IsTrue(meaning.GetProperty("artificial").GetBoolean(),
                "standard 2D shows both majors; it does not promise diamonds");
            var shown = meaning.GetProperty("suitsShown").EnumerateArray().Select(e => e.GetString()).ToList();
            CollectionAssert.AreEquivalent(new List<string> { "Hearts", "Spades" }, shown,
                "the both-majors bid does not publish exactly the two majors");
            Assert.IsFalse(meaning.GetProperty("denominationIsAmbiguous").GetBoolean(),
                "the standard 2D is artificial but not ambiguous: it names both majors");
        }

        [TestMethod]
        public async Task Explain_IdentifiesANaturalOvercallWhenNoConventionIsSelected()
        {
            var meaning = await MeaningAsync(MajorsDeal, "1NT", null, "TwoOverOneGameForce");

            Assert.AreEqual("2S", meaning.GetProperty("engineToken").GetString());
            Assert.IsTrue(meaning.GetProperty("natural").GetBoolean(), "a natural 2S was called artificial");
            Assert.IsFalse(meaning.GetProperty("artificial").GetBoolean());
            CollectionAssert.Contains(
                meaning.GetProperty("suitsShown").EnumerateArray().Select(e => e.GetString()).ToList(),
                "Spades");
        }

        [TestMethod]
        public async Task Explain_ReportsForcingStatusOnlyWhereTheEnginePublishesIt()
        {
            // The advancer's relay is registered forcing for one round, so forcingKnown and the
            // flag are both true.  forcingKnown exists so a call the engine attached no properties
            // to cannot be reported as "not forcing" - which is a claim it never made.
            var relay = await MeaningAsync(AdvancerDeal, "1NT 2C Pass", "Cappelletti", "TwoOverOneGameForce");
            Assert.AreEqual("2D", relay.GetProperty("engineToken").GetString());
            Assert.IsTrue(relay.GetProperty("forcingKnown").GetBoolean());
            Assert.IsTrue(relay.GetProperty("forcingOneRound").GetBoolean(),
                "the relay ask is not reported as forcing one round");
            Assert.IsFalse(relay.GetProperty("forcingToGame").GetBoolean());
            Assert.IsTrue(relay.GetProperty("hasResponses").GetBoolean());

            var overcall = await MeaningAsync(MajorsDeal, "1NT", "Cappelletti", "TwoOverOneGameForce");
            Assert.IsTrue(overcall.GetProperty("forcingKnown").GetBoolean());
            Assert.IsFalse(overcall.GetProperty("forcingOneRound").GetBoolean(),
                "a Cappelletti overcall is not forcing");
            Assert.IsTrue(overcall.GetProperty("hasResponses").GetBoolean());
        }

        [TestMethod]
        public async Task Explain_CarriesTheEnginesOwnAnnotationTextAndRuleDescriptions()
        {
            var meaning = await MeaningAsync(MajorsDeal, "1NT", "Cappelletti", "TwoOverOneGameForce");

            var annotations = meaning.GetProperty("annotations").EnumerateArray().ToList();
            Assert.IsTrue(annotations.Count > 0, "the explanation carries no engine annotation text");
            CollectionAssert.Contains(
                annotations.Select(a => a.GetProperty("type").GetString()).ToList(), "alert");
            StringAssert.Contains(
                string.Join(" | ", annotations.Select(a => a.GetProperty("text").GetString())),
                "5-5 or better in both majors",
                "the alert text the opponents are entitled to is missing from the explanation");

            var descriptions = meaning.GetProperty("ruleDescriptions");
            Assert.AreEqual(JsonValueKind.Array, descriptions.ValueKind);
            Assert.IsTrue(descriptions.GetArrayLength() > 0);
            Assert.AreEqual(JsonValueKind.Array, descriptions.EnumerateArray().First().ValueKind);
        }

        [TestMethod]
        public async Task Explain_EngineTokenIsAlwaysParseableByTheEngine()
        {
            // The readable name and the sendable token are both published because Call.Parse
            // throws on "Double".  A consumer that sends the wrong one back gets a 400.
            var cases = new[]
            {
                (BalancedEastDeal, "1NT", "Cappelletti"),
                (MajorsDeal, "1NT", "Cappelletti"),
                (AdvancerDeal, "1NT 2C Pass", "Cappelletti"),
                (PassedHandDeal, "Pass 1NT Pass Pass", "Cappelletti"),
            };
            foreach (var (deal, auction, conventions) in cases)
            {
                var meaning = await MeaningAsync(deal, auction, conventions, "TwoOverOneGameForce");
                var token = meaning.GetProperty("engineToken").GetString()!;
                var readable = meaning.GetProperty("call").GetString()!;

                try
                {
                    Call.Parse(token);
                }
                catch (Exception ex)
                {
                    Assert.Fail("engineToken '" + token + "' is not parseable by Call.Parse: " + ex.Message);
                }
                Assert.IsTrue(readable is "Double" or "Redouble" || readable == token,
                    "the readable name and the engine token differ for an ordinary bid: " + readable);
            }

            // The penalty double is the case the token boundary exists for.
            var doubleMeaning = await MeaningAsync(BalancedEastDeal, "1NT", "Cappelletti", "TwoOverOneGameForce");
            Assert.AreEqual("X", doubleMeaning.GetProperty("engineToken").GetString());
            Assert.AreEqual("Double", doubleMeaning.GetProperty("call").GetString());
            Assert.AreEqual("double", doubleMeaning.GetProperty("callType").GetString());
        }

        // ══════════════════════════════════════════════════════════════════════
        // E. Selected / applicable / supported / unsupported, per auction
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public async Task Capability_InsideTheTriggerScopeTheConventionIsSelectedApplicableAndSupported()
        {
            var explain = await ExplainObjectAsync(MajorsDeal, "1NT", "Cappelletti", "TwoOverOneGameForce");
            var convention = Convention(explain, BiddingIdentifiers.Cappelletti);

            Assert.AreEqual("convention", convention.GetProperty("kind").GetString());
            Assert.AreEqual("EW", convention.GetProperty("pair").GetString(),
                "capability was reported for the wrong partnership");
            Assert.IsTrue(convention.GetProperty("selected").GetBoolean());
            Assert.IsTrue(convention.GetProperty("applicable").GetBoolean());
            Assert.IsTrue(convention.GetProperty("supported").GetBoolean());
            Assert.AreEqual("partial", convention.GetProperty("support").GetString());
            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("gap").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("nearMissGap").ValueKind);
            Assert.IsFalse(explain.GetProperty("outsideSelectedConvention").GetBoolean());
            Assert.AreEqual(0, explain.GetProperty("caveats").GetArrayLength(),
                "an auction inside the agreement raised a caveat");

            // The other variant was NOT selected, and is reported as such rather than omitted.
            var modified = Convention(explain, BiddingIdentifiers.ModifiedCappelletti);
            Assert.IsFalse(modified.GetProperty("selected").GetBoolean());
            Assert.IsFalse(modified.GetProperty("applicable").GetBoolean());
            Assert.IsFalse(modified.GetProperty("supported").GetBoolean());
            StringAssert.Contains(modified.GetProperty("applicabilityReason").GetString(), "not selected");
        }

        [TestMethod]
        public async Task Capability_APassedHandWithoutTheAgreementIsModelledAndSaysSoWithoutACaveat()
        {
            // The DEFAULT.  The natural ladder governs, the call carries the agreement-off note, and
            // because that is a separate agreement rather than a hole in this one, nothing is
            // reported as a gap and no caveat is raised.  This is the arm that would go red if the
            // passed hand were quietly re-gapped or if the note were written with the gap prefix.
            var explain = await ExplainObjectAsync(
                PassedHandDeal, "Pass 1NT Pass Pass", "Cappelletti", "TwoOverOneGameForce");
            var convention = Convention(explain, BiddingIdentifiers.Cappelletti);

            Assert.AreEqual("W", explain.GetProperty("seat").GetString());
            Assert.AreEqual("Overcaller", explain.GetProperty("role").GetString());
            Assert.IsTrue(convention.GetProperty("selected").GetBoolean());
            Assert.IsFalse(convention.GetProperty("applicable").GetBoolean(),
                "the artificial rungs fired for a passed hand that never agreed them");
            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("nearMissGap").ValueKind,
                "the agreement-off passed hand is still reported as a near miss");
            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("gap").ValueKind,
                "the agreement-off passed hand is still reported as a gap");
            StringAssert.Contains(convention.GetProperty("applicabilityReason").GetString(), "passed hand");

            Assert.IsFalse(explain.GetProperty("outsideSelectedConvention").GetBoolean(),
                "a modelled answer raised the honest-reporting flag as if it were a hole");
            Assert.AreEqual(0, explain.GetProperty("caveats").GetArrayLength(),
                "the agreement-off passed hand still raises caveats: " +
                string.Join(" | ", explain.GetProperty("caveats").EnumerateArray().Select(e => e.GetString()!)));

            // The note itself is on the call, under a prefix distinct from the gap prefix.
            var annotations = explain.GetProperty("meaning").GetProperty("annotations")
                .EnumerateArray().Select(a => a.GetProperty("text").GetString()!).ToList();
            Assert.IsTrue(annotations.Any(t =>
                    t.StartsWith(UserText.CappellettiAfterPassOff, StringComparison.Ordinal)),
                "the call does not say the after-pass agreement is off: " + string.Join(" | ", annotations));
            Assert.IsFalse(annotations.Any(t =>
                    t.StartsWith(UserText.CappellettiUnsupported, StringComparison.Ordinal)),
                "the agreement-off note was written with the unsupported-gap prefix, so a consumer " +
                "cannot tell a modelled answer from a hole");
        }

        [TestMethod]
        public async Task Capability_APassedHandWithTheAgreementIsApplicableAndSupported()
        {
            // The toggle on the wire: same auction, same seat, different agreement, and the response
            // says the convention IS in force with no gap and no caveat.
            var explain = await ExplainObjectAsync(PassedHandDeal, "Pass 1NT Pass Pass",
                "Cappelletti,CappellettiAfterPass", "TwoOverOneGameForce");
            var convention = Convention(explain, BiddingIdentifiers.Cappelletti);

            Assert.IsTrue(convention.GetProperty("selected").GetBoolean());
            Assert.IsTrue(convention.GetProperty("applicable").GetBoolean(),
                "the after-pass agreement did not make the passed hand applicable");
            Assert.IsTrue(convention.GetProperty("supported").GetBoolean(),
                "a passed hand inside the agreement was reported as unsupported");
            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("gap").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("nearMissGap").ValueKind);
            Assert.IsFalse(explain.GetProperty("outsideSelectedConvention").GetBoolean());
            Assert.AreEqual(0, explain.GetProperty("caveats").GetArrayLength());

            // And the call it made is the convention's own rung, alerted as such.
            var meaning = explain.GetProperty("meaning");
            Assert.AreEqual("2C", meaning.GetProperty("engineToken").GetString(),
                "the passed hand did not bid the one-suited rung");
            Assert.IsTrue(meaning.GetProperty("artificial").GetBoolean(),
                "the passed hand's artificial 2C is not marked artificial");
        }

        [TestMethod]
        public async Task Capability_InterferenceOverOurBidIsAnAgreementNotAnUnsupportedContinuation()
        {
            var explain = await ExplainObjectAsync(AdvancerDeal, "1NT 2C 2D", "Cappelletti", "TwoOverOneGameForce");
            var convention = Convention(explain, BiddingIdentifiers.Cappelletti);

            Assert.IsTrue(convention.GetProperty("selected").GetBoolean());
            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("gap").ValueKind,
                "ordinary interference is still stamped as a gap on the wire");
            Assert.IsFalse(explain.GetProperty("outsideSelectedConvention").GetBoolean(),
                "a modelled interference answer was flagged as outside the selected convention");
            Assert.AreEqual(0, explain.GetProperty("caveats").GetArrayLength(),
                "interference still raises caveats: " +
                string.Join(" | ", explain.GetProperty("caveats").EnumerateArray().Select(e => e.GetString()!)));

            // The trigger itself is not what applies here - this is an ADVANCE - and the wire says so.
            Assert.IsFalse(convention.GetProperty("applicable").GetBoolean());
            StringAssert.Contains(convention.GetProperty("applicabilityReason").GetString(),
                "not the trigger position",
                "the wire does not say which half of the agreement answered this seat");
        }

        [TestMethod]
        public async Task Capability_ARedoubledOneNotrumpIsTheDefensiveAgreementNotAGap()
        {
            var explain = await ExplainObjectAsync(AdvancerDeal, "1NT X XX", "Cappelletti", "TwoOverOneGameForce");
            var convention = Convention(explain, BiddingIdentifiers.Cappelletti);

            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("gap").ValueKind,
                "a redoubled 1NT is still reported as a gap");
            Assert.IsFalse(explain.GetProperty("outsideSelectedConvention").GetBoolean(),
                "the honest-reporting flag was raised for a modelled defensive agreement");

            // The advancer's seat is not the overcaller's, so the TRIGGER gate is not what excludes
            // it - the rungs are off by agreement and the defensive structure answers.  The wire has
            // to say WHICH half answered, or a consumer cannot tell a defensive agreement from a gap.
            Assert.IsFalse(convention.GetProperty("applicable").GetBoolean());
            StringAssert.Contains(convention.GetProperty("applicabilityReason").GetString(),
                "not the trigger position",
                "the wire does not name the half of the agreement that answered this seat");
            StringAssert.Contains(convention.GetProperty("applicabilityReason").GetString(),
                Cappelletti.PositionAdvancerOverTheirRedouble,
                "the wire does not name the modelled position that answered");
            Assert.AreEqual(0, explain.GetProperty("caveats").GetArrayLength(),
                "a modelled defensive agreement still raises caveats");
            Assert.AreEqual("1NT redoubled", explain.GetProperty("contract").GetString(),
                "the contract state that drives the agreement is not published");
        }

        [TestMethod]
        public async Task Capability_ANonCappellettiAuctionRaisesNoConventionCaveat()
        {
            // Crying wolf is as bad as staying silent: if every auction carried a Cappelletti
            // caveat, a consumer could not tell the ones that matter.  A 1H opening is outside the
            // trigger scope but is not a near miss, and must be reported clean.
            var explain = await ExplainObjectAsync(MajorsDeal, "1H", "Cappelletti", "TwoOverOneGameForce");
            var convention = Convention(explain, BiddingIdentifiers.Cappelletti);

            Assert.IsTrue(convention.GetProperty("selected").GetBoolean());
            Assert.IsFalse(convention.GetProperty("applicable").GetBoolean());
            Assert.IsFalse(convention.GetProperty("supported").GetBoolean());
            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("gap").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("nearMissGap").ValueKind);
            Assert.AreEqual(Cappelletti.GapNonOneNotrumpOpening,
                convention.GetProperty("applicabilityReason").GetString(),
                "the reason does not name the trigger-scope condition that excluded this auction");
            Assert.IsFalse(explain.GetProperty("outsideSelectedConvention").GetBoolean());
            Assert.AreEqual(0, explain.GetProperty("caveats").GetArrayLength());
        }

        [TestMethod]
        public async Task Capability_NoConventionSelectedMeansNothingIsClaimedAndNothingIsCaveated()
        {
            var explain = await ExplainObjectAsync(MajorsDeal, "1NT", null, "TwoOverOneGameForce");

            var conventions = explain.GetProperty("conventions").EnumerateArray().ToList();
            Assert.IsTrue(conventions.Count > 0, "the response describes no conventions at all");
            foreach (var convention in conventions)
            {
                Assert.IsFalse(convention.GetProperty("selected").GetBoolean());
                Assert.IsFalse(convention.GetProperty("applicable").GetBoolean());
                Assert.IsFalse(convention.GetProperty("supported").GetBoolean());
                Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("gap").ValueKind);
                Assert.AreEqual(JsonValueKind.Null, convention.GetProperty("nearMissGap").ValueKind);
            }
            Assert.IsFalse(explain.GetProperty("outsideSelectedConvention").GetBoolean());
            Assert.AreEqual(0, explain.GetProperty("caveats").GetArrayLength());

            var system = explain.GetProperty("system");
            Assert.AreEqual(BiddingIdentifiers.TwoOverOneGameForce, system.GetProperty("id").GetString());
            Assert.AreEqual("system", system.GetProperty("kind").GetString());
            Assert.IsTrue(system.GetProperty("selected").GetBoolean(),
                "an omitted bidSystemNS is still a selection of the library default");
            Assert.AreEqual("full", system.GetProperty("support").GetString());
            Assert.IsTrue(system.GetProperty("supported").GetBoolean());
        }

        [TestMethod]
        public async Task Capability_APrecisionOpeningIsReportedAsSupportedAndArtificial()
        {
            var explain = await ExplainObjectAsync(PrecisionOpenerDeal, "", null, "PrecisionClub");
            var system = explain.GetProperty("system");

            Assert.AreEqual(BiddingIdentifiers.PrecisionClub, system.GetProperty("id").GetString());
            Assert.AreEqual("partial", system.GetProperty("support").GetString());
            Assert.IsTrue(system.GetProperty("selected").GetBoolean());
            Assert.IsTrue(system.GetProperty("supported").GetBoolean(),
                "the strong artificial 1C is a Precision agreement and must be reported as supported");
            Assert.AreEqual(JsonValueKind.Null, system.GetProperty("gap").ValueKind);
            Assert.AreEqual("1C", explain.GetProperty("meaning").GetProperty("engineToken").GetString());
            Assert.IsTrue(explain.GetProperty("meaning").GetProperty("artificial").GetBoolean(),
                "the strong artificial 1C is not reported as artificial");
            Assert.AreEqual(0, explain.GetProperty("caveats").GetArrayLength());
        }

        [TestMethod]
        public async Task Capability_APrecisionFallThroughPositionNamesTheGapOnTheWire()
        {
            // Responses to the Precision narrow 1NT opening are a published gap.  The point of the
            // system entry is that the wire says so, rather than a consumer having to know.
            var explain = await ExplainObjectAsync(NarrowNotrumpDeal, "1NT Pass", null, "PrecisionClub");
            var system = explain.GetProperty("system");

            Assert.AreEqual("partial", system.GetProperty("support").GetString());
            Assert.IsFalse(system.GetProperty("supported").GetBoolean(),
                "a fall-through position was reported as supported by the system");
            Assert.AreEqual(PrecisionRespond.GapNarrowNotrump, system.GetProperty("gap").GetString(),
                "the fall-through named the wrong gap");
            CollectionAssert.Contains(PrecisionClub.ReportedGaps.ToList(),
                system.GetProperty("gap").GetString(),
                "the gap named on the wire is not one the engine reports");

            var caveats = string.Join(" | ", explain.GetProperty("caveats")
                .EnumerateArray().Select(e => e.GetString()!));
            StringAssert.Contains(caveats, "NOT part of PrecisionClub");
        }

        // ══════════════════════════════════════════════════════════════════════
        // F. GET /bidding-options: capability is derived and scope is explicit
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public async Task BiddingOptions_SupportIsDerivedFromTheEnginesGapLists()
        {
            var options = await GetBiddingOptionsAsync();

            foreach (var entry in options.GetProperty("systems").EnumerateArray()
                         .Concat(options.GetProperty("conventions").EnumerateArray()))
            {
                var id = entry.GetProperty("id").GetString()!;
                var support = entry.GetProperty("support").GetString()!;
                var gaps = entry.GetProperty("unsupportedContinuations").GetArrayLength();
                var count = entry.GetProperty("reportedGapCount").GetInt32();
                var derivedFrom = entry.GetProperty("supportDerivedFrom").GetString()!;

                Assert.AreEqual(gaps, count, id + ": reportedGapCount disagrees with the gap list");
                Assert.AreEqual(gaps == 0 ? "full" : "partial", support,
                    id + ": support is not a function of the gap list the engine reports");
                StringAssert.Contains(derivedFrom, "ReportedGaps",
                    id + ": support does not say where it comes from");
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.GetProperty("reportedGapSource").GetString()),
                    id + ": no engine source named for the gap list");
            }

            // And the scale is used at both ends, otherwise the invariant above could hold for a
            // value that never varies - which is exactly the defect this replaces.
            var standard = options.GetProperty("systems").EnumerateArray()
                .Single(s => s.GetProperty("id").GetString() == BiddingIdentifiers.TwoOverOneGameForce);
            var precision = options.GetProperty("systems").EnumerateArray()
                .Single(s => s.GetProperty("id").GetString() == BiddingIdentifiers.PrecisionClub);
            Assert.AreEqual("full", standard.GetProperty("support").GetString());
            Assert.AreEqual(0, standard.GetProperty("reportedGapCount").GetInt32());
            Assert.AreEqual("partial", precision.GetProperty("support").GetString());
            Assert.AreEqual(PrecisionClub.ReportedGaps.Length, precision.GetProperty("reportedGapCount").GetInt32());

            var conventions = options.GetProperty("conventions").EnumerateArray().ToList();
            Assert.IsTrue(conventions.Count >= 2);
            foreach (var convention in conventions)
            {
                Assert.AreEqual("partial", convention.GetProperty("support").GetString());
                Assert.AreEqual(Cappelletti.ReportedGaps.Length,
                    convention.GetProperty("reportedGapCount").GetInt32());
                CollectionAssert.AreEqual(Cappelletti.ReportedGaps.ToList(),
                    convention.GetProperty("unsupportedContinuations").EnumerateArray()
                        .Select(e => e.GetString()).ToList(),
                    "the wire gap list is not Cappelletti.ReportedGaps, in order");
            }
        }

        [TestMethod]
        public async Task BiddingOptions_TriggerScopeIsPublishedAndExplicitlyExcludesTheNonTriggers()
        {
            var options = await GetBiddingOptionsAsync();
            var conventions = options.GetProperty("conventions").EnumerateArray().ToList();
            Assert.IsTrue(conventions.Count >= 2);

            foreach (var convention in conventions)
            {
                var id = convention.GetProperty("id").GetString()!;
                var scope = convention.GetProperty("triggerScope");
                Assert.AreEqual(JsonValueKind.Object, scope.ValueKind, id + " publishes no trigger scope");

                CollectionAssert.AreEqual(Cappelletti.TriggerConditions.ToList(),
                    scope.GetProperty("conditions").EnumerateArray().Select(e => e.GetString()!).ToList(),
                    id + ": the published conditions are not the engine's own array");
                CollectionAssert.AreEqual(Cappelletti.TriggersOn.ToList(),
                    scope.GetProperty("triggersOn").EnumerateArray().Select(e => e.GetString()!).ToList(),
                    id + ": the published triggers are not the engine's own array");
                CollectionAssert.AreEqual(Cappelletti.DoesNotTriggerOn.ToList(),
                    scope.GetProperty("doesNotTriggerOn").EnumerateArray().Select(e => e.GetString()!).ToList(),
                    id + ": the published non-triggers are not the engine's own array");

                // Item 2 of the reported gaps must be DEFINED scope, not an ambiguity a consumer
                // has to guess at.
                var doesNot = string.Join(" | ", scope.GetProperty("doesNotTriggerOn")
                    .EnumerateArray().Select(e => e.GetString()!));
                StringAssert.Contains(doesNot, "1NT OVERCALL", id + ": a 1NT overcall is not excluded explicitly");
                StringAssert.Contains(doesNot, "2NT opening", id + ": a 2NT opening is not excluded explicitly");
                StringAssert.Contains(doesNot, "strong-club", id + ": a strong-club opening is not excluded explicitly");
                StringAssert.Contains(doesNot, "doubled or redoubled", id);
                StringAssert.Contains(doesNot, "passed hand", id);

                StringAssert.Contains(scope.GetProperty("evaluatedBy").GetString(), "EvaluateTrigger");
                StringAssert.Contains(scope.GetProperty("reportedBy").GetString(), "GapNameOf");
            }
        }

        [TestMethod]
        public async Task BiddingOptions_CapabilityModelNamesAllFourTermsAndSaysSupportIsDerived()
        {
            var options = await GetBiddingOptionsAsync();
            var model = options.GetProperty("capabilityModel");

            var terms = model.GetProperty("terms").EnumerateArray()
                .Select(t => t.GetProperty("term").GetString()!).ToList();
            CollectionAssert.AreEquivalent(
                new List<string> { "selected", "applicable", "supported", "unsupported" }, terms,
                "the four capability terms are not all defined on the wire");

            foreach (var term in model.GetProperty("terms").EnumerateArray())
            {
                var name = term.GetProperty("term").GetString();
                Assert.IsFalse(string.IsNullOrWhiteSpace(term.GetProperty("meaning").GetString()),
                    name + " has no meaning published");
                Assert.IsFalse(string.IsNullOrWhiteSpace(term.GetProperty("reportedOn").GetString()),
                    name + " does not say where it is reported");
            }

            Assert.IsTrue(model.GetProperty("supportIsDerived").GetBoolean(),
                "support is not advertised as derived");
            StringAssert.Contains(model.GetProperty("supportDerivation").GetString(), "ReportedGaps");
        }

        [TestMethod]
        public async Task BiddingOptions_ExplainOptInIsPublishedWithItsWholeContract()
        {
            var options = await GetBiddingOptionsAsync();
            var explanations = options.GetProperty("explanations");
            var optIn = explanations.GetProperty("optIn");

            // The DEFAULT response still carries no explanation text, so the claim an existing
            // consumer may already rely on stays true.
            Assert.IsFalse(explanations.GetProperty("onSuggestBidResponse").GetBoolean(),
                "the default response was advertised as carrying explanations");
            CollectionAssert.AreEqual(new List<string> { "en" },
                explanations.GetProperty("languages").EnumerateArray().Select(e => e.GetString()!).ToList());

            Assert.AreEqual("POST /suggest-bid", optIn.GetProperty("endpoint").GetString());
            Assert.AreEqual("explain", optIn.GetProperty("requestField").GetString());
            Assert.AreEqual("boolean", optIn.GetProperty("requestFieldType").GetString());
            Assert.AreEqual(400, optIn.GetProperty("nonBooleanIsRejectedWith").GetInt32());
            Assert.IsTrue(optIn.GetProperty("legacyResponseIsByteIdentical").GetBoolean());
            Assert.AreEqual("{\"bid\":\"...\"}", optIn.GetProperty("legacyResponseWhenOmittedOrFalse").GetString());
            CollectionAssert.AreEqual(BidExplanation.ClosedFieldSet.ToList(),
                optIn.GetProperty("responseShape").EnumerateArray().Select(e => e.GetString()!).ToList());
        }

        [TestMethod]
        public async Task BiddingOptions_EveryFieldTheExistingContractConsumersReadIsStillPresent()
        {
            // Additive only.  Greta reads systems, aliases, selectable, support, named gaps,
            // incompatible pairs, rejected tokens and explanation availability; if any of those
            // moved or changed type the change would not be additive and would need versioning.
            var options = await GetBiddingOptionsAsync();

            Assert.AreEqual(BiddingOptionsResponse.CurrentSchemaVersion,
                options.GetProperty("schemaVersion").GetInt32(),
                "the published schema version is not the one the code declares");

            var systems = options.GetProperty("systems").EnumerateArray().ToList();
            Assert.IsTrue(systems.Count >= 2);
            foreach (var system in systems)
            {
                Assert.AreEqual(JsonValueKind.String, system.GetProperty("id").ValueKind);
                Assert.AreEqual(JsonValueKind.Array, system.GetProperty("aliases").ValueKind);
                Assert.AreEqual(JsonValueKind.True, system.GetProperty("selectable").ValueKind);
                Assert.AreEqual(JsonValueKind.String, system.GetProperty("support").ValueKind);
                Assert.AreEqual(JsonValueKind.Array, system.GetProperty("unsupportedContinuations").ValueKind);
                Assert.IsTrue(system.GetProperty("support").GetString() is "full" or "partial",
                    "the support vocabulary changed, which is NOT backward compatible");
            }

            foreach (var convention in options.GetProperty("conventions").EnumerateArray())
            {
                Assert.AreEqual(JsonValueKind.String, convention.GetProperty("id").ValueKind);
                Assert.AreEqual(JsonValueKind.Array, convention.GetProperty("aliases").ValueKind);
                Assert.AreEqual(JsonValueKind.True, convention.GetProperty("selectable").ValueKind);
                Assert.AreEqual(JsonValueKind.String, convention.GetProperty("support").ValueKind);
                Assert.AreEqual(JsonValueKind.Array, convention.GetProperty("incompatibleWith").ValueKind);
                Assert.AreEqual(JsonValueKind.Array, convention.GetProperty("unsupportedContinuations").ValueKind);
            }

            var rejected = options.GetProperty("rejectedTokens").EnumerateArray().ToList();
            // SAYC is now implemented and selectable, so the legacy LC-Basic tag is the remaining
            // deliberately-refused token.  At least one refusal must still be published.
            Assert.IsTrue(rejected.Count >= 1);
            foreach (var token in rejected)
            {
                Assert.AreEqual(JsonValueKind.String, token.GetProperty("token").ValueKind);
                Assert.AreEqual(JsonValueKind.String, token.GetProperty("reason").ValueKind);
            }

            // The single incompatible pair is still the single incompatible pair.
            var cappelletti = options.GetProperty("conventions").EnumerateArray()
                .Single(c => c.GetProperty("id").GetString() == BiddingIdentifiers.Cappelletti);
            CollectionAssert.AreEqual(
                new List<string> { BiddingIdentifiers.ModifiedCappelletti },
                cappelletti.GetProperty("incompatibleWith").EnumerateArray()
                    .Select(e => e.GetString()!).ToList());
            CollectionAssert.Contains(
                cappelletti.GetProperty("aliases").EnumerateArray().Select(e => e.GetString()!).ToList(),
                BiddingIdentifiers.Hamilton);
        }

        // ── helpers ──────────────────────────────────────────────────────────────────────

        private static JsonElement Convention(JsonElement explain, string id) =>
            explain.GetProperty("conventions").EnumerateArray()
                .Single(c => c.GetProperty("id").GetString() == id);

        private static async Task<string> ExplainAsync(
            string deal, string auction, string? conventions, string system) =>
            await PostAsStringAsync(
                Body(deal, "None", auction, bidSystemNS: system, bidSystemEW: system,
                     conventionsEW: conventions).TrimEnd('}') + ",\"explain\":true}");

        private static async Task<JsonElement> ExplainObjectAsync(
            string deal, string auction, string? conventions, string system)
        {
            var json = await ExplainAsync(deal, auction, conventions, system);
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("explain").Clone();
        }

        private static async Task<JsonElement> MeaningAsync(
            string deal, string auction, string? conventions, string system)
        {
            var json = await ExplainAsync(deal, auction, conventions, system);
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("explain").GetProperty("meaning").Clone();
        }

        private static async Task<JsonElement> GetBiddingOptionsAsync()
        {
            var response = await _client.GetAsync("/bidding-options");
            var json = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, json);
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.Clone();
        }

        private static async Task<string> PostAsStringAsync(string body)
        {
            var response = await PostAsync(body);
            var json = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, json);
            return json;
        }

        private static Task<HttpResponseMessage> PostAsync(string body) =>
            _client.PostAsync("/suggest-bid", new StringContent(body, Encoding.UTF8, "application/json"));

        private static string Body(string deal, string vulnerable, string auction,
                                   string? bidSystemNS = null, string? bidSystemEW = null,
                                   string? conventionsNS = null, string? conventionsEW = null)
        {
            var sb = new StringBuilder("{\"deal\":\"").Append(deal)
                .Append("\",\"vulnerable\":\"").Append(vulnerable)
                .Append("\",\"auction\":\"").Append(auction).Append('"');
            if (bidSystemNS != null) sb.Append(",\"bidSystemNS\":\"").Append(bidSystemNS).Append('"');
            if (bidSystemEW != null) sb.Append(",\"bidSystemEW\":\"").Append(bidSystemEW).Append('"');
            if (conventionsNS != null) sb.Append(",\"conventionsNS\":\"").Append(conventionsNS).Append('"');
            if (conventionsEW != null) sb.Append(",\"conventionsEW\":\"").Append(conventionsEW).Append('"');
            return sb.Append('}').ToString();
        }
    }
}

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
    /// Wire contract for GET /bidding-options, the machine-readable half of the cross-repository
    /// bidding vocabulary.
    ///
    /// The point of this endpoint is that a caller renders what the engine says rather than what
    /// it assumes, so the tests are written to catch the two ways that can fail:
    ///   1. the descriptor advertises an identifier the engine would refuse (a promise the
    ///      engine cannot keep), and
    ///   2. the descriptor claims a refusal the engine does not actually make (a gap invented in
    ///      prose), or omits a gap the engine really has.
    /// Both directions are checked by POSTing every advertised token back to /suggest-bid and
    /// asserting the status the descriptor implied.  A descriptor that drifted from the engine
    /// therefore reddens here, not in production.
    /// </summary>
    [TestClass]
    public class BiddingOptionsApiTests
    {
        // North holds a balanced 16-count and is dealer with an empty auction, so every system has
        // a legal opening to produce.  Same fixture ConventionConfigurationApiTests uses.
        private const string OpeningDeal = "N:KQJ9.AQT.KJ9.T87 - - -";

        // Dealer North opens 1NT and East holds 5-5 in the majors, so East is the seat to act and
        // a convention configured for East/West has something to bite on.
        private const string OvercallDeal = "N:- KQJ98.AQ987.5.43 - -";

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

        [TestMethod]
        public async Task Descriptor_AdvertisesExactlyTheRegistryVocabulary()
        {
            // The descriptor must be a projection of BiddingIdentifiers, not a second hand-kept
            // list.  If a system or convention is added to the registry and not published here, a
            // front end cannot offer it; if it is published here and absent from the registry, the
            // engine will 400 on it.  Both are caught by comparing the two directly.
            var d = await GetDescriptorAsync();

            CollectionAssert.AreEqual(
                BiddingIdentifiers.SelectableSystems.ToList(),
                d.Systems.Select(s => s.Id).ToList(),
                "the published systems are not exactly BiddingIdentifiers.SelectableSystems");

            var expectedConventions = BiddingIdentifiers.Conventions
                .Select(BiddingIdentifiers.CanonicalConvention)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            CollectionAssert.AreEqual(
                expectedConventions,
                d.Conventions.Select(c => c.Id).ToList(),
                "the published conventions are not exactly the registry's distinct canonical conventions");
        }

        [TestMethod]
        public async Task Descriptor_PublishesTheEnginesFundamentalsClaimOnTheServedContract()
        {
            // WHY.  A front end decides which bidding conventions a player may be offered from THIS
            // response.  `support` cannot carry that decision: it is derived from the reported gap
            // list, and a convention that honestly declares two legitimate SCOPE exclusions can never
            // empty that list - so the served contract answered a question nobody had asked and left
            // the one question unanswered.  The consumer's only alternative was a fixture it shipped
            // with, which is not a capability response no matter how many tests agree with it.
            //
            // This asserts the SERVED JSON against the engine, field by field, so the claim cannot be
            // satisfied by a value hard-coded in the response builder.
            var response = await _client.GetAsync("/bidding-options");
            var json = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, json);
            var root = JsonDocument.Parse(json).RootElement;

            Assert.IsTrue(root.GetProperty("schemaVersion").GetInt32() >= 3,
                "conventions[].fundamentals is a field added to this response; the version that can " +
                "express it must be published, or a consumer cannot tell an old service from a claim " +
                "of incompleteness");

            var ids = new[] { BiddingIdentifiers.Cappelletti, BiddingIdentifiers.ModifiedCappelletti };
            foreach (var id in ids)
            {
                var entry = root.GetProperty("conventions").EnumerateArray()
                    .First(c => c.GetProperty("id").GetString() == id);

                Assert.IsTrue(entry.TryGetProperty("fundamentals", out var fundamentals)
                              && fundamentals.ValueKind == JsonValueKind.Object,
                    $"{id}: /bidding-options serves no fundamentals claim, so availability cannot be " +
                    "derived from this response at all");

                // The claim is the engine's, measured again here from the same member.  Agreement is
                // checked element by element rather than on the boolean, so a builder that hard-coded
                // complete:true while the report said otherwise is caught.
                var report = global::BridgeBidding.Cappelletti.FundamentalsReport(id);
                Assert.AreEqual(report.complete, fundamentals.GetProperty("complete").GetBoolean(),
                    $"{id}: served complete disagrees with Cappelletti.FundamentalsReport");
                CollectionAssert.AreEqual(
                    report.modelled.ToList(),
                    fundamentals.GetProperty("modelled").EnumerateArray().Select(m => m.GetString()).ToList(),
                    $"{id}: served modelled list is not the list the replay produced");
                CollectionAssert.AreEqual(
                    report.unmodelled.ToList(),
                    fundamentals.GetProperty("unmodelled").EnumerateArray().Select(u => u.GetString()).ToList(),
                    $"{id}: served unmodelled rows are not the rows the replay could not name");
                CollectionAssert.AreEqual(
                    report.scopeExclusions.ToList(),
                    fundamentals.GetProperty("scopeExclusions").EnumerateArray().Select(s => s.GetString()).ToList(),
                    $"{id}: served scope exclusions are not Cappelletti.ReportedGaps");
                StringAssert.Contains(fundamentals.GetProperty("measuredBy").GetString(),
                    "Cappelletti.FundamentalsReport",
                    $"{id}: the claim must name the engine member that measured it");

                // Internally consistent, because a consumer is entitled to read the arrays rather than
                // trust the flag: complete:true is only ever served with nothing unmodelled.
                if (fundamentals.GetProperty("complete").GetBoolean())
                {
                    Assert.AreEqual(0, fundamentals.GetProperty("unmodelled").GetArrayLength(),
                        $"{id}: complete:true published alongside unmodelled rows");
                    Assert.IsTrue(fundamentals.GetProperty("modelled").GetArrayLength() > 0,
                        $"{id}: complete:true published with an empty modelled list");
                }

                // And it is a SEPARATE fact from support, which must not have been inflated.
                Assert.AreEqual(
                    BiddingIdentifiers.SupportForConvention(id) == BiddingSupport.Full ? "full" : "partial",
                    entry.GetProperty("support").GetString(),
                    $"{id}: support must stay exactly what the gap list yields, independent of fundamentals");
            }

            // Systems carry no per-position claim.  Writing `false` there would state something the
            // engine never said; absence is the honest third value.
            foreach (var system in root.GetProperty("systems").EnumerateArray())
            {
                Assert.IsTrue(!system.TryGetProperty("fundamentals", out var f) || f.ValueKind == JsonValueKind.Null,
                    $"{system.GetProperty("id").GetString()}: a system must not carry a fundamentals claim");
            }
        }

        [TestMethod]
        public async Task EveryAdvertisedSystemIdentifierAndAliasIsAcceptedBySuggestBid()
        {
            // Direction 1: nothing advertised may be refused.  An alias is a promise too, so it is
            // posted exactly like the canonical identifier.
            var d = await GetDescriptorAsync();
            var tokens = d.Systems.SelectMany(s => s.Aliases.Prepend(s.Id)).ToList();
            Assert.IsTrue(tokens.Count >= d.Systems.Count, "no system tokens were advertised");

            foreach (var token in tokens)
            {
                var response = await PostSuggestBidAsync(Body(OpeningDeal, "None", "", bidSystemNS: token));
                var json = await response.Content.ReadAsStringAsync();
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode,
                    $"GET /bidding-options advertises system '{token}' but POST /suggest-bid refused it: {json}");
            }
        }

        [TestMethod]
        public async Task EveryAdvertisedConventionIdentifierAndAliasIsAcceptedBySuggestBid()
        {
            var d = await GetDescriptorAsync();
            var tokens = d.Conventions.SelectMany(c => c.Aliases.Prepend(c.Id)).ToList();
            Assert.IsTrue(tokens.Count >= d.Conventions.Count, "no convention tokens were advertised");

            foreach (var token in tokens)
            {
                var response = await PostSuggestBidAsync(Body(OvercallDeal, "None", "1NT", conventionsEW: token));
                var json = await response.Content.ReadAsStringAsync();
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode,
                    $"GET /bidding-options advertises convention '{token}' but POST /suggest-bid refused it: {json}");
            }
        }

        [TestMethod]
        public async Task EveryRejectedTokenIsActuallyRejectedAsBadRequest()
        {
            // Direction 2: a published refusal must be a real refusal, on both configuration axes.
            var d = await GetDescriptorAsync();
            Assert.IsTrue(d.Rejected.Count > 0, "no rejected tokens were advertised");

            foreach (var (token, reason) in d.Rejected)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(reason),
                    $"rejected token '{token}' was published without a reason a user could act on");

                var asSystem = await PostSuggestBidAsync(Body(OpeningDeal, "None", "", bidSystemNS: token));
                var systemJson = await asSystem.Content.ReadAsStringAsync();
                Assert.AreEqual(HttpStatusCode.BadRequest, asSystem.StatusCode,
                    $"'{token}' is advertised as rejected but was accepted as a bidding system: {systemJson}");
                StringAssert.Contains(systemJson, "Unknown bidding system");

                var asConvention = await PostSuggestBidAsync(Body(OvercallDeal, "None", "1NT", conventionsEW: token));
                Assert.AreEqual(HttpStatusCode.BadRequest, asConvention.StatusCode,
                    $"'{token}' is advertised as rejected but was accepted as a convention");
            }
        }

        [TestMethod]
        public async Task SaycIsAdvertisedAsSelectableWithItsGapsNamed()
        {
            // SAYC is now implemented as its OWN selectable system, not aliased onto the standard
            // structure and not refused.  The descriptor must offer it, and because parts of the
            // auction fall through to the generic competitive ladder it must name those gaps -
            // "partial" without a named gap is treated as a failure, exactly as for Precision.
            var d = await GetDescriptorAsync();

            Assert.IsFalse(d.Rejected.Any(r => r.Token == "SAYC"),
                "SAYC is implemented but still advertised as rejected");

            var sayc = d.Systems.Single(s => s.Id == BiddingIdentifiers.SAYC);
            Assert.IsTrue(sayc.Selectable, "SAYC is implemented and must be selectable");
            Assert.AreEqual("partial", sayc.Support);
            Assert.IsTrue(sayc.Gaps.Count > 0,
                "SAYC is advertised as partial but names no unsupported continuation");
            CollectionAssert.AreEquivalent(BridgeBidding.Sayc.ReportedGaps.ToList(), sayc.Gaps,
                "the published SAYC gap list is not the list the engine reports at bid time");

            // SAYC is its own id, never an alias of the standard structure or of Precision.
            var standard = d.Systems.Single(s => s.Id == BiddingIdentifiers.TwoOverOneGameForce);
            CollectionAssert.DoesNotContain(standard.Aliases.ToList(), "SAYC");
            Assert.AreEqual("full", standard.Support);

            Assert.IsTrue(d.Systems.All(s => s.Selectable),
                "a system was published with selectable:false; a token the engine will not bid belongs " +
                "in rejectedTokens, not in the systems list");
        }

        [TestMethod]
        public async Task PrecisionIsAdvertisedAsPartialWithItsGapsNamed()
        {
            // Precision Club is selectable and really is bid, but large parts of the auction fall
            // through to the generic competitive ladder.  The Live Coach must be able to see that
            // from the wire, so "partial" without any named gap is treated as a failure.
            var d = await GetDescriptorAsync();

            var precision = d.Systems.Single(s => s.Id == BiddingIdentifiers.PrecisionClub);
            Assert.AreEqual("partial", precision.Support);
            Assert.IsTrue(precision.Selectable, "a partially supported system is still bidable and stays selectable");
            Assert.IsTrue(precision.Gaps.Count > 0,
                "Precision is advertised as partial but names no unsupported continuation");
            StringAssert.Contains(string.Join(" | ", precision.Gaps), "slam exploration");
            CollectionAssert.Contains(precision.Aliases.ToList(), BiddingIdentifiers.Precision);

            var standard = d.Systems.Single(s => s.Id == BiddingIdentifiers.TwoOverOneGameForce);
            Assert.AreEqual("full", standard.Support);
            Assert.AreEqual(0, standard.Gaps.Count,
                "the standard structure claims unsupported continuations it does not have");
        }

        [TestMethod]
        public async Task PrecisionGapsOnTheWireAreExactlyTheGapsTheEngineReports()
        {
            // The wire list must be the engine's own list, not a hand-kept copy of it.  Every
            // entry the descriptor publishes has to be a name StrongClub.UnsupportedContinuation
            // can actually attach to a call, and every name the engine can attach has to be
            // published - otherwise a coach UI either invents a gap or hides a real one.
            var d = await GetDescriptorAsync();
            var precision = d.Systems.Single(s => s.Id == BiddingIdentifiers.PrecisionClub);

            CollectionAssert.AreEquivalent(
                BridgeBidding.PrecisionClub.ReportedGaps.ToList(),
                precision.Gaps,
                "the published Precision gap list is not the list the engine reports at bid time");

            // The gaps that were IMPLEMENTED must no longer be advertised.  Naming a gap the
            // engine now bids is the same drift in the other direction: a UI would grey out a
            // position the engine actually answers.
            var joined = string.Join(" | ", precision.Gaps);
            StringAssert.DoesNotMatch(joined,
                new System.Text.RegularExpressions.Regex(
                    @"responses to the limited openings", System.Text.RegularExpressions.RegexOptions.IgnoreCase),
                "responses to the limited openings are implemented but still advertised as a gap");
            Assert.IsFalse(precision.Gaps.Any(g => g.Contains("1D, 1H, 1S") || g.Contains("(1D, 1H, 1S")),
                "the old combined limited-opening gap entry survived");
        }

        [TestMethod]
        public async Task CappellettiVariantsAdvertiseMutualIncompatibilityAndTheHamiltonAlias()
        {
            var d = await GetDescriptorAsync();

            var cappelletti = d.Conventions.Single(c => c.Id == BiddingIdentifiers.Cappelletti);
            var modified = d.Conventions.Single(c => c.Id == BiddingIdentifiers.ModifiedCappelletti);

            CollectionAssert.AreEqual(new List<string> { BiddingIdentifiers.ModifiedCappelletti },
                cappelletti.IncompatibleWith,
                "the incompatibility published for Cappelletti is not what ConventionSet.Parse enforces");
            CollectionAssert.AreEqual(new List<string> { BiddingIdentifiers.Cappelletti },
                modified.IncompatibleWith,
                "the incompatibility must be symmetric or a UI can offer a combination the engine rejects");

            CollectionAssert.Contains(cappelletti.Aliases.ToList(), BiddingIdentifiers.Hamilton);
            CollectionAssert.DoesNotContain(d.Conventions.Select(c => c.Id).ToList(), BiddingIdentifiers.Hamilton,
                "an alias was published as a convention of its own, which would double-count the agreement");

            // Both variants are partial and must name what they do not cover.
            Assert.AreEqual("partial", cappelletti.Support);
            Assert.AreEqual("partial", modified.Support);
            Assert.IsTrue(cappelletti.Gaps.Count > 0 && modified.Gaps.Count > 0,
                "a Cappelletti variant is advertised as partial but names no unsupported continuation");
        }

        [TestMethod]
        public async Task ExplanationsAdvertiseOnlyWhatTheEngineActuallyProduces()
        {
            // POST /suggest-bid answers with {"bid":"..."} only.  Claiming explanations on the wire
            // would let a coach UI render text it never received; claiming a language that does not
            // exist in the engine would let it render Greek it cannot source.
            var d = await GetDescriptorAsync();

            CollectionAssert.AreEqual(new List<string> { "en" }, d.Languages);
            Assert.IsFalse(d.OnSuggestBidResponse,
                "explanations were advertised on the /suggest-bid response, which returns only 'bid'");
        }

        [TestMethod]
        public async Task BiddingOptions_RejectsUnknownVerb()
        {
            var response = await _client.PostAsync("/bidding-options",
                new StringContent("{}", Encoding.UTF8, "application/json"));
            Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        }

        // ── helpers ──────────────────────────────────────────────────────────────────────

        private sealed class Entry
        {
            public string Id { get; set; } = "";
            public List<string> Aliases { get; } = new();
            public bool Selectable { get; set; }
            public string Support { get; set; } = "";
            public List<string> Gaps { get; } = new();
            public List<string> IncompatibleWith { get; } = new();
        }

        private sealed class Descriptor
        {
            public List<Entry> Systems { get; } = new();
            public List<Entry> Conventions { get; } = new();
            public List<(string Token, string Reason)> Rejected { get; } = new();
            public List<string> Languages { get; } = new();
            public bool OnSuggestBidResponse { get; set; }
        }

        private static async Task<Descriptor> GetDescriptorAsync()
        {
            var response = await _client.GetAsync("/bidding-options");
            var json = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, json);

            var root = JsonDocument.Parse(json).RootElement;
            var d = new Descriptor();

            foreach (var s in root.GetProperty("systems").EnumerateArray()) d.Systems.Add(ReadEntry(s));
            foreach (var c in root.GetProperty("conventions").EnumerateArray()) d.Conventions.Add(ReadEntry(c));
            foreach (var r in root.GetProperty("rejectedTokens").EnumerateArray())
                d.Rejected.Add((r.GetProperty("token").GetString()!, r.GetProperty("reason").GetString()!));

            var explanations = root.GetProperty("explanations");
            foreach (var l in explanations.GetProperty("languages").EnumerateArray())
                d.Languages.Add(l.GetString()!);
            d.OnSuggestBidResponse = explanations.GetProperty("onSuggestBidResponse").GetBoolean();

            return d;
        }

        private static Entry ReadEntry(JsonElement element)
        {
            var entry = new Entry
            {
                Id = element.GetProperty("id").GetString()!,
                Selectable = element.GetProperty("selectable").GetBoolean(),
                Support = element.GetProperty("support").GetString()!,
            };
            foreach (var a in element.GetProperty("aliases").EnumerateArray()) entry.Aliases.Add(a.GetString()!);
            foreach (var g in element.GetProperty("unsupportedContinuations").EnumerateArray()) entry.Gaps.Add(g.GetString()!);
            if (element.TryGetProperty("incompatibleWith", out var incompatible))
                foreach (var i in incompatible.EnumerateArray()) entry.IncompatibleWith.Add(i.GetString()!);
            return entry;
        }

        private static Task<HttpResponseMessage> PostSuggestBidAsync(string body) =>
            _client.PostAsync("/suggest-bid", new StringContent(body, Encoding.UTF8, "application/json"));

        private static string Body(string deal, string vulnerable, string auction,
                                   string? bidSystemNS = null, string? conventionsEW = null)
        {
            var sb = new StringBuilder("{\"deal\":\"").Append(deal)
                .Append("\",\"vulnerable\":\"").Append(vulnerable)
                .Append("\",\"auction\":\"").Append(auction).Append('"');
            if (bidSystemNS != null) sb.Append(",\"bidSystemNS\":\"").Append(bidSystemNS).Append('"');
            if (conventionsEW != null) sb.Append(",\"conventionsEW\":\"").Append(conventionsEW).Append('"');
            return sb.Append('}').ToString();
        }
    }
}

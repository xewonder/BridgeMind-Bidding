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
    /// Wire contract for configuring a bidding system and conventions through POST
    /// /suggest-bid.  Expected bids are taken from the library call itself wherever the test
    /// is about transparency, and pinned literally wherever the test is about the HTTP layer
    /// refusing or accepting a configuration.
    /// </summary>
    [TestClass]
    public class ConventionConfigurationApiTests
    {
        // East holds 5-5 in the majors: Cappelletti describes it with 2D, the natural ladder
        // with 2S.  Dealer North, so North opens 1NT and East is the overcaller.
        private const string MajorsDeal = "N:- KQJ98.AQ987.5.43 - -";

        // North holds a balanced 16-count: Precision opens the artificial 1C, Standard
        // American opens 1NT.  Dealer North, empty auction.
        private const string BalancedDeal = "N:KQJ9.AQT.KJ9.T87 - - -";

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
        public async Task OmittedConventionsMatchAnExplicitEmptyConfiguration()
        {
            // Backwards compatibility: a request body written before conventions existed must
            // produce exactly the bid it produced then, and must equal one that asks for none.
            var omitted = await ReadBidAsync(await PostAsync(
                Body(MajorsDeal, "None", "1NT")));
            var explicitNone = await ReadBidAsync(await PostAsync(
                Body(MajorsDeal, "None", "1NT", conventionsEW: "")));

            Assert.AreEqual(omitted, explicitNone);
            Assert.AreEqual("2S", omitted, "the natural overcall changed without any convention configured");
            Assert.AreEqual(BridgeBidder.SuggestBid(MajorsDeal, "None", "1NT"), omitted,
                "the HTTP layer is not transparent to the library");
        }

        [TestMethod]
        [DataRow("Cappelletti", "2D", DisplayName = "standard Cappelletti shows both majors with 2D")]
        [DataRow("Hamilton", "2D", DisplayName = "Hamilton is accepted as an alias")]
        [DataRow("ModifiedCappelletti", "2C", DisplayName = "the modified variant shows both majors with 2C")]
        public async Task ConventionChangesTheBidForTheConfiguredPartnershipOnly(string conventions, string expected)
        {
            var bid = await ReadBidAsync(await PostAsync(
                Body(MajorsDeal, "None", "1NT", conventionsEW: conventions)));
            Assert.AreEqual(expected, bid);

            // The same convention configured for the OTHER partnership must not change what
            // East bids: North/South are the ones who opened 1NT and are not defending it.
            var otherPair = await ReadBidAsync(await PostAsync(
                Body(MajorsDeal, "None", "1NT", conventionsNS: conventions)));
            Assert.AreEqual("2S", otherPair,
                $"configuring {conventions} for North/South changed East's bid");
        }

        [TestMethod]
        public async Task BothCappellettiVariantsTogetherAreRejectedAsBadRequest()
        {
            // The two variants assign different meanings to the same calls, so the server must
            // refuse the combination rather than pick one and quietly ignore the other.
            var response = await PostAsync(
                Body(MajorsDeal, "None", "1NT", conventionsEW: "Cappelletti,ModifiedCappelletti"));
            var json = await response.Content.ReadAsStringAsync();

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, json);
            var error = JsonDocument.Parse(json).RootElement.GetProperty("error").GetString()!;
            StringAssert.Contains(error, "incompatible");
            StringAssert.Contains(error, "Cappelletti");
            StringAssert.Contains(error, "ModifiedCappelletti");
            AssertNoInternalLeak(json);
        }

        [TestMethod]
        [DataRow("Bogus", DisplayName = "invented convention")]
        [DataRow("Stayman", DisplayName = "a real convention that is not a configurable option here")]
        [DataRow("PrecisionClub", DisplayName = "a system identifier sent as a convention")]
        public async Task UnknownConventionIsRejectedAsBadRequest(string conventions)
        {
            var response = await PostAsync(Body(MajorsDeal, "None", "1NT", conventionsEW: conventions));
            var json = await response.Content.ReadAsStringAsync();

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, json);
            var error = JsonDocument.Parse(json).RootElement.GetProperty("error").GetString()!;
            StringAssert.Contains(error, "Unknown convention");
            Assert.AreNotEqual("Internal server error.", error,
                "an unknown convention degraded into a 500");
            AssertNoInternalLeak(json);
        }

        [TestMethod]
        public async Task PrecisionIsSelectableAsABiddingSystem()
        {
            var precision = await ReadBidAsync(await PostAsync(
                Body(BalancedDeal, "None", "", bidSystemNS: "PrecisionClub")));
            var standard = await ReadBidAsync(await PostAsync(
                Body(BalancedDeal, "None", "", bidSystemNS: "TwoOverOneGameForce")));

            Assert.AreEqual("1C", precision, "Precision did not open the strong artificial club");
            Assert.AreEqual("1NT", standard, "Standard American did not open 1NT");
            Assert.AreNotEqual(precision, standard,
                "the system field made no difference, so this endpoint does not honour it");
        }

        [TestMethod]
        [DataRow("Precision", DisplayName = "the short alias")]
        [DataRow("precisionclub", DisplayName = "case-insensitive")]
        public async Task PrecisionAliasesAreAccepted(string system)
        {
            var bid = await ReadBidAsync(await PostAsync(
                Body(BalancedDeal, "None", "", bidSystemNS: system)));
            Assert.AreEqual("1C", bid);
        }

        [TestMethod]
        public async Task SystemAndConventionComposeOverTheHttpLayer()
        {
            // A Precision pair defending the opponents' 1NT still gets Cappelletti: the two
            // configuration axes are independent, and the endpoint must not conflate them.
            var bid = await ReadBidAsync(await PostAsync(
                Body(MajorsDeal, "None", "1NT", bidSystemEW: "PrecisionClub", conventionsEW: "Cappelletti")));
            Assert.AreEqual("2D", bid);
        }

        [TestMethod]
        [DataRow("{\"deal\":\"" + MajorsDeal + "\",\"vulnerable\":\"None\",\"auction\":\"1NT\",\"conventionsEW\":\"Cappelletti\"}")]
        [DataRow("{\"deal\":\"" + MajorsDeal + "\",\"vulnerable\":\"None\",\"auction\":\"1NT\",\"conventionsEW\":null}")]
        public async Task ConventionFieldAcceptsStringOrNull(string body)
        {
            var response = await PostAsync(body);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        private static void AssertNoInternalLeak(string json)
        {
            Assert.IsFalse(json.Contains("at BridgeBidding"), json);
            Assert.IsFalse(json.Contains("Exception"), json);
            Assert.IsFalse(json.Contains(".cs"), json);
        }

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

        private static async Task<string> ReadBidAsync(HttpResponseMessage response)
        {
            var json = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, json);
            return JsonDocument.Parse(json).RootElement.GetProperty("bid").GetString()!;
        }

        private static Task<HttpResponseMessage> PostAsync(string body) =>
            _client.PostAsync("/suggest-bid", new StringContent(body, Encoding.UTF8, "application/json"));
    }
}

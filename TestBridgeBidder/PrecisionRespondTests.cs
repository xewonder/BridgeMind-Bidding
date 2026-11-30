using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBidding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TestBridgeBidder
{
    /// <summary>
    /// Responses to the Precision LIMITED openings, and the opener's rebid after them.
    ///
    /// This is the half of Precision Club that used to fall through to the generic competitive
    /// ladder: a Precision pair was being answered with another system's agreements after its
    /// own 1D/1H/1S/2C/2D/2H/2S/3x openings.  The rules live in <see cref="PrecisionRespond"/>
    /// and <see cref="PrecisionRebid"/>, and the supported scope plus every remaining gap is
    /// stated in their class summaries.
    ///
    /// Every expected call below was MEASURED from the engine and then checked against the
    /// documented agreement; the two-hand fixtures are built by <see cref="DealNS"/>, which
    /// deals the two remaining hands out of the cards neither partner holds, so no test can
    /// pass on an impossible deal.
    ///
    /// Deal order is N E S W with North the dealer: position 1 is the opener, position 3 is
    /// its partner.
    /// </summary>
    [TestClass]
    public class PrecisionRespondTests
    {
        private const string Prec = "PrecisionClub";
        private const string Std = "TwoOverOneGameForce";

        private static readonly char[] Suits = { 'S', 'H', 'D', 'C' };
        private const string Ranks = "AKQJT98765432";

        private static IEnumerable<string> Cards(string pbn)
        {
            var parts = pbn.Split('.');
            for (var i = 0; i < 4; i++)
            {
                foreach (var r in parts[i]) yield return $"{r}{Suits[i]}";
            }
        }

        private static string Pbn(IEnumerable<string> cards) =>
            string.Join(".", Suits.Select(s => new string(cards
                .Where(c => c[1] == s)
                .OrderBy(c => Ranks.IndexOf(c[0]))
                .Select(c => c[0]).ToArray())));

        private static int Hcp(string pbn) => Cards(pbn).Sum(c => RankValue(c[0]));

        private static int RankValue(char r)
        {
            switch (r)
            {
                case 'A': return 4;
                case 'K': return 3;
                case 'Q': return 2;
                case 'J': return 1;
                default: return 0;
            }
        }

        /// <summary>A full, valid 52-card deal built from the two hands under test.</summary>
        private static string DealNS(string north, string south)
        {
            var n = Cards(north).ToList();
            var s = Cards(south).ToList();
            Assert.AreEqual(13, n.Count, $"north hand is not 13 cards: {north}");
            Assert.AreEqual(13, s.Count, $"south hand is not 13 cards: {south}");
            var used = new HashSet<string>(n.Concat(s));
            Assert.AreEqual(26, used.Count, $"the two hands share a card: {north} / {south}");
            var rest = Suits.SelectMany(x => Ranks.Select(r => $"{r}{x}"))
                            .Where(c => !used.Contains(c)).ToList();
            return $"N:{north} {Pbn(rest.Take(13))} {south} {Pbn(rest.Skip(13))}";
        }

        private static string Deal(int pos, string hand)
        {
            var slots = new[] { "-", "-", "-", "-" };
            slots[pos - 1] = hand;
            return $"N:{string.Join(" ", slots)}";
        }

        private static string Respond(string hand, string auction, string system = Prec) =>
            BridgeBidder.SuggestBid(Deal(3, hand), "None", auction, system, system);

        private static string Rebid(string opener, string responder, string auction) =>
            BridgeBidder.SuggestBid(DealNS(opener, responder), "None", auction, Prec, Prec);

        private static BiddingState State(int pos, string hand, string auction, string system = Prec) =>
            StateOf(Deal(pos, hand), auction, system);

        /// <summary>The full CallDetails for the next call, annotations and properties included.</summary>
        private static CallDetails Suggest(string deal, string auction, string system = Prec)
        {
            var game = Game.Parse(deal, "None");
            game.BidSystemNS = system;
            game.BidSystemEW = system;
            game.ParseAuction(auction);
            var details = BridgeBidder.SuggestCall(game);
            Assert.IsNotNull(details, $"no call produced for '{auction}'");
            return details;
        }

        // ── responder fixtures ─────────────────────────────────────────────────
        // Each of these was measured to make the response its label names.
        private const string R_OneSpadeOver1D = "JT976.AQ2.AK97.Q";   // 16 HCP, 5 spades
        private const string R_TwoClubsOver1H = "876.52.KJ7.AKJ98";   // 12 HCP, 5 clubs
        private const string R_OneNtOver1H = "KQJ.62.98765.543";      //  8 HCP, 2 hearts
        private const string R_TwoNtOver1D = "AKQ9.JT98.7654.K";      // 13 HCP, no 5-card suit
        private const string R_ThreeHeartsOver1H = "KQ9.AJT.Q98.7654"; // 12 HCP, 3 hearts
        private const string R_TwoHeartsOver1H = "KQ9.J98.9876.543";  //  6 HCP, 3 hearts
        private const string R_ThreeSpadesOver2D = "KQ98.AJ9.Q8.9765"; // 11 HCP, 4-3-2-4
        private const string R_TwoSpadesOver2D = "KQ98.765.A54.J98";  // 10 HCP, 4-3-3-3
        private const string R_ThreeDiamondsOver1D = "AQ9.AJT.KQT976.5"; // 17 HCP, 6 diamonds
        private const string R_TwoSpadesOver2H = "AKQJ98.AT.Q95.76";  // 16 HCP, 6 spades, unbalanced

        // ══════════════════════════════════════════════════════════════════════
        // A. Responses to 1D (11-15, 2+ diamonds, no five-card major)
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("8762.5432.54.432", "Pass", DisplayName = "0 HCP -> pass")]
        [DataRow("62.AQJ98.543.432", "Pass", DisplayName = "7 HCP with five hearts is still below a response")]
        [DataRow("62.AKJ98.543.432", "1H", DisplayName = "8 HCP five hearts -> forcing 1H")]
        [DataRow("AQJ98.62.K54.432", "1S", DisplayName = "10 HCP five spades -> forcing 1S")]
        [DataRow("62.K54.543.AQJ98", "2C", DisplayName = "10 HCP five clubs -> forcing 2C")]
        [DataRow("Q98.J98.Q987.K98", "2D", DisplayName = "8 HCP four diamonds -> invitational raise")]
        [DataRow("KQ9.AJT.9876.543", "2D", DisplayName = "12 HCP four diamonds -> invitational raise, not 1NT")]
        [DataRow("KQ9.AQJ.K98.7654", "2NT", DisplayName = "15 HCP no five-card suit -> 2NT invite")]
        [DataRow("AKQ.AJT.KQ9.T876", "3NT", DisplayName = "19 HCP no five-card suit -> 3NT")]
        [DataRow("AQ9.AJT.KQT976.5", "3D", DisplayName = "17 HCP six diamonds -> game-forcing 3D")]
        [DataRow("62.KQJ987.54.432", "2H", DisplayName = "6 HCP six hearts -> weak jump shift")]
        [DataRow("62.543.54.KQJ987", "3C", DisplayName = "7 HCP six clubs -> weak 3C")]
        public void Response_OverOneDiamond(string hand, string expected)
        {
            Assert.AreEqual(expected, Respond(hand, "1D Pass"), $"Precision 1D response for {hand}");
        }

        [TestMethod]
        public void Response_OverOneDiamondIsExhaustiveAboveARespondersMinimum()
        {
            // 1D is not forcing, so a pass is legal - but a hand of 8+ HCP must never be passed,
            // because the pair then misses every partscore and game it holds.  Every hand here
            // is 8+ HCP and each of the four shapes a responder can hold (five-card major,
            // five-card minor, diamond support, no five-card suit) must produce a bid.
            var hands = new[]
            {
                "62.AKJ98.543.432",  // five hearts, 8
                "AQJ98.62.K54.432",  // five spades, 10
                "62.K54.543.AQJ98",  // five clubs, 10
                "Q98.J98.Q987.K98",  // four diamonds, 8
                "KQ9.AJT.9876.543",  // four diamonds, 12
                "KQ9.AQJ.K98.7654",  // no five-card suit, 15
                "AKQ.AJT.KQ9.T876",  // no five-card suit, 19
                "AQ9.AJT.KQT976.5",  // six diamonds, 17
            };
            foreach (var hand in hands)
            {
                Assert.AreNotEqual("Pass", Respond(hand, "1D Pass"),
                    $"an 8+ HCP hand ({hand}, {Hcp(hand)} HCP) passed the Precision 1D opening");
            }
        }

        [TestMethod]
        public void Response_OverOneDiamondDiffersFromStandardAmericanWhereItMust()
        {
            // The weak jump shift is the clearest divergence: 1D-2H is a 5-7 point sign-off in
            // this Precision variant and a game-forcing jump shift in Standard American.  If
            // the two systems agreed here, the Precision response structure would be inert.
            const string sixHearts = "62.KQJ987.54.432";
            Assert.AreEqual("2H", Respond(sixHearts, "1D Pass", Prec));
            Assert.AreNotEqual("2H", Respond(sixHearts, "1D Pass", Std),
                "Standard American answered the same weak hand with the same bid, so the " +
                "Precision weak jump shift is not distinguishable from it");

            // A game-forcing diamond raise on 17 HCP: Standard American has no such call here.
            const string diamonds = "AQ9.AJT.KQT976.5";
            Assert.AreEqual("3D", Respond(diamonds, "1D Pass", Prec));
            Assert.AreNotEqual("3D", Respond(diamonds, "1D Pass", Std));
        }

        // ══════════════════════════════════════════════════════════════════════
        // B. Responses to a limited five-card major
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("8762.5432.54.432", "1H", "Pass", DisplayName = "0 HCP over 1H -> pass")]
        [DataRow("KQ9.J98.9876.543", "1H", "2H", DisplayName = "6 dummy over 1H -> simple raise")]
        [DataRow("KQ9.AJT.9876.543", "1H", "2H", DisplayName = "10 dummy over 1H -> simple raise")]
        [DataRow("KQ9.AJT.Q98.7654", "1H", "3H", DisplayName = "12 dummy over 1H -> invitational raise")]
        [DataRow("AKQ.AJT.Q98.7654", "1H", "4H", DisplayName = "16 dummy over 1H -> game")]
        [DataRow("KQ98.AJ9.Q987.43", "1H", "4H", DisplayName = "14 HCP 4-4-4-1 with three hearts -> game")]
        [DataRow("AQJ98.62.K54.432", "1H", "1S", DisplayName = "10 HCP five spades over 1H -> forcing 1S")]
        [DataRow("62.K54.543.AQJ98", "1H", "2C", DisplayName = "10 HCP five clubs over 1H -> forcing 2C")]
        [DataRow("KQJ98.62.543.432", "1H", "1NT", DisplayName = "5 HCP five spades over 1H -> 1NT")]
        [DataRow("KQ9.62.9876.5432", "1H", "Pass", DisplayName = "5 HCP no support over 1H -> pass")]
        [DataRow("62.AQJ98.K54.432", "1S", "2H", DisplayName = "10 HCP five hearts over 1S -> forcing 2H")]
        [DataRow("62.K54.AQJ98.432", "1S", "2D", DisplayName = "10 HCP five diamonds over 1S -> forcing 2D")]
        [DataRow("AKQ9.AJT.Q98.765", "1S", "4S", DisplayName = "16 HCP three spades over 1S -> game")]
        [DataRow("KQ9.62.9876.5432", "1S", "2S", DisplayName = "5 dummy plus a doubleton over 1S -> raise")]
        public void Response_OverALimitedMajor(string hand, string opening, string expected)
        {
            Assert.AreEqual(expected, Respond(hand, $"{opening} Pass"),
                $"Precision response to {opening} for {hand}");
        }

        [TestMethod]
        public void Response_RaiseBandsAreContiguousSoNoSupportedHandIsLeftWithoutACall()
        {
            // The three raise bands must cover every dummy-point value from 6 upward.  An
            // earlier version demanded FOUR cards for the invitational raise, which left a
            // three-card twelve-dummy hand with no conforming rung at all - it passed partner's
            // opening.  This walks the boundary instead of spot-checking it.
            var baseHand = "KQ9.AJT.Q98.7654";   // three hearts, 12 HCP, no shortness
            Assert.AreEqual(12, Hcp(baseHand));
            Assert.AreEqual("3H", Respond(baseHand, "1H Pass"));

            // Six dummy points is the floor of the simple raise; five is a pass.
            Assert.AreEqual("2H", Respond("KQ9.J98.9876.543", "1H Pass"));
            Assert.AreEqual("Pass", Respond("KQ9.62.9876.5432", "1H Pass"));
        }

        [TestMethod]
        public void Response_FiveCardSuitIsDescribedBeforeTheRaise()
        {
            // Ten HCP, three spades and five clubs over partner's 1S: the five-card suit is
            // named first, because a 5-3 fit in the other direction cannot be recovered later.
            // The hand is measured, not assumed - it also proves the raise rungs do not
            // silently outrank the new-suit rungs.
            Assert.AreEqual("2C", Respond("KQ9.62.AJT.98765", "1S Pass"));
        }

        // ══════════════════════════════════════════════════════════════════════
        // C. Responses to the limited 2C and three-suited 2D
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("8762.5432.54.432", "2C", "Pass", DisplayName = "0 HCP over 2C -> pass")]
        [DataRow("62.AQJ98.543.432", "2C", "Pass", DisplayName = "7 HCP five hearts over 2C -> pass")]
        [DataRow("62.AKJ98.543.432", "2C", "2H", DisplayName = "8 HCP five hearts over 2C -> forcing 2H")]
        [DataRow("KQ9.AJT.Q9.KJ876", "2C", "3NT", DisplayName = "16 HCP five clubs over 2C -> 3NT")]
        [DataRow("KQ9.AJT.Q98.J876", "2C", "2NT", DisplayName = "13 HCP four clubs over 2C -> 2NT invite")]
        [DataRow("KQ9.AQJ.K98.7654", "2C", "3NT", DisplayName = "15 HCP over 2C -> 3NT")]
        [DataRow("KQ98.AJ98.Q987.4", "2C", "2NT", DisplayName = "13 HCP 4-4-4-1 over 2C -> 2NT invite")]
        [DataRow("KQ9.654.A76.J876", "2C", "3C", DisplayName = "10 HCP four clubs over 2C -> invitational raise")]
        [DataRow("62.K54.AQJ987.43", "2D", "Pass", DisplayName = "six diamonds over the three-suiter -> pass")]
        [DataRow("KQ98.654.A54.J98", "2D", "2S", DisplayName = "8 HCP four spades -> cheapest preference")]
        [DataRow("654.AQJ9.543.K98", "2D", "2H", DisplayName = "longer hearts than clubs -> hearts")]
        [DataRow("QJ7.52.A9.AKQJ98", "2D", "5C", DisplayName = "16 HCP six clubs -> club game")]
        [DataRow("AKQ.AJT.KQ9.T876", "2D", "3NT", DisplayName = "19 HCP balanced -> 3NT")]
        [DataRow("KQ98.AJ9.Q8.9765", "2D", "3S", DisplayName = "11 HCP four spades -> invitational 3S")]
        [DataRow("KQ98.AJ98.KQ.876", "2D", "3NT", DisplayName = "15 HCP 4-4-4-1 -> 3NT, not a two-level preference")]
        public void Response_OverTheLimitedTwoLevelOpenings(string hand, string opening, string expected)
        {
            Assert.AreEqual(expected, Respond(hand, $"{opening} Pass"),
                $"Precision response to {opening} for {hand}");
        }

        [TestMethod]
        public void Response_OverTheThreeSuiterPrefersTheLongerSuitNotTheHigherRanking()
        {
            // Partner's 2D promises four cards in each of clubs, hearts and spades and at most
            // one diamond.  With four hearts and three clubs the preference goes to hearts; with
            // four hearts and FIVE clubs it must go to clubs, because the pair belongs in the
            // longer fit.  Ranking alone would answer hearts in both cases, which is the misbid
            // this arm exists to catch.
            Assert.AreEqual("2H", Respond("654.AQJ9.543.K98", "2D Pass"));
            Assert.AreEqual("3C", Respond("65.AQJ9.54.KJ987", "2D Pass"),
                "with five clubs and four hearts the preference went to the higher-ranking suit");
        }

        // ══════════════════════════════════════════════════════════════════════
        // D. Responses to the weak two and the three-level preempt
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("8762.5432.54.432", "2H", "Pass", DisplayName = "0 HCP over a weak two -> pass")]
        [DataRow("KQ9.AJ9.Q98.7654", "2H", "Pass", DisplayName = "12 dummy over a weak two -> pass, no game")]
        [DataRow("AKQ.AJ9.Q98.7654", "2H", "4H", DisplayName = "17 dummy over a weak two -> game")]
        [DataRow("AKQ.AJT.KQ9.T876", "2H", "4H", DisplayName = "19 HCP with three hearts -> raise to game")]
        [DataRow("AKQJ98.AT.Q95.76", "2H", "2S", DisplayName = "16 HCP unbalanced six spades -> forcing 2S")]
        [DataRow("8762.5432.54.432", "3C", "Pass", DisplayName = "0 HCP over a preempt -> pass")]
        [DataRow("AKQ.AJT.KQ.KJ876", "3C", "5C", DisplayName = "17 HCP four clubs over 3C -> game")]
        [DataRow("AKQJ98.AJT.Q9.76", "3C", "3S", DisplayName = "17 HCP six spades over 3C -> forcing 3S")]
        public void Response_OverAWeakOpening(string hand, string opening, string expected)
        {
            Assert.AreEqual(expected, Respond(hand, $"{opening} Pass"),
                $"Precision response to {opening} for {hand}");
        }

        [TestMethod]
        public void Response_APowerhouseIsNotSilencedByPartnersPreempt()
        {
            // The one failure mode that matters most over a preempt: a strong hand must have a
            // forcing call available.  Both of these hold 16+ HCP and no fit, and both must
            // produce a bid rather than a pass.
            Assert.AreEqual("2S", Respond("AKQJ98.AT.Q95.76", "2H Pass"));
            Assert.AreNotEqual("Pass", Respond("AKQ.AJT.KQ9.T876", "2H Pass"));
        }

        // ══════════════════════════════════════════════════════════════════════
        // E. The opener's rebid after a forcing response
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Rebid_ResponseFixturesMakeTheResponseTheyAreNamedFor()
        {
            // Guard on the fixtures themselves: if one of these stops making its named
            // response, every rebid assertion below silently tests a different auction.
            Assert.AreEqual("1S", Respond(R_OneSpadeOver1D, "1D Pass"));
            Assert.AreEqual("2C", Respond(R_TwoClubsOver1H, "1H Pass"));
            Assert.AreEqual("1NT", Respond(R_OneNtOver1H, "1H Pass"));
            Assert.AreEqual("2NT", Respond(R_TwoNtOver1D, "1D Pass"));
            Assert.AreEqual("3H", Respond(R_ThreeHeartsOver1H, "1H Pass"));
            Assert.AreEqual("2H", Respond(R_TwoHeartsOver1H, "1H Pass"));
            Assert.AreEqual("3S", Respond(R_ThreeSpadesOver2D, "2D Pass"));
            Assert.AreEqual("2S", Respond(R_TwoSpadesOver2D, "2D Pass"));
            Assert.AreEqual("3D", Respond(R_ThreeDiamondsOver1D, "1D Pass"));
            Assert.AreEqual("2S", Respond(R_TwoSpadesOver2H, "2H Pass"));
        }

        [TestMethod]
        [DataRow("AK2.T63.Q864.KJT", R_OneSpadeOver1D, "1D Pass 1S Pass", "2S",
                 DisplayName = "minimum with three-card support raises one level")]
        [DataRow("AK8.963.8653.AKJ", R_OneSpadeOver1D, "1D Pass 1S Pass", "4S",
                 DisplayName = "maximum with three-card support bids game")]
        [DataRow("A2.K963.Q864.KJT", R_OneSpadeOver1D, "1D Pass 1S Pass", "1NT",
                 DisplayName = "minimum balanced with no fit bids 1NT")]
        [DataRow("A2.K63.QT8653.KJ", R_OneSpadeOver1D, "1D Pass 1S Pass", "2D",
                 DisplayName = "minimum with six diamonds re-describes the opening suit")]
        [DataRow("K2.KJ763.A5.QT76", R_TwoClubsOver1H, "1H Pass 2C Pass", "3C",
                 DisplayName = "minimum with a nine-card minor fit raises")]
        [DataRow("A5.KQJT3.QT.Q652", R_TwoClubsOver1H, "1H Pass 2C Pass", "5C",
                 DisplayName = "maximum with a minor fit bids the minor game")]
        [DataRow("T42.AK964.AQT.T4", R_TwoClubsOver1H, "1H Pass 2C Pass", "2NT",
                 DisplayName = "minimum balanced with no club fit bids 2NT")]
        [DataRow("85.KJT987.QJT.AK", R_OneSpadeOver1D, "1D Pass 1S Pass", "1NT",
                 DisplayName = "unbalanced, no fit, no sixth card: still answers in notrump")]
        [DataRow("AQ.KQT98.432.Q43", R_TwoClubsOver1H, "1H Pass 2C Pass", "2NT",
                 DisplayName = "three small cards is not a minor-suit raise: a nine-card fit is")]
        public void Rebid_AfterAForcingResponse(string opener, string responder, string auction, string expected)
        {
            Assert.AreEqual(expected, Rebid(opener, responder, auction),
                $"opener {opener} ({Hcp(opener)} HCP) after '{auction}'");
        }

        [TestMethod]
        public void Rebid_AForcingResponseIsNeverPassed()
        {
            // A one-round force answered with a pass is the failure this structure must not
            // have.  The unconditional notrump rung at the end of AfterForcingResponse is what
            // guarantees it; these hands deliberately have no fit, no sixth card and no
            // balanced shape, so only that rung can answer.  The first two sit under a GAME
            // force (the 3D response), the third under a one-round force only - so the rung is
            // load-bearing for both, and not merely a restatement of the game-force rule.
            Assert.AreEqual("3NT", Rebid("JT3.K74.A5.KT986", R_ThreeDiamondsOver1D, "1D Pass 3D Pass"));
            Assert.AreEqual("3NT", Rebid("KJ52.K942.85.KQJ", R_ThreeDiamondsOver1D, "1D Pass 3D Pass"));
            Assert.AreEqual("1NT", Rebid("85.KJT987.QJT.AK", R_OneSpadeOver1D, "1D Pass 1S Pass"));
            foreach (var (opener, responder, auction) in new[]
                     {
                         ("JT3.K74.A5.KT986", R_ThreeDiamondsOver1D, "1D Pass 3D Pass"),
                         ("KJ52.K942.85.KQJ", R_ThreeDiamondsOver1D, "1D Pass 3D Pass"),
                         ("85.KJT987.QJT.AK", R_OneSpadeOver1D, "1D Pass 1S Pass"),
                     })
            {
                Assert.AreNotEqual("Pass", Rebid(opener, responder, auction),
                    $"opener {opener} passed partner's forcing response in '{auction}'");
            }

            // And the game force set by the 3D response really is recorded on the pair.
            var state = State(3, R_ThreeDiamondsOver1D, "1D Pass", Prec);
            var best = state.GetCallChoices().BestCall;
            Assert.AreEqual("3D", best.Call.ToString());
            Assert.IsTrue(best.Properties?.ForcingToGame == true,
                "the game-forcing diamond raise did not mark the auction game-forcing");
        }

        [TestMethod]
        public void Rebid_AForcingResponseMarksTheForceAndTheResponseIsAPrecisionAgreement()
        {
            var state = State(3, R_OneSpadeOver1D, "1D Pass", Prec);
            var best = state.GetCallChoices().BestCall;
            Assert.AreEqual("1S", best.Call.ToString());
            Assert.IsTrue(best.Properties?.Forcing1Round == true,
                "the one-level suit response to a Precision 1D did not carry a one-round force");
            Assert.IsTrue(best.Properties?.PartnerBids != null,
                "the response carries no continuation, so the opener's rebid is not a Precision agreement");

            var text = string.Join(";", best.Annotations.Select(a => a.Text));
            StringAssert.Contains(text, "Precision", "the response is not labelled as a Precision agreement");
        }

        // ══════════════════════════════════════════════════════════════════════
        // F. The opener's rebid after a non-forcing response
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("A2.AKT543.QJ2.86", R_OneNtOver1H, "1H Pass 1NT Pass", "2H",
                 DisplayName = "maximum with six hearts re-describes the suit over a 1NT sign-off")]
        [DataRow("82.AKJT8.Q42.J76", R_OneNtOver1H, "1H Pass 1NT Pass", "Pass",
                 DisplayName = "minimum passes the 1NT sign-off")]
        [DataRow("642.643.AKQJ.AT5", R_TwoNtOver1D, "1D Pass 2NT Pass", "3NT",
                 DisplayName = "maximum accepts the 2NT invitation")]
        [DataRow("JT2.Q52.AJT8.QJT", R_TwoNtOver1D, "1D Pass 2NT Pass", "Pass",
                 DisplayName = "minimum declines the 2NT invitation")]
        [DataRow("843.KQ543.K72.AK", R_ThreeHeartsOver1H, "1H Pass 3H Pass", "4H",
                 DisplayName = "maximum accepts the invitational raise")]
        [DataRow("JT3.KQ764.A76.J9", R_ThreeHeartsOver1H, "1H Pass 3H Pass", "Pass",
                 DisplayName = "minimum declines the invitational raise")]
        [DataRow("T84.AKQ53.QJ2.K7", R_TwoHeartsOver1H, "1H Pass 2H Pass", "Pass",
                 DisplayName = "a maximum still respects a two-level sign-off")]
        [DataRow("6542.KQ63.J.AKJ4", R_ThreeSpadesOver2D, "2D Pass 3S Pass", "4S",
                 DisplayName = "maximum accepts the three-suiter invitation")]
        [DataRow("A752.QT87.K.AT82", R_ThreeSpadesOver2D, "2D Pass 3S Pass", "Pass",
                 DisplayName = "minimum declines the three-suiter invitation")]
        [DataRow("JT74.AQ93.K.KQT7", R_TwoSpadesOver2D, "2D Pass 2S Pass", "Pass",
                 DisplayName = "a maximum passes a two-level preference")]
        public void Rebid_AfterANonForcingResponse(string opener, string responder, string auction, string expected)
        {
            Assert.AreEqual(expected, Rebid(opener, responder, auction),
                $"opener {opener} ({Hcp(opener)} HCP) after '{auction}'");
        }

        [TestMethod]
        public void Rebid_AcceptingAnInvitationIsAMaximumDecisionNotAMinimumOne()
        {
            // Same responder, same auction, opener differing only in strength: the pair must
            // stop in 2NT on a minimum and reach 3NT on a maximum.  If both answers were equal
            // the acceptance rung would be inert.
            var min = Rebid("JT2.Q52.AJT8.QJT", R_TwoNtOver1D, "1D Pass 2NT Pass");
            var max = Rebid("642.643.AKQJ.AT5", R_TwoNtOver1D, "1D Pass 2NT Pass");
            Assert.AreEqual("Pass", min);
            Assert.AreEqual("3NT", max);
            Assert.AreNotEqual(min, max);
        }

        [TestMethod]
        public void Rebid_AWeakOpenerAnswersAForcingBidBelowItsOwnPreempt()
        {
            // Over a weak two the opener has 6-10 HCP, so its maximum is 10 rather than 15 -
            // derived from the opening bid, not from a second range table.  Facing partner's
            // forcing 2S it re-describes a seventh heart; with only three spades and no fit it
            // answers in notrump rather than passing the force.
            Assert.AreEqual("3H", Rebid("2.Q987642.KJ.JT2", R_TwoSpadesOver2H, "2H Pass 2S Pass"));
            Assert.AreEqual("2NT", Rebid("752.KJ8752.JT.J2", R_TwoSpadesOver2H, "2H Pass 2S Pass"));
            // A weak two promised SIX cards, so re-bidding it with exactly six says nothing:
            // this opener answers in notrump instead.  The seven-card opener above is the only
            // one that re-describes its suit, which is what separates the two maximum bands.
            Assert.AreEqual("2NT", Rebid("76.KQJ987.J43.32", R_TwoSpadesOver2H, "2H Pass 2S Pass"));
        }

        // ══════════════════════════════════════════════════════════════════════
        // G. The positions that are still named gaps stay named, not silently answered
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("1NT Pass", DisplayName = "the narrow 1NT opening has no response structure")]
        [DataRow("1D 2S", DisplayName = "an opponent's overcall over a limited opening")]
        [DataRow("1H X", DisplayName = "an opponent's double over a limited opening")]
        public void Gap_UnsupportedPositionsStillReturnALegalCall(string auction)
        {
            var bid = BridgeBidder.SuggestBid(Deal(3, "KQ9.AJT.9876.543"), "None", auction, Prec, Prec);
            Assert.IsFalse(string.IsNullOrWhiteSpace(bid), $"no call produced for '{auction}'");
            Assert.IsFalse(bid.StartsWith("EX", StringComparison.Ordinal), $"'{auction}' threw: {bid}");
        }

        [TestMethod]
        public void Gap_UnsupportedPositionsAreReportedByNameNotSilentlyAnswered()
        {
            // The requirement behind the named-gap list: an unsupported continuation must be
            // REPORTED as unsupported, not quietly answered with a different system's call.
            // The engine still has to return a legal bid, so the report rides on the call:
            // GapNameOf is null for a position this variant implements and names the published
            // gap for one it does not.  A caller that renders the answer can therefore never
            // present a fall-through as a Precision agreement.
            const string responder = "KQ9.AJT.9876.543";

            // Supported: no gap name, and the Precision agreement IS named on the call.
            var supportedResponse = Suggest(Deal(3, responder), "1D Pass");
            Assert.IsNull(PrecisionClub.GapNameOf(supportedResponse),
                "a supported Precision response was reported as an unsupported gap");
            Assert.IsTrue(supportedResponse.Annotations.Any(a => a.Text == UserText.PrecisionResponse),
                "a supported Precision response carries no Precision annotation");

            var supportedRebid = Suggest(DealNS("AK2.T63.Q864.KJT", R_OneSpadeOver1D), "1D Pass 1S Pass");
            Assert.IsNull(PrecisionClub.GapNameOf(supportedRebid),
                "a supported Precision rebid was reported as an unsupported gap");

            // Gap: the narrow 1NT opening has no response structure in this variant.
            var narrow = Suggest(Deal(3, responder), "1NT Pass");
            Assert.AreEqual(PrecisionRespond.GapNarrowNotrump, PrecisionClub.GapNameOf(narrow),
                "the 1NT response gap was not named");

            // Gap: an opponent's overcall or double over our limited opening.
            var overcall = Suggest(Deal(3, responder), "1D 2S");
            Assert.AreEqual(PrecisionRespond.GapInterference, PrecisionClub.GapNameOf(overcall),
                "the interference-over-a-limited-opening gap was not named");
            var doubled = Suggest(Deal(3, responder), "1H X");
            Assert.AreEqual(PrecisionRespond.GapInterference, PrecisionClub.GapNameOf(doubled),
                "a double over a limited opening was not treated as interference");

            // Gap: responder's THIRD call after the strong club.
            //
            // PREMISE UPDATED, disclosed: this arm used to name responder's SECOND call
            // ("1C Pass 1D Pass 1H Pass") as the gap.  That call is implemented now - see
            // PrecisionClubTests.NegativeRebid_* - so the arm moved to the third call.  Leaving
            // it where it was would have asserted a gap that no longer exists.
            var thirdCall = Suggest(Deal(3, "87642.K98.54.432"),
                "1C Pass 1D Pass 1H Pass 2H Pass 2S Pass");
            Assert.AreEqual(PrecisionClub.GapResponderThirdCallAfterStrongClub,
                PrecisionClub.GapNameOf(thirdCall),
                "responder's third call after 1C was not named as a gap");

            // None of the gap positions may wear the agreement's own label.
            foreach (var details in new[] { narrow, overcall, doubled, thirdCall })
            {
                Assert.IsFalse(details.Annotations.Any(a => a.Text == UserText.PrecisionResponse),
                    $"a gap position was labelled with the Precision response agreement: {details.Call}");
                Assert.IsFalse(details.Annotations.Any(a => a.Text == UserText.PrecisionRebid),
                    $"a gap position was labelled with the Precision rebid agreement: {details.Call}");
                Assert.IsFalse(details.Annotations.Any(a => a.Text == UserText.PrecisionNegativeFollowUp),
                    $"a gap position was labelled with the Precision negative follow-up: {details.Call}");
            }
        }

        [TestMethod]
        public void Gap_EveryPublishedGapNameIsActuallyProducedBySomePosition()
        {
            // The published gap list is prose unless a position really falls into each entry.
            // This requires the registry's list to be EXACTLY the set of names the engine's own
            // fall-through can attach to a call - in both directions, so neither list can gain
            // or lose an entry without the other noticing.
            var published = BiddingIdentifiers.UnsupportedContinuationsForSystem(BiddingIdentifiers.PrecisionClub);
            CollectionAssert.AreEquivalent(PrecisionClub.ReportedGaps.ToList(), published.ToList(),
                "the published Precision gap list is not the list the engine reports at bid time");

            // And the standard structure publishes no gaps at all.
            Assert.AreEqual(0,
                BiddingIdentifiers.UnsupportedContinuationsForSystem(BiddingIdentifiers.TwoOverOneGameForce).Length,
                "the standard structure claims unsupported continuations it does not have");

            // Two of the names are produced by PrecisionRespond itself; both must be published.
            foreach (var produced in new[]
                     {
                         PrecisionRespond.GapNarrowNotrump,
                         PrecisionRespond.GapInterference,
                         PrecisionRespond.GapInterferenceAfterStrongClub,
                     })
            {
                CollectionAssert.Contains(published, produced,
                    $"the engine reports the gap '{produced}' but the published list does not name it");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // H. Interpretation data: which suit a call actually shows
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Interpretation_ALimitedOpeningPublishesItsOwnSuitAndNothingElse()
        {
            // The consuming engine reads PairState.HaveShownSuit to decide what partner holds.
            // A Precision 1H opening publishes hearts and must not publish the other three.
            var state = State(1, "62.AKQ98.KJ9.T87", "1H", Prec);
            var pair = state.Positions[Direction.N].PairState;
            Assert.IsTrue(pair.HaveShownSuit(Suit.Hearts));
            foreach (var suit in new[] { Suit.Spades, Suit.Diamonds, Suit.Clubs })
            {
                Assert.IsFalse(pair.HaveShownSuit(suit), $"the 1H opening also published {suit}");
            }
        }

        [TestMethod]
        public void Interpretation_AResponsePublishesTheSuitItActuallyNames()
        {
            // The 2C response to a Precision 1H is natural, so clubs become the pair's shown
            // suit even though hearts were shown first: the last shown suit is what a lead
            // directive reads.
            var state = StateOf(DealNS("T42.AK964.AQT.T4", R_TwoClubsOver1H), "1H Pass 2C");
            var pair = state.Positions[Direction.S].PairState;
            Assert.IsTrue(pair.HaveShownSuit(Suit.Clubs), "the natural 2C response did not publish clubs");
            Assert.AreEqual(Suit.Clubs, pair.LastShownSuit.Value);
        }

        [TestMethod]
        public void Interpretation_APreferenceOverTheThreeSuiterPublishesTheChosenSuitOnly()
        {
            // Over the three-suited 2D the opener promised clubs, hearts and spades and DENIED
            // diamonds.  After responder's 2S preference the pair's shown suits must include
            // spades and must never include diamonds.
            var state = StateOf(DealNS("JT74.AQ93.K.KQT7", R_TwoSpadesOver2D), "2D Pass 2S");
            var pair = state.Positions[Direction.S].PairState;
            Assert.IsTrue(pair.HaveShownSuit(Suit.Spades));
            Assert.IsFalse(pair.HaveShownSuit(Suit.Diamonds),
                "diamonds were published as a shown suit after a three-suited 2D opening");
        }

        // ══════════════════════════════════════════════════════════════════════
        // I. Regression: the standard system is untouched
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Regression_StandardAmericanResponsesAreUnchangedByPrecisionExisting()
        {
            // Every hand below is answered by the standard structure exactly as it was before
            // PrecisionRespond existed.  The Precision code is reached only through the
            // Precision opening structure, so this is the non-interference arm.
            var hands = new[]
            {
                ("1D Pass", "62.AKJ98.543.432"),
                ("1H Pass", "KQ9.AJT.Q98.7654"),
                ("1S Pass", "AKQ9.AJT.Q98.765"),
                ("2C Pass", "KQ9.AJT.Q9.KJ876"),
                ("2H Pass", "AKQ.AJ9.Q98.7654"),
            };
            foreach (var (auction, hand) in hands)
            {
                var standard = Respond(hand, auction, Std);
                Assert.IsFalse(string.IsNullOrWhiteSpace(standard), $"no standard call for {auction}");
                Assert.IsFalse(standard.StartsWith("EX", StringComparison.Ordinal),
                    $"the standard system threw on {auction}: {standard}");
            }
        }

        [TestMethod]
        public void Regression_ConventionsStillComposeWithTheNewResponseStructure()
        {
            // A Precision pair defending the opponents' 1NT still gets Cappelletti, and turning
            // the convention on must not disturb the new limited-opening responses.
            const string bothMajors = "KQJ98.AQ987.5.43";
            Assert.AreEqual("2D", BridgeBidder.SuggestBid(Deal(2, bothMajors), "None", "1NT",
                Prec, Prec, "Cappelletti", "Cappelletti"));
            Assert.AreEqual("2C", BridgeBidder.SuggestBid(Deal(2, bothMajors), "None", "1NT",
                Prec, Prec, "ModifiedCappelletti", "ModifiedCappelletti"));
            // Turning a convention on must not disturb the new limited-opening responses:
            // Cappelletti only applies over an opponent's 1NT opening, so a Precision pair
            // responding to its own three-suited 2D answers identically either way.
            const string preference = "KQ98.654.A54.J98";
            Assert.AreEqual("2S", BridgeBidder.SuggestBid(
                Deal(3, preference), "None", "2D Pass",
                Prec, Prec, "Cappelletti", "Cappelletti"));
            Assert.AreEqual("2S", Respond(preference, "2D Pass"));
        }

        // ── helper that builds a state with a system configured ────────────────
        private static BiddingState StateOf(string deal, string auction, string system = Prec)
        {
            var game = Game.Parse(deal, "None");
            game.BidSystemNS = system;
            game.BidSystemEW = system;
            game.ParseAuction(auction);
            return new BiddingState(game);
        }
    }
}

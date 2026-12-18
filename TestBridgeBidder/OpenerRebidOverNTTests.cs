using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBidding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TestBridgeBidder
{
    /// <summary>
    /// The opener's rebid after responder answers the opening with 1NT.
    ///
    /// GAME 640 (dealer North, both vulnerable): North holds A5.KJT542.K.QJT3 - 14 HCP, SIX hearts,
    /// four clubs, one diamond, two spades.  The auction "1H 1S 1NT Pass" leaves North to rebid over
    /// partner's competitive 1NT.  The engine returned Pass: the 1NT response in competition is wired
    /// (Respond.OppsOvercalledSuit) to OpenBid2.ResponderBidNT, which delegated to the generic
    /// competitive ladder - fit-raises and pair-point NT bids, but no natural "rebid my six-card suit"
    /// rung - so nothing matched and a six-card major was passed out.  Passing 1NT with a six-card
    /// major is a fundamental error; the rebid is 2H.
    ///
    /// The non-competition semi-forcing handler (OpenBid2.SemiForcingNT) had the same defect in a
    /// different form: its new-suit rungs were declared ahead of its six-card-rebid rungs, so the
    /// four-card club suit outranked the six-card heart suit and the answer was 2C.
    ///
    /// Pinned here: the verbatim game-640 rebid in both paths, and technique guards proving the fix
    /// does not force a balanced minimum to bid, nor displace a bid an established rung already gives.
    /// </summary>
    [TestClass]
    public class OpenerRebidOverNTTests
    {
        // GAME 640, transcribed verbatim.  North is the minimum six-card-major opener.
        private const string GAME640_DEAL =
            "N:A5.KJT542.K.QJT3 KQT72.Q.J98.9762 J963.76.Q632.AK4 84.A983.AT754.85";
        private const string GAME640_VUL = "All";

        private static string Suggest(string deal, string vul, string auction) =>
            BridgeBidder.SuggestBid(deal, vul, auction);

        // ---------------------------------------------------------- the reported position

        [TestMethod]
        public void Game640_MinimumOpenerRebidsSixCardMajorOverOneNT_InCompetition()
        {
            // 1H (N) - 1S (E overcall) - 1NT (S) - Pass (W): North must rebid the six-card heart suit,
            // not pass out a contract that hides it, and not show the four-card club suit instead.
            Assert.AreEqual("2H", Suggest(GAME640_DEAL, GAME640_VUL, "1H 1S 1NT Pass"));
        }

        [TestMethod]
        public void Game640_MinimumOpenerRebidsSixCardMajorOverOneNT_SemiForcing()
        {
            // Same verbatim deal, no overcall: the semi-forcing 1NT path must also rebid 2H.  Its
            // new-suit rungs used to outrank the rebid rungs and produced 2C.
            Assert.AreEqual("2H", Suggest(GAME640_DEAL, GAME640_VUL, "1H Pass 1NT Pass"));
        }

        // -------------------------------------- established bids from the same deal must not move

        [TestMethod]
        public void Game640_EstablishedOpeningAndOvercallAreKept()
        {
            // The fix touches only the opener's rebid-over-NT; the opening and the overcall that the
            // same verbatim deal already produces are untouched.
            Assert.AreEqual("1H", Suggest(GAME640_DEAL, GAME640_VUL, ""));
            Assert.AreEqual("1S", Suggest(GAME640_DEAL, GAME640_VUL, "1H"));
        }

        // ---------------------------------------------------------- technique guards
        // Synthetic technique checks (not corpus deals), built in the style of OpenerRebidTests:
        // only the two tested hands matter, the other seats get the leftover cards in deck order.

        /// <summary>Dealer N: opener and responder given, E and W get the leftover cards, so the deal
        /// is always 52 distinct cards.</summary>
        private static string OpenerAndResponder(string openerPbn, string responderPbn)
        {
            var openerHand = Hand.Parse(openerPbn);
            var responderHand = Hand.Parse(responderPbn);
            Assert.AreEqual(13, openerHand.Count, "opener fixture is not 13 cards: " + openerPbn);
            Assert.AreEqual(13, responderHand.Count, "responder fixture is not 13 cards: " + responderPbn);
            var used = new HashSet<Card>(openerHand.Union(responderHand));
            Assert.AreEqual(26, used.Count, "the two fixture hands share a card: " + openerPbn + " / " + responderPbn);
            var rest = Card.NewDeck(false).Where(c => !used.Contains(c)).ToList();
            Assert.AreEqual(26, rest.Count);
            string RenderSuit(IEnumerable<Card> cards, Suit s) => new string(
                cards.Where(c => c.Suit == s).OrderByDescending(c => (int)c.Rank).Select(c => Letter(c.Rank)).ToArray());
            Func<IEnumerable<Card>, string> hand = cs => string.Join(".",
                new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs }.Select(s => RenderSuit(cs, s)));
            return "N:" + openerPbn + " " + hand(rest.Take(13)) + " " + responderPbn + " " + hand(rest.Skip(13));
        }

        [TestMethod]
        public void BalancedMinimumWithoutSixCardSuitMayStillPassOneNT_InCompetition()
        {
            // 14 HCP, 3=4-3-3, no six-card suit: none of the new rebid rungs (Shape(6,11)) can match,
            // so the competitive ladder still ends in Pass.  The fix must not force a balanced minimum
            // to bid.  Responder has only three hearts, so there is no eight-card fit to raise either.
            var deal = OpenerAndResponder("QJ5.AK43.932.KJ4", "T986.QT8.AT65.96");
            Assert.AreEqual("Pass", Suggest(deal, GAME640_VUL, "1H 1S 1NT Pass"));
        }

        [TestMethod]
        public void BalancedMinimumWithoutSixCardSuitMayStillPassOneNT_SemiForcing()
        {
            // 12 HCP, 5-3-3-2, no six-card suit: the semi-forcing ladder's own balanced-minimum Pass
            // rung is declared ahead of the rebid rungs and must still win.
            var deal = OpenerAndResponder("J5.AK432.932.KJ4", "T986.QT8.AT65.96");
            Assert.AreEqual("Pass", Suggest(deal, GAME640_VUL, "1H Pass 1NT Pass"));
        }

        [TestMethod]
        public void EstablishedBalancedTwoNoTrumpRebidIsKept_SemiForcing()
        {
            // 19 HCP balanced with five hearts: the established 2NT rung (Balanced, 18-19 HCP) is
            // declared ahead of the rebid rungs, so promoting the six-card rebid must not steal it.
            var deal = OpenerAndResponder("AQ5.AK432.K2.QJ4", "T986.QT8.AT65.96");
            Assert.AreEqual("2NT", Suggest(deal, GAME640_VUL, "1H Pass 1NT Pass"));
        }

        private static char Letter(Rank r)
        {
            switch (r)
            {
                case Rank.Ace: return 'A'; case Rank.King: return 'K'; case Rank.Queen: return 'Q';
                case Rank.Jack: return 'J'; case Rank.Ten: return 'T'; case Rank.Nine: return '9';
                case Rank.Eight: return '8'; case Rank.Seven: return '7'; case Rank.Six: return '6';
                case Rank.Five: return '5'; case Rank.Four: return '4'; case Rank.Three: return '3';
                default: return '2';
            }
        }
    }
}

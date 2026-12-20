using BridgeBidding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TestBridgeBidder
{
    // SAYC v1 — the agreements the Sayc system actually bids, pinned directly (the Precision pattern: targeted
    // tests + named gaps, not a failing full-corpus exact match). The full 156-game SAYC corpus frontier is
    // documented in BiddingTests.cs; these pin the implemented core and the SAYC-specific delta vs 2/1.
    [TestClass]
    public class SaycTests
    {
        private static string Bid(string deal, string auction = "", string vulnerable = "None")
            => BridgeBidder.SuggestBid(deal, vulnerable, auction, "SAYC", "SAYC");

        [TestMethod]
        public void Sayc_IsItsOwnSelectableSystem_NotAnAliasFor21()
        {
            Assert.AreEqual("SAYC", BiddingIdentifiers.CanonicalSystem("SAYC"));
            Assert.AreNotEqual(BiddingIdentifiers.TwoOverOneGameForce, BiddingIdentifiers.CanonicalSystem("SAYC"));
            CollectionAssert.Contains(BiddingIdentifiers.SelectableSystems, "SAYC");
        }

        [TestMethod]
        public void Sayc_ReportsItsGaps_HonestlyPartial()
        {
            Assert.IsTrue(Sayc.ReportedGaps.Length > 0, "SAYC v1 must name the positions it does not model");
        }

        [TestMethod]
        public void Sayc_Balanced15To17_Opens1NT()
        {
            // North: 4-3-3-3, 15 HCP (A234=4, K23=3, QJ2=3, KQ2=5).
            Assert.AreEqual("1NT", Bid("N:A234.K23.QJ2.KQ2 - - -"));
        }

        [TestMethod]
        public void Sayc_FiveCardMajor13Hcp_Opens1Spade()
        {
            // North: 5 spades, 13 HCP (AKQ32=9, A3=4).
            Assert.AreEqual("1S", Bid("N:AKQ32.A3.542.653 - - -"));
        }

        [TestMethod]
        public void Sayc_SixCardMajorWeak_OpensWeak2Hearts()
        {
            // North: 6 hearts, ~6 HCP (KQJ983=6), 1-6-3-3.
            Assert.AreEqual("2H", Bid("N:2.KQJ983.432.543 - - -"));
        }

        [TestMethod]
        public void Sayc_1NT_Response_OverMajor_Is6To10_NonForcing()
        {
            // South responds to North's 1S: 8 HCP (QJ=3 diamonds, KQ=5 clubs), 2-2-5-4, only 2 spades (no support),
            // too weak for a 10+ 2-level call -> 1NT (6-10, non-forcing).
            Assert.AreEqual("1NT", Bid("N:- - 43.32.QJ432.KQ32 -", "1S Pass"));
        }

        [TestMethod]
        public void Sayc_LimitRaise_Over1S_BeatsTwoLevelNewSuit()
        {
            // South responds to North's 1S: 11 HCP (AQ spades=6, AJ hearts=5), 4 spades and a doubleton heart
            // = 12 dummy points.  SAYC has no Jacoby 2NT/Bergen: the direct limit raise 3S is the agreement,
            // not a 10+ 2C new suit on a 4-card club suit.
            Assert.AreEqual("3S", Bid("N:- - AQ63.AJ.T83.8763 -", "1S Pass"));
        }

        [TestMethod]
        public void Sayc_LimitRaise_Over1H_BeatsTwoLevelNewSuit()
        {
            // South responds to North's 1H: 10 HCP (A spades=4, AJ hearts=5, J clubs=1), 4 hearts and a doubleton
            // diamond = 11 dummy points -> limit raise 3H, not a 10+ 2C new suit.
            Assert.AreEqual("3H", Bid("N:- - A84.AJ75.T5.J952 -", "1H Pass"));
        }

        [TestMethod]
        public void Sayc_MajorFirst_Over1D_NotTwoClubs()
        {
            // South responds to North's 1D: 14 HCP (AQ hearts=6, AKJ diamonds=8), 4 hearts and only 2 clubs.
            // A 4-card major is shown first (1H); 2C must not steal the response without a club suit.
            Assert.AreEqual("1H", Bid("N:- - T84.AQ85.AKJ5.74 -", "1D Pass"));
        }

        [TestMethod]
        public void Sayc_Balanced11To12_Over1D_Is2NT_NotTwoClubs()
        {
            // South responds to North's 1D: 11 HCP (K spades=3, A hearts=4, J diamonds=1, K clubs=3), flat 4-3-3-3
            // with no 4-card major -> natural invitational 2NT, not 2C on only 4 clubs.
            Assert.AreEqual("2NT", Bid("N:- - K84.A53.J83.K952 -", "1D Pass"));
        }

        [TestMethod]
        public void Sayc_MinorLimitRaise_Over1D_CountsDummyPoints()
        {
            // South responds to North's 1D: 10 HCP (AQ hearts=6, A diamonds=4), 5 diamonds and a doubleton club
            // = 11 dummy points -> limit raise 3D.  Minor raises count dummy points, like the major raises.
            Assert.AreEqual("3D", Bid("N:- - T73.AQ4.A9753.96 -", "1D Pass"));
        }

        [TestMethod]
        public void Sayc_TwoClubs_Over1D_StillAvailable_WithClubSuit()
        {
            // Guard: the 1D priority restructure must not kill the 2C response itself.  South: 13 HCP
            // (K spades=3, K diamonds=3, AQJ clubs=7), 5 clubs, no 4-card major, no diamond support,
            // too strong for 2NT -> 2C (10+, forcing one round) remains the residual forcing call.
            Assert.AreEqual("2C", Bid("N:- - K32.43.K52.AQJ65 -", "1D Pass"));
        }

        [TestMethod]
        public void Sayc_StrongJumpShift_Over1D_NotStolenByResidual2C()
        {
            // Guard: the residual 2C (no 4-card major) must not steal a strong jump shift.  South: 19 HCP
            // (KQ spades=5, A hearts=4, K diamonds=3, AQJ clubs=7), 6 good clubs, no 4-card major ->
            // strong jump shift 3C (16+, good suit, game forcing), not the residual forcing 2C.
            Assert.AreEqual("3C", Bid("N:- - KQ2.A3.K5.AQJ654 -", "1D Pass"));
        }
    }
}
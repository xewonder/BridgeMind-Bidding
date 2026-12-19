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
    }
}
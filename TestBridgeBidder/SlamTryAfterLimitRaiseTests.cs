using BridgeBidding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TestBridgeBidder
{
    // Slam exploration opposite a limit raise (owner-flagged coach-flag-54, fa-bm-000970).
    // South ♠AQ9865 ♥AQ7 ♦K3 ♣K7 = 18 HCP, 6 spades; North's 3S is a limit raise (10-12, 4+ spades).
    // Double dummy says 12 tricks (6S makes), so a strong opening must EXPLORE slam (cuebid a control or
    // ask Blackwood), not sign off at 4S. A minimum opening still signs off. Shared by SAYC and 2/1.
    [TestClass]
    public class SlamTryAfterLimitRaiseTests
    {
        const string FlaggedDeal = "S:AQ9865.AQ7.K3.K7 - - -";
        const string AfterLimitRaise = "1S Pass 3S Pass";
        static readonly string[] SlamTries = { "4C", "4D", "4H", "4NT" };

        [TestMethod]
        public void Sayc_StrongOpening_OppositeLimitRaise_TriesForSlam()
        {
            var bid = BridgeBidder.SuggestBid(FlaggedDeal, "NS", AfterLimitRaise, "SAYC", "SAYC");
            Assert.AreNotEqual("4S", bid, "a strong opening opposite a limit raise must explore slam, not sign off");
            Assert.AreNotEqual("Pass", bid);
            CollectionAssert.Contains(SlamTries, bid, $"expected a slam try, got {bid}");
        }

        [TestMethod]
        public void TwoOverOne_StrongOpening_OppositeLimitRaise_TriesForSlam()
        {
            var bid = BridgeBidder.SuggestBid(FlaggedDeal, "NS", AfterLimitRaise, "TwoOverOneGameForce", "TwoOverOneGameForce");
            Assert.AreNotEqual("4S", bid);
            Assert.AreNotEqual("Pass", bid);
            CollectionAssert.Contains(SlamTries, bid, $"expected a slam try, got {bid}");
        }

        [TestMethod]
        public void Sayc_MinimumOpening_OppositeLimitRaise_DoesNotCuebidSlam()
        {
            // South ♠KQ985 ♥A32 ♦K32 ♣Q43 = 14 HCP, 5 spades: below the strong-opening slam-try threshold.
            var bid = BridgeBidder.SuggestBid("S:KQ985.A32.K32.Q4 - - -", "NS", AfterLimitRaise, "SAYC", "SAYC");
            Assert.IsFalse(System.Array.IndexOf(SlamTries, bid) >= 0, $"a minimum opening must not cuebid slam, got {bid}");
        }

        [TestMethod]
        public void TwoOverOne_MinimumOpening_OppositeLimitRaise_DoesNotCuebidSlam()
        {
            var bid = BridgeBidder.SuggestBid("S:KQ985.A32.K32.Q4 - - -", "NS", AfterLimitRaise, "TwoOverOneGameForce", "TwoOverOneGameForce");
            Assert.IsFalse(System.Array.IndexOf(SlamTries, bid) >= 0, $"a minimum opening must not cuebid slam, got {bid}");
        }
    }
}
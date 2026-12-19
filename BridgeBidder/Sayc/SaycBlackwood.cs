using System.Collections.Generic;

namespace BridgeBidding
{
    /// <summary>
    /// STANDARD ace-asking Blackwood for the SAYC system, as distinct from the 1430 key-card
    /// Blackwood the standard structure (<see cref="Blackwood"/>) plays.
    ///
    /// ══ DOCUMENTED BASELINE: "BridgeMind SAYC v1" slam asking ═══════════════════
    /// SAYC agrees plain Blackwood, not Roman Key-Card 1430.  The 4NT ask therefore counts
    /// ACES, not key cards, and the steps are the standard ones:
    ///   5C   0 or 4 aces
    ///   5D   1 ace
    ///   5H   2 aces
    ///   5S   3 aces
    /// The 5NT follow-up asks for KINGS (and by agreement promises all four aces), again by
    /// standard steps: 6C 0, 6D 1, 6H 2, 6S 3.  There is no queen ask and no specific-suit
    /// king ask - those are key-card machinery this variant does not agree.
    ///
    /// This is the same shape as <see cref="Blackwood"/> with the key-card constraints swapped
    /// for plain ace counts (<see cref="Bidder.Aces"/> / <see cref="Bidder.PairAces"/>), so the
    /// two cannot be confused: a SAYC pair answering 4NT with 5C shows 0 or 4 ACES, where a
    /// 2/1 pair shows 1 or 4 KEY CARDS.  The SAYC/Blackwood.pbn fixture pins exactly this
    /// difference (a zero-ace hand answers 5C, not the 1430 5D).
    ///
    /// ══ EXPLICITLY NOT SUPPORTED ═══════════════════════════════════════════════
    /// - Roman Key-Card 1430 (or 0314) responses, the queen ask, and specific-suit king asks.
    /// - DOPI / DEPO over interference: the ask is offered only in an uncontested auction,
    ///   exactly as the standard Blackwood is.
    /// </summary>
    public class SaycBlackwood : Bidder
    {
        private static (int, int) SlamOrBetter = (32, 100);
        private static (int, int) GrandSlam = (36, 100);

        public static IEnumerable<CallFeature> InitiateConvention(PositionState ps)
        {
            var bids = new List<CallFeature>();
            if (TryGetAgreedSuit(ps, out Suit suit))
            {
                bids.Add(Properties(Bid._4NT, RespondAces, convention: UserText.SaycBlackwood, forcing1Round: true));
                bids.Add(Shows(Bid._4NT, PairPoints(suit, SlamOrBetter)));
            }
            return bids;
        }

        private static bool TryGetAgreedSuit(PositionState ps, out Suit suit)
        {
            if (ps.PairState.TrumpSuit.HasValue)
            {
                suit = ps.PairState.TrumpSuit.Value;
                return true;
            }
            if (ps.PairState.LastShownSuit.HasValue)
            {
                suit = ps.PairState.LastShownSuit.Value;
                return true;
            }
            suit = Suit.Clubs;
            return false;
        }

        /// <summary>Standard ace-asking steps: 5C 0/4, 5D 1, 5H 2, 5S 3.</summary>
        public static PositionCalls RespondAces(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            if (TryGetAgreedSuit(ps, out Suit suit))
            {
                choices.AddRules(
                    Properties(new Call[] { Bid._5C, Bid._5D, Bid._5H, Bid._5S }, PlaceContract, forcing1Round: true),
                    Shows(Bid._5C, Aces(0, 4)),
                    Shows(Bid._5D, Aces(1)),
                    Shows(Bid._5H, Aces(2)),
                    Shows(Bid._5S, Aces(3))
                );
                return choices;
            }
            throw new System.Exception("This should never happen.  No agreed suit.");
        }

        public static PositionCalls PlaceContract(PositionState ps)
        {
            if (TryGetAgreedSuit(ps, out Suit suit))
            {
                return new PositionCalls(ps).AddRules(
                    Properties(Bid._5NT, RespondKings, forcing1Round: true),
                    // The king ask promises all four aces by agreement.
                    Shows(Bid._5NT, PairAces(4), PairPoints(GrandSlam)),

                    // Small slam missing at most one ace.
                    Shows(new Bid(6, suit), PairPoints(SlamOrBetter), PairAces(3, 4)),

                    Shows(Call.Pass, ContractIsAgreedStrain, PairAces(0, 1, 2)),

                    Shows(new Bid(5, suit), PairAces(0, 1, 2)),
                    Shows(new Bid(6, suit), IsNonJump, PairAces(0, 1, 2))
                );
            }
            throw new System.Exception("This should not happen");
        }

        /// <summary>Standard king-asking steps: 6C 0, 6D 1, 6H 2, 6S 3.</summary>
        public static PositionCalls RespondKings(PositionState ps)
        {
            return new PositionCalls(ps).AddRules(
                Properties(new Bid[] { Bid._6C, Bid._6D, Bid._6H, Bid._6S }, TryGrandSlam, forcing1Round: true),
                Shows(Bid._6C, Kings(0, 4)),
                Shows(Bid._6D, Kings(1)),
                Shows(Bid._6H, Kings(2)),
                Shows(Bid._6S, Kings(3))
            );
        }

        public static PositionCalls TryGrandSlam(PositionState ps)
        {
            if (TryGetAgreedSuit(ps, out Suit suit))
            {
                return new PositionCalls(ps).AddRules(
                    Shows(new Bid(7, suit), PairAces(4), PairKings(4)),

                    Shows(Call.Pass, ContractIsAgreedStrain),

                    Shows(new Bid(6, suit)),

                    Shows(new Bid(7, suit))
                );
            }
            throw new System.Exception("This should not happen");
        }
    }
}

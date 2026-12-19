using System.Collections.Generic;

namespace BridgeBidding
{
    /// <summary>
    /// The SAYC-specific opener continuations - the handful of rebid structures that differ
    /// from the standard 2/1 ladder.  Everything else is REUSED unchanged from
    /// <see cref="OpenBid2"/> and <see cref="RespondBid2"/>, because the natural rebid chain
    /// (raise, new suit, reverse, jump shift, notrump) is system-agnostic and non-game-forcing.
    ///
    /// ══ DOCUMENTED BASELINE: "BridgeMind SAYC v1" rebids ═══════════════════════════
    /// - <see cref="AfterNonForcing1NT"/>: the 1NT response over a major is 6-10 and
    ///   NON-FORCING, so the opener may ALWAYS pass.  This replaces the standard
    ///   <see cref="OpenBid2.SemiForcingNT"/>, which lets the opener pass only with a balanced
    ///   12-13 and otherwise forces a rebid.  A SAYC opener with a minimum passes even when
    ///   unbalanced; with extra values or a six-card suit it re-describes naturally.
    /// - <see cref="AfterNaturalNT"/>: the 2NT response is natural and invitational (Jacoby 2NT
    ///   is not agreed), and 3NT is to play.  The opener accepts a 2NT invitation with a maximum
    ///   and declines with a minimum; it always passes 3NT.
    /// - <see cref="AfterStrongJumpShift"/>: a strong jump shift is game-forcing, so the
    ///   continuation is the natural game-forcing ladder.
    ///
    /// The 10+ two-level new-suit response is forcing ONE round (not to game).  Its opener
    /// rebid reuses <see cref="OpenBid2.ResponderChangedSuits"/>, whose descriptive rungs are
    /// natural and whose responder continuation (<see cref="RespondBid2.SecondBid"/>) is
    /// non-game-forcing - exactly the SAYC agreement.  The 2/1 game-force ladder
    /// (<see cref="OpenBid2.TwoOverOne"/> / <see cref="RespondBid2.SecondBid2Over1"/>) is
    /// deliberately NOT reached by a SAYC two-level response.
    /// </summary>
    public class SaycRebid : Bidder
    {
        /// <summary>
        /// Opener's rebid after the 6-10 NON-FORCING 1NT response over a major.  The descriptive
        /// rungs mirror <see cref="OpenBid2.SemiForcingNT"/>, but the pass is unconditional and
        /// declared last: a non-forcing 1NT may be passed by any minimum, balanced or not.
        /// </summary>
        public static PositionCalls AfterNonForcing1NT(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            choices.AddRules(
                // A strong balanced hand invites game in notrump.
                Shows(Bid._2NT, Balanced, Points(18, 19)),

                // Re-describe a six-card suit (the GAME 640 ordering: rebid before a new suit).
                Shows(Bid._2C, IsRebid, Shape(6, 11), Points(12, 18)),
                Shows(Bid._2D, IsRebid, Shape(6, 11), Points(12, 18)),
                Shows(Bid._2H, IsRebid, Shape(6, 11), Points(12, 18)),
                Shows(Bid._2S, IsRebid, Shape(6, 11), Points(12, 18)),

                // Show a four-card second suit naturally.
                Shows(Bid._2C, IsNewSuit, Shape(4, 6), Points(12, 18)),
                Shows(Bid._2D, IsNewSuit, Shape(4, 6), Points(12, 18)),
                Shows(Bid._2H, IsNewSuit, Shape(4, 6), Points(12, 18)),

                // A jump rebid of a six-card suit shows extra values (invitational, non-forcing).
                Shows(Bid._3C, IsRebid, Shape(6, 11), Points(17, 18)),
                Shows(Bid._3D, IsRebid, Shape(6, 11), Points(17, 18)),
                Shows(Bid._3H, IsRebid, Shape(6, 11), Points(17, 18)),
                Shows(Bid._3S, IsRebid, Shape(6, 11), Points(17, 18)),

                // NON-FORCING: the opener may always pass.  Declared last so a hand with a
                // descriptive rebid above takes it, and only a hand with nothing to say passes.
                Shows(Call.Pass)
            );
            return choices;
        }

        /// <summary>
        /// Opener's rebid after a natural notrump response (1NT/2NT over a minor, 2NT/3NT over a
        /// major).  3NT is to play and always passed; a 2NT invitation is accepted with a maximum
        /// and declined with a minimum; over a 1NT response the opener re-describes naturally.
        /// </summary>
        public static PositionCalls AfterNaturalNT(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var partnerLast = ps.Partner.GetBidHistory(0) as Bid;

            if (partnerLast != null && partnerLast.Equals(Bid._3NT))
            {
                // 3NT is to play.
                choices.AddRules(Shows(Call.Pass));
                return choices;
            }

            if (partnerLast != null && partnerLast.Equals(Bid._2NT))
            {
                // Natural invitational 2NT: accept with a maximum, decline with a minimum.
                choices.AddRules(
                    Shows(Bid._3NT, Points(14, 21)),
                    Shows(Call.Pass)
                );
                return choices;
            }

            // Over a 1NT response (over a minor) the opener re-describes naturally, exactly as
            // the standard ladder does, but may pass because the response is non-forcing.
            return OpenBid2.ResponderChangedSuits(ps);
        }

        /// <summary>
        /// Opener's rebid after a STRONG jump shift (game-forcing).  The natural game-forcing
        /// ladder is reused: the jump shift already set the pair game-forcing, so the descriptive
        /// rungs and the competitive ladder's game-force rungs place the contract.
        /// </summary>
        public static PositionCalls AfterStrongJumpShift(PositionState ps)
        {
            return OpenBid2.ResponderChangedSuits(ps);
        }
    }
}

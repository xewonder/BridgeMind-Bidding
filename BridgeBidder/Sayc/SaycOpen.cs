using System.Collections.Generic;

namespace BridgeBidding
{
    /// <summary>
    /// The SAYC opening structure.
    ///
    /// ══ DOCUMENTED BASELINE: "BridgeMind SAYC v1" ══════════════════════════════════
    /// SAYC shares the standard American openings, so this class REUSES the standard opening
    /// rules (<see cref="Open"/>) rather than forking them.  The only thing it changes is the
    /// RESPONSE factories wired onto the one-level suit openings: those are
    /// <see cref="SaycRespond"/> instead of <see cref="Respond"/>, which is where the SAYC
    /// agreements live (10+ non-GF two-level responses, 6-10 non-forcing 1NT over a major,
    /// strong jump shifts, natural 2NT, 13-15 3NT).
    ///
    ///   1C/1D  12-21 starting points, prepared minor (3+ cards), longest suit first.
    ///   1H/1S  12-21 starting points, 5+ cards, five-card majors.
    ///   1NT    15-17 HCP balanced (shared <see cref="NoTrump"/>; Stayman and transfers, no Gerber).
    ///   2NT    20-21 HCP balanced (shared <see cref="TwoNoTrump"/>).
    ///   2C     22+ starting points, strong artificial, forcing (shared <see cref="Strong2Clubs"/>).
    ///   2D/2H/2S  weak twos (shared <see cref="Open.OpenSuitWeak"/>).
    ///   3x     preemptive (shared).
    ///   Pass   below opening values; fourth seat uses the rule of 15.
    ///
    /// Third-seat lightening and vulnerability-dependent preempt ranges are carried across from
    /// the standard structure unchanged: they are part of the shared opening logic, and a SAYC
    /// pair that opens light in third seat is bidding a standard American agreement, not a 2/1
    /// game-force agreement.  Where a fixture expects a different treatment it is triaged in
    /// TestBridgeBidder, not hidden here.
    ///
    /// ══ EXPLICITLY NOT PART OF THIS VARIANT ══════════════════════════════════════
    /// - A strong artificial 1C (that is Precision, a different selectable system).
    /// - A narrow 1NT (13-15) or a weak 1NT.  SAYC's 1NT is 15-17.
    /// - Gerber over 1NT/2NT (gated off by <see cref="SaycSlam"/>).
    /// </summary>
    public class SaycOpen : Bidder
    {
        public static PositionCalls GetPositionCalls(PositionState ps)
        {
            var choices = new PositionCalls(ps);

            choices.AddRules(SolidSuit.Bids);
            choices.AddRules(Strong2Clubs.Open);
            choices.AddRules(NoTrump.Open);
            // The weak twos and preempts, and their responses, are system-agnostic and shared.
            choices.AddRules(Open.OpenSuitWeak);
            // The one-level suit openings, wired to the SAYC response structure.
            choices.AddRules(SaycOpenSuit);
            if (ps.Seat != 4)
            {
                choices.AddPassRule(Open.DontOpen);
            }
            return choices;
        }

        /// <summary>
        /// The standard opening rules with the SAYC response factories substituted.  The opening
        /// bids themselves are byte-identical to the standard structure; only the continuations
        /// differ.
        /// </summary>
        public static IEnumerable<CallFeature> SaycOpenSuit(PositionState ps) =>
            Open.OpenSuit(ps, SaycRespond.OneClub, SaycRespond.OneDiamond, SaycRespond.OneHeart, SaycRespond.OneSpade);
    }
}

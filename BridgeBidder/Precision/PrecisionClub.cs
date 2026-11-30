namespace BridgeBidding
{
    /// <summary>
    /// Precision Club as a SELECTABLE BIDDING SYSTEM, not a set of bolted-on convention rules.
    /// Selected with the system identifier <see cref="BiddingIdentifiers.PrecisionClub"/>
    /// (alias "Precision"), per partnership, through <c>Game.BidSystemNS</c>/<c>EW</c> or the
    /// <c>bidSystemNS</c>/<c>bidSystemEW</c> fields of POST /suggest-bid.
    ///
    /// The opening structure lives in <see cref="PrecisionOpen"/> and the strong-club
    /// continuations in <see cref="StrongClub"/>; both carry the full statement of what this
    /// variant does and does not support.  This class only routes a position to the right one.
    ///
    /// ══ WHAT IS PRECISION-SPECIFIC ═══════════════════════════════════════════
    /// - The opening bid, in every seat: strong artificial 1C at 16+, and the 11-15 limited
    ///   openings (1D/1H/1S/1NT/2C/2D), the weak twos and the three-level preempts.
    /// - Responses to 1C: the 0-7 negative, the positive suit responses, the positive
    ///   notrump bands, and the negative double under interference.
    /// - Opener's rebid after the negative response.
    /// - Opener's minimal game-level rebid after a positive response.
    ///
    /// ══ WHAT IS DELIBERATELY SHARED ══════════════════════════════════════════
    /// Overcalling an opponent's opening bid uses the same structure as the standard system
    /// (<see cref="Overcall"/>), including Cappelletti when that convention is configured.
    /// Defensive bidding over an opponent's opening is not part of the Precision opening
    /// system, and inventing a second copy of it here would create two ladders to keep in
    /// step.  A pair that configures PrecisionClub and Cappelletti therefore gets Precision
    /// openings and Cappelletti defence over the opponents' 1NT.
    ///
    /// ══ WHAT IS NOT SUPPORTED, AND WHAT HAPPENS INSTEAD ══════════════════════
    /// Every other position falls through to <see cref="StrongClub.UnsupportedContinuation"/>,
    /// which is the generic competitive ladder.  That includes: responses to the limited and
    /// weak Precision openings, responder's second and later calls, slam exploration after
    /// 1C, and any auction after the opponents intervene over a limited opening.  Those
    /// positions still produce a legal call, but the call is NOT a Precision agreement and
    /// must not be described to the user as one.
    /// </summary>
    public class PrecisionClub : Bidder, IBiddingSystem
    {
        public PositionCalls GetPositionCalls(PositionState ps)
        {
            // Defence to an opponent's opening is shared with the standard system.
            if (ps.Role == PositionRole.Overcaller && ps.RoleRound == 1)
            {
                return Overcall.GetPositionCalls(ps);
            }

            // Our own opening bid.
            if (ps.Role == PositionRole.Opener && ps.RoleRound == 1)
            {
                return PrecisionOpen.GetPositionCalls(ps);
            }

            // Responses to our strong 1C.  Reached when the opener's 1C did not carry its
            // partner-bids factory, which the opening structure normally attaches.
            if (ps.Role == PositionRole.Responder && ps.RoleRound == 1 && IsStrongClubOpening(ps))
            {
                return StrongClub.Response(ps);
            }

            // Opener's rebid after a negative response.
            if (ps.Role == PositionRole.Opener && IsNegativeResponse(ps))
            {
                return StrongClub.RebidAfterNegative(ps);
            }

            // Everything else: a documented gap, not a Precision agreement.
            return StrongClub.UnsupportedContinuation(ps);
        }

        private static bool IsStrongClubOpening(PositionState ps) =>
            ps.BiddingState.OpeningBid != null && ps.BiddingState.OpeningBid.Equals(Bid._1C);

        private static bool IsNegativeResponse(PositionState ps)
        {
            if (!IsStrongClubOpening(ps)) return false;
            var partnerLast = ps.Partner.GetBidHistory(0);
            if (partnerLast == null) return false;
            // 1D is the uncontested negative; a double is the negative under interference.
            return partnerLast.Equals(Bid._1D) || partnerLast.Equals(Call.Double);
        }
    }
}

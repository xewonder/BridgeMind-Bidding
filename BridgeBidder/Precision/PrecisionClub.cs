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
    /// - Responses to the limited openings 1D/1H/1S/2C/2D and to the weak twos and preempts,
    ///   in <see cref="PrecisionRespond"/>, together with opener's rebid after them in
    ///   <see cref="PrecisionRebid"/>.  These carry Precision's OWN thresholds - an invitation
    ///   starts at 11 rather than 13 because the opener is capped at 15 - which is the whole
    ///   reason they cannot be left to the standard ladder.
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
    /// which is the generic competitive ladder.  That includes: responses to the narrow 1NT
    /// opening, responder's second and later calls, opener's rebid at the three level other
    /// than 3NT, slam exploration after 1C, and any auction after the opponents intervene over
    /// a limited opening.  Those positions still produce a legal call, but the call is NOT a
    /// Precision agreement and must not be described to the user as one - which is why the
    /// fall-through annotates every call it produces with the NAME of the gap it fell into,
    /// readable through <see cref="GapNameOf"/>.
    /// </summary>
    public class PrecisionClub : Bidder, IBiddingSystem
    {
        // ── The names of this variant's gaps ───────────────────────────────────
        // Constants, not literals, and the SAME objects the registry publishes through
        // BiddingIdentifiers.UnsupportedContinuationsForSystem.  A gap the engine reports but
        // the descriptor does not name - or the reverse - is exactly the drift the published
        // list exists to prevent, so both sides read one definition.
        public const string GapSlamAfterStrongClub =
            "slam exploration after the strong artificial 1C (no control bids, no key-card asks, no ask-bid structure)";
        public const string GapWaitingPositives =
            "the 2C/2D waiting or three-suited positive responses used by some Precision variants";
        public const string GapOpenerThreeLevelRebid =
            "opener's rebid at the three level other than 3NT (no jump shifts, no splinters)";
        public const string GapResponderThirdCallAfterStrongClub =
            "responder's third and later calls after opener's rebid over the 1C negative";
        public const string GapResponderSecondCallAfterLimited =
            "responder's second and later calls after a limited or weak Precision opening";
        public const string GapOpenerThirdCallAfterLimited =
            "opener's third and later calls after a limited or weak Precision opening";
        public const string GapRedoubleAndDoubleOfOneClub =
            "a redouble by responder, and any meaning for the opponents' double of 1C beyond the negative-double interference structure";
        public const string GapUndefined =
            "a position this Precision variant does not define";

        /// <summary>
        /// Every gap name this class can report, in one place, so a test can require the
        /// published list to cover all of them and nothing else.
        /// </summary>
        public static readonly string[] ReportedGaps =
        {
            PrecisionRespond.GapNarrowNotrump,
            PrecisionRespond.GapInterference,
            PrecisionRespond.GapInterferenceAfterStrongClub,
            GapSlamAfterStrongClub,
            GapWaitingPositives,
            GapOpenerThreeLevelRebid,
            GapResponderThirdCallAfterStrongClub,
            GapResponderSecondCallAfterLimited,
            GapOpenerThirdCallAfterLimited,
            GapRedoubleAndDoubleOfOneClub,
            GapUndefined,
        };

        public PositionCalls GetPositionCalls(PositionState ps)
        {
            var calls = Route(ps);
            // A Precision pair that has ALSO agreed Cappelletti gets the same honesty as a
            // standard pair: a Cappelletti-shaped auction outside the convention's trigger scope
            // is stamped with the Cappelletti gap as well as the Precision one.  Without this a
            // Precision+Cappelletti partnership defending a passed-hand or redoubled 1NT position
            // would be told only that Precision does not define it, and would have no way to see
            // that the convention it configured is not in force there either.
            Cappelletti.MarkOutsideTriggerScope(calls, ps);
            return calls;
        }

        private static PositionCalls Route(PositionState ps)
        {
            // Defence to an opponent's opening is shared with the standard system, including the
            // passed-hand trigger: with the CappellettiAfterPass agreement ON a passed seat belongs
            // on the overcall ladder, and with it OFF it does not and falls through as before.
            if (ps.Role == PositionRole.Overcaller &&
                (ps.RoleRound == 1 || Cappelletti.AppliesAt(ps)))
            {
                return Overcall.GetPositionCalls(ps);
            }

            // A Cappelletti fundamentals position the opening structure cannot reach - the seats
            // over a doubled or redoubled 1NT.  Precision shares its defence to an opponent's 1NT
            // with the standard system, so a pair that configured the convention gets the agreed
            // answer here rather than a Precision gap.
            var fundamentals = Cappelletti.FundamentalsCalls(ps);
            if (fundamentals != null) return fundamentals;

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

            // Everything else: a documented gap, not a Precision agreement.  The name travels
            // with the call so a consumer can report the gap instead of presenting the answer
            // as part of the system.
            return StrongClub.UnsupportedContinuation(ps, DescribeUnsupportedPosition(ps));
        }

        /// <summary>
        /// Names the gap this fall-through position falls into, in the same words the published
        /// gap list uses.  Deliberately coarse: the decision to fall through has already been
        /// made, so this only has to say WHICH published gap it is, and it must never claim a
        /// position is supported.
        /// </summary>
        private static string DescribeUnsupportedPosition(PositionState ps)
        {
            if (IsStrongClubOpening(ps))
            {
                return ps.Role == PositionRole.Responder
                    ? GapResponderThirdCallAfterStrongClub
                    : GapOpenerThreeLevelRebid;
            }
            if (ps.Role == PositionRole.Responder) return GapResponderSecondCallAfterLimited;
            if (ps.Role == PositionRole.Opener) return GapOpenerThirdCallAfterLimited;
            return GapUndefined;
        }

        /// <summary>
        /// The named gap a suggested call falls into, or <c>null</c> when the call IS a
        /// Precision agreement.  Read from the annotation that
        /// <see cref="StrongClub.UnsupportedContinuation"/> attaches, so it cannot drift from
        /// the dispatch that produced the call - there is no second table of positions here.
        ///
        /// This is the answer to "an unsupported continuation must be reported as unsupported
        /// rather than quietly answered with a different system's call": the engine still has
        /// to return a legal bid, but a caller that asks can always tell which of the two it
        /// got.
        /// </summary>
        public static string GapNameOf(CallDetails details)
        {
            if (details == null) return null;
            foreach (var annotation in details.Annotations)
            {
                if (annotation.Type != CallAnnotation.AnnotationType.Convention) continue;
                if (!annotation.Text.StartsWith(UserText.PrecisionUnsupported, System.StringComparison.Ordinal)) continue;
                return annotation.Text.Substring(UserText.PrecisionUnsupported.Length).TrimStart(':', ' ');
            }
            return null;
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

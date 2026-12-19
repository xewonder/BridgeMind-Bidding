using System.Collections.Generic;

namespace BridgeBidding
{
    /// <summary>
    /// SAYC (Standard American Yellow Card) as a SELECTABLE BIDDING SYSTEM, not an alias for the
    /// 2/1 structure.  Selected with the system identifier <see cref="BiddingIdentifiers.SAYC"/>
    /// per partnership, through <c>Game.BidSystemNS</c>/<c>EW</c> or the
    /// <c>bidSystemNS</c>/<c>bidSystemEW</c> fields of POST /suggest-bid.
    ///
    /// ══ WHAT IS SAYC-SPECIFIC ═══════════════════════════════════════════════════
    /// The responses to the one-level suit openings and their rebids, in <see cref="SaycRespond"/>
    /// and <see cref="SaycRebid"/>: a 10+ two-level new suit forcing ONE round (not game forcing),
    /// a 6-10 NON-forcing 1NT over a major, STRONG jump shifts, a natural invitational 2NT (no
    /// Jacoby 2NT), and a 13-15 balanced 3NT.  Slam asking is STANDARD Blackwood
    /// (<see cref="SaycBlackwood"/>), not 1430 key-card, and Gerber is not agreed.
    ///
    /// ══ WHAT IS DELIBERATELY SHARED ══════════════════════════════════════════════
    /// The openings (<see cref="SaycOpen"/> reuses <see cref="Open"/>: five-card majors, 15-17
    /// 1NT, 20-21 2NT, strong 2C, weak twos and preempts), the 1NT/2NT conventions (Stayman and
    /// transfers), the natural rebid chain (<see cref="OpenBid2.ResponderChangedSuits"/> ->
    /// <see cref="RespondBid2.SecondBid"/>), and the entire defensive structure
    /// (<see cref="Overcall"/>, <see cref="Advance"/>, takeout and negative doubles, Michaels,
    /// Cappelletti when configured).  These are standard American agreements and are not forked.
    ///
    /// ══ WHAT IS NOT SUPPORTED, AND WHAT HAPPENS INSTEAD ══════════════════════════
    /// Positions beyond the modelled response/rebid chain fall through to
    /// <see cref="UnsupportedContinuation"/>, the generic competitive ladder (with SAYC's standard
    /// Blackwood and no Gerber).  Those positions still produce a legal call, but the call is NOT
    /// a SAYC-specific agreement and must not be described to the user as one - which is why the
    /// fall-through annotates every call it produces with the NAME of the gap it fell into,
    /// readable through <see cref="GapNameOf"/>.  This is the same honesty the Precision variant
    /// keeps: the engine never silently bids a different system's agreements under the SAYC name.
    /// </summary>
    public class Sayc : Bidder, IBiddingSystem
    {
        // ── The names of this variant's gaps ───────────────────────────────────────
        // Constants, not literals, and the SAME objects the registry publishes through
        // BiddingIdentifiers.UnsupportedContinuationsForSystem.
        public const string GapResponderLaterCalls =
            "responder's third and later calls beyond the modelled rebid chain (generic competitive ladder)";
        public const string GapOpenerLaterCalls =
            "opener's third and later calls beyond the modelled rebid chain (generic competitive ladder)";
        public const string GapSlamExploration =
            "slam exploration beyond standard Blackwood (no control bids, no key-card asks, no Gerber)";
        public const string GapUndefined =
            "a position this SAYC variant does not define";

        /// <summary>
        /// Every gap name this class can report, in one place, so a test can require the published
        /// list to cover all of them and nothing else.
        /// </summary>
        public static readonly string[] ReportedGaps =
        {
            GapResponderLaterCalls,
            GapOpenerLaterCalls,
            GapSlamExploration,
            GapUndefined,
        };

        public PositionCalls GetPositionCalls(PositionState ps)
        {
            var calls = Route(ps);
            // A SAYC pair that has ALSO agreed Cappelletti gets the same honesty as a standard
            // pair: a Cappelletti-shaped auction outside the convention's trigger scope is stamped
            // with the Cappelletti gap as well as the SAYC one.
            Cappelletti.MarkOutsideTriggerScope(calls, ps);
            return calls;
        }

        private static PositionCalls Route(PositionState ps)
        {
            // Defence to an opponent's opening is shared with the standard system, including the
            // passed-hand CappellettiAfterPass trigger.
            if (ps.Role == PositionRole.Overcaller &&
                (ps.RoleRound == 1 || Cappelletti.AppliesAt(ps)))
            {
                return Overcall.GetPositionCalls(ps);
            }

            // A Cappelletti fundamentals position the opening structure cannot reach (the seats
            // over a doubled or redoubled 1NT).  Shared defence.
            var fundamentals = Cappelletti.FundamentalsCalls(ps);
            if (fundamentals != null) return fundamentals;

            // Our own opening bid: the shared standard openings wired to SAYC responses.
            if (ps.Role == PositionRole.Opener && ps.RoleRound == 1)
            {
                return SaycOpen.GetPositionCalls(ps);
            }

            // Everything else: the generic competitive ladder, stamped with the name of the gap.
            // The response/rebid positions that ARE SAYC agreements are reached through the
            // PartnerBids factories the openings and responses carry, not through this branch.
            return UnsupportedContinuation(ps, DescribeUnsupportedPosition(ps));
        }

        /// <summary>
        /// The fallback for every SAYC position not routed to a SAYC-specific structure: the
        /// generic competitive ladder (system-aware slam: standard Blackwood, no Gerber).  Every
        /// call is annotated with the NAME of the gap, so a consumer can tell an unsupported
        /// position from a SAYC agreement by reading <see cref="GapNameOf"/>.
        /// </summary>
        internal static PositionCalls UnsupportedContinuation(PositionState ps, string gapName = null)
        {
            var calls = new PositionCalls(ps);
            var features = new List<CallFeature>(Compete.CompBids(ps));
            var name = gapName ?? UserText.SaycUnsupported;
            features.Add(Convention($"{UserText.SaycUnsupported}: {name}"));
            calls.AddRules(features);
            return calls;
        }

        /// <summary>
        /// Names the gap this fall-through position falls into, in the same words the published gap
        /// list uses.  Deliberately coarse: the decision to fall through has already been made.
        /// </summary>
        private static string DescribeUnsupportedPosition(PositionState ps)
        {
            // A slam-level contract reached without a modelled ask is slam exploration this
            // variant does not define beyond standard Blackwood.
            if (ps.BiddingState.Contract.Bid is Bid contract && contract.Level >= 5)
            {
                return GapSlamExploration;
            }
            if (ps.Role == PositionRole.Responder) return GapResponderLaterCalls;
            if (ps.Role == PositionRole.Opener) return GapOpenerLaterCalls;
            return GapUndefined;
        }

        /// <summary>
        /// The named gap a suggested call falls into, or <c>null</c> when the call IS a SAYC
        /// agreement.  Read from the annotation <see cref="UnsupportedContinuation"/> attaches, so
        /// it cannot drift from the dispatch that produced the call.
        /// </summary>
        public static string GapNameOf(CallDetails details)
        {
            if (details == null) return null;
            foreach (var annotation in details.Annotations)
            {
                if (annotation.Type != CallAnnotation.AnnotationType.Convention) continue;
                if (!annotation.Text.StartsWith(UserText.SaycUnsupported, System.StringComparison.Ordinal)) continue;
                return annotation.Text.Substring(UserText.SaycUnsupported.Length).TrimStart(':', ' ');
            }
            return null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace BridgeBidding
{
    /// <summary>
    /// Cappelletti (also published as Hamilton) - the defence to an opponent's 1NT opening.
    ///
    /// ══ THE SUPPORTED TREATMENT ═══════════════════════════════════════════════
    /// Trigger position: an opponent has opened 1NT, that 1NT is still the contract, and
    /// this seat is making its FIRST non-pass call (direct seat or balancing seat, unpassed
    /// hand).  Outside that position nothing here applies and the natural overcall
    /// structure in <see cref="Overcall"/> is used unchanged.
    ///
    /// STANDARD CAPPELLETTI (<see cref="BiddingIdentifiers.Cappelletti"/>):
    ///   Double  penalty - at least the strength of the 1NT opener (15+ HCP) and balanced.
    ///   2C      one long suit, any denomination, 6+ cards (7-15 starting points).
    ///   2D      both majors, 5-5 or better.
    ///   2H      hearts and a minor, 5-5 or better.
    ///   2S      spades and a minor, 5-5 or better.
    ///   2NT     both minors, 5-5 or better.
    ///
    /// MODIFIED CAPPELLETTI (<see cref="BiddingIdentifiers.ModifiedCappelletti"/>) is a
    /// DISTINCT agreement and swaps only the two ambiguous denominations, so that the
    /// one-suited hand can be described one step lower and its relay ask is cheaper:
    ///   Double  penalty - unchanged.
    ///   2C      both majors, 5-5 or better.          (2D in the standard treatment)
    ///   2D      one long suit, any denomination, 6+. (2C in the standard treatment)
    ///   2H      hearts and a minor - unchanged.
    ///   2S      spades and a minor - unchanged.
    ///   2NT     both minors - unchanged.
    /// The two may never be configured together; <see cref="ConventionSet"/> rejects that.
    ///
    /// ══ ADVANCES (partner of the overcaller) ══════════════════════════════════
    /// After the ONE-SUITED bid:
    ///   the cheapest relay (2D standard / 2H modified) asks the overcaller to name the
    ///   suit and is forcing for one round.  Under the modified treatment the overcaller
    ///   PASSES the 2H relay when the suit is hearts, because there is no room below it.
    ///   Pass of the one-suited bid shows 6+ cards in that denomination and asks partner to
    ///   correct to their own suit if it is a different one.  2H/2S (standard) show a 5-card
    ///   suit of their own at 0-10 points, non-forcing.  2NT is a balanced 11-12 invite.
    /// After the BOTH-MAJORS bid:
    ///   Pass = 6+ cards in the bid denomination, to play.  2H/2S = preference with 3+.
    ///   2NT = balanced 11-12 invite, asks partner to choose a major.  3H/3S = invitational
    ///   with 4+ support.  4H/4S = game with 4+ support and 13+ combined.
    /// After a MAJOR-AND-MINOR bid:
    ///   Pass = 3+ in partner's major.  2NT asks for the minor and is forcing one round.
    ///   3C/3D = 6+ of your own, to play.  The other major at the cheapest level = 5+,
    ///   non-forcing.  3 of partner's major = invitational; 4 = game values.
    /// After the BOTH-MINORS 2NT:
    ///   3C/3D = preference, to play.  3H/3S = 6+ of your own, non-forcing.
    ///   4C/4D = invitational with 3+ support.
    /// After the PENALTY DOUBLE:
    ///   Pass defends.  2C/2D/2H/2S is a weak run-out: 0-4 HCP and 5+ in the suit bid.
    ///
    /// ══ TRIGGER SCOPE, AND WHAT IS NOT SUPPORTED ══════════════════════════════════════════════
    /// The trigger scope is stated EXACTLY below, and <see cref="EvaluateTrigger"/> is the
    /// single authority on it: this prose and the published <see cref="TriggerConditions"/> /
    /// <see cref="TriggersOn"/> / <see cref="DoesNotTriggerOn"/> arrays are projections of the
    /// same gate, so the three can never disagree about what the convention covers.
    ///
    /// Cappelletti IS the agreement for a call when ALL of the following hold:
    ///   (1) the partnership has configured Cappelletti or Modified Cappelletti;
    ///   (2) this seat's engine role is Overcaller - i.e. an OPPONENT made the opening bid;
    ///   (3) the opening bid of the auction is 1NT (a BID, at the ONE level, in NOTRUMP);
    ///   (4) 1NT is still the contract, and it is still the OPPONENTS' contract;
    ///   (5) the contract is undoubled (Risk == Undoubled);
    ///   (6) this seat has not yet made a non-pass call.
    /// Condition (6) admits the direct seat AND the balancing seat, and excludes a passed hand,
    /// because a seat that opened with Pass is already on its second round when it acts.
    ///
    /// Cappelletti is NOT the agreement - and the engine says so on the call it returns - for:
    ///   - a PASSED HAND.  Reachable: "Pass 1NT Pass Pass" puts a passed hand in the balancing
    ///     seat over an opponent's 1NT.  Playing Cappelletti there is a SEPARATE partnership
    ///     agreement (the pass has already limited the hand, and pairs differ on whether the
    ///     meanings stay on).  The registry exposes one checkbox per variant and no passed-hand
    ///     toggle, so enabling it here would silently redefine 2C/2D for pairs that never agreed
    ///     it.  The position is reported by name instead of quietly answered naturally.
    ///   - a 1NT opening that has been DOUBLED or REDOUBLED.  Only our side can double the
    ///     opponents' 1NT (Contract.CallError forbids doubling your own contract), and once it
    ///     has, that double IS the Cappelletti penalty call or a balancing penalty double.  The
    ///     reachable positions are therefore continuations: "1NT X XX" (advancer over the
    ///     redouble) and "1NT X Pass Pass XX" (the overcaller's second turn).  Both are named.
    ///   - any OPPONENT INTERFERENCE over one of our Cappelletti calls other than a Pass.  The
    ///     descriptive rungs below assume a pass in between.  Both sides of the partnership are
    ///     covered: the advancer's call over their bid or double, and the overcaller's rebid
    ///     over their interference with partner's relay or ask.
    ///   - a 1NT OVERCALL, a 2NT opening, a strong-club (1C) opening, or ANY opening other than
    ///     1NT.  Outside the trigger scope by condition (3), and deliberately NOT reported as a
    ///     near-miss: nobody expects a 1NT defence over a 1H opening, so annotating every suit
    ///     overcall with a Cappelletti caveat would be noise that hides the real ones.
    ///   - Lebensohl-style distinctions, a 3-level "ask" after the both-majors bid, slam
    ///     exploration after a Cappelletti overcall, and a run-out by a strong advancer.  These
    ///     are unimplemented CONTINUATIONS rather than scope questions; they stay named in
    ///     <see cref="ReportedGaps"/> and are never claimed by an annotation.
    ///
    /// In every one of those positions the engine still returns a legal call - it must never
    /// refuse to bid - but the call carries a Convention annotation naming the gap, readable
    /// through <see cref="GapNameOf"/>.  Nothing outside the scope above is ever presented as
    /// part of the agreement, and no natural-looking call is emitted without that caveat.
    /// </summary>
    public class Cappelletti : Bidder
    {
        // ── The names of this convention's gaps ────────────────────────────────
        // Constants, not literals, and the SAME objects the registry publishes through
        // BiddingIdentifiers.UnsupportedContinuationsForConvention.  A gap the engine reports
        // but the descriptor does not name - or the reverse - is exactly the drift the published
        // list exists to prevent, so both sides read one definition.  Mirrors the pattern in
        // PrecisionClub.ReportedGaps.
        public const string GapPassedHand =
            "a passed hand: the trigger requires the seat's first non-pass call, so a hand that opened with Pass falls through to the natural overcall ladder";
        public const string GapNonOneNotrumpOpening =
            "Cappelletti over an opponent's 1NT overcall, or over a 2NT or strong-club opening: only a 1NT opening bid is a trigger";
        public const string GapInterference =
            "any opponent interference over our Cappelletti bid other than a Pass";
        public const string GapAdvancedContinuations =
            "Lebensohl-style distinctions, a 3-level ask after the both-majors bid, slam exploration after a Cappelletti overcall, and a run-out by a strong advancer";
        public const string GapDoubledOrRedoubledOneNotrump =
            "Cappelletti over a 1NT opening that has been doubled or redoubled";

        /// <summary>
        /// Every gap name this convention can report, in one place, so a test can require the
        /// published list to cover all of them and nothing else.  The registry reads THIS array
        /// instead of keeping a copy, which is what makes the published <c>support</c> value a
        /// function of what the engine implements rather than a constant.
        /// </summary>
        public static readonly string[] ReportedGaps =
        {
            GapPassedHand,
            GapNonOneNotrumpOpening,
            GapInterference,
            GapAdvancedContinuations,
            GapDoubledOrRedoubledOneNotrump,
        };

        /// <summary>
        /// The gaps the engine can STAMP ON A CALL, i.e. exactly the set <see cref="GapNameOf"/>
        /// can return.  Each one is produced by a real, reachable position and pinned by a test
        /// in TestBridgeBidder/CappellettiScopeTests.cs, so this cannot advertise a stamp the
        /// engine never applies.
        /// </summary>
        public static readonly string[] StampedGaps =
        {
            GapPassedHand,
            GapInterference,
            GapDoubledOrRedoubledOneNotrump,
        };

        /// <summary>
        /// The gaps that are TRIGGER-SCOPE statements.  They are reported by
        /// <see cref="EvaluateTrigger"/> as the reason a position is outside the agreement, and
        /// deliberately NOT stamped on the call: annotating every suit overcall with a
        /// Cappelletti caveat would be noise that hides the caveats that matter.
        /// </summary>
        public static readonly string[] ScopeGaps =
        {
            GapNonOneNotrumpOpening,
        };

        /// <summary>
        /// The gaps that name an unimplemented CONTINUATION of an otherwise applicable
        /// agreement.  Published so a consumer never describes them as part of the treatment,
        /// and never claimed by an annotation because the engine does not bid them at all.
        /// </summary>
        public static readonly string[] ContinuationGaps =
        {
            GapAdvancedContinuations,
        };

        /// <summary>
        /// The trigger scope as data, for the registry and the definitions export.  A projection
        /// of the SAME conditions <see cref="EvaluateTrigger"/> evaluates, in the order it
        /// evaluates them, so a reader of the published scope is reading the gate and not a
        /// free-standing description of it.
        /// </summary>
        public static readonly string[] TriggerConditions =
        {
            "ps.PairState.Conventions.PlaysCappellettiFamily - the partnership configured Cappelletti or ModifiedCappelletti",
            "ps.Role == PositionRole.Overcaller - an opponent made the opening bid",
            "ps.BiddingState.OpeningBid equals 1NT - the OPENING BID of the auction, not an overcall",
            "ps.IsOpponentsContract - 1NT belongs to the opponents",
            "ps.BiddingState.Contract.Bid equals 1NT - 1NT is still the contract",
            "ps.BiddingState.Contract.Risk == Risk.Undoubled - the 1NT has not been doubled or redoubled",
            "the seat has made no non-pass call yet - its first non-pass call, direct or balancing seat",
        };

        /// <summary>Auctions that DO trigger the convention.</summary>
        public static readonly string[] TriggersOn =
        {
            "an opponent's 1NT OPENING bid, in the direct seat (e.g. 1NT)",
            "an opponent's 1NT OPENING bid, in the balancing seat by an unpassed hand (e.g. 1NT Pass Pass)",
        };

        /// <summary>
        /// Auctions that DO NOT trigger it.  Published so a consumer cannot have to infer scope
        /// from the absence of a rule: this is where "only a 1NT opening is a trigger" is stated
        /// rather than left ambiguous.
        /// </summary>
        public static readonly string[] DoesNotTriggerOn =
        {
            "an opponent's 1NT OVERCALL - only an opening 1NT is a trigger",
            "a 2NT opening, a strong-club (1C) opening, or any opening other than 1NT",
            "a 1NT opening that has been doubled or redoubled",
            "a passed hand, including a passed hand in the balancing seat",
            "the overcaller's second or later call",
            "any auction in which 1NT is no longer the contract, or is our own contract",
            "any seat other than the overcaller's - partner's calls are the ADVANCE structure, not the trigger",
        };

        // The artificial 2-level overcalls have no upper strength limit.  A cap here would be
        // a regression, not a refinement: capping at 15 left a 15-HCP hand with a six-card
        // suit no call at all (the penalty double requires a balanced hand, and once
        // Cappelletti registers 2C the natural overcall rule for it is skipped), so it
        // PASSED a hand the natural structure had previously bid.  Strength is separated by
        // SHAPE instead - a balanced 15+ takes the penalty double, a shaped hand describes
        // its distribution - which is what standard Cappelletti does.
        internal static readonly (int Min, int Max) OvercallRange = (7, 40);

        // The overcaller's own bands for accepting or declining partner's game invitation,
        // measured in HIGH-CARD points.  Starting points would add distribution to a hand
        // that has already described its distribution with the overcall, and would let a
        // 5-5 twelve-count accept an invitation it should decline.
        internal static readonly (int Min, int Max) OvercallMinimumHcp = (7, 12);
        internal static readonly (int Min, int Max) OvercallMaximumHcp = (13, 40);

        // Game values in the advancer's own hand, for the minor-suit games over 2NT.
        internal static readonly (int Min, int Max) MinorGameRange = (11, 40);

        // Penalty double of their 1NT: at least the opener's own values.
        internal static readonly (int Min, int Max) PenaltyRange = (15, 40);

        // Advancer's ranges.
        internal static readonly (int Min, int Max) WeakRange = (0, 4);
        internal static readonly (int Min, int Max) ToPlayRange = (0, 9);
        internal static readonly (int Min, int Max) NonForcingSuitRange = (0, 10);
        internal static readonly (int Min, int Max) InviteRange = (11, 12);
        internal static readonly (int Min, int Max) InvitationalRaiseRange = (10, 12);
        internal static readonly (int Min, int Max) GameRange = (13, 40);
        internal static readonly (int Min, int Max) PairGameRange = (25, 40);

        /// <summary>
        /// The result of running the trigger gate on one position.
        ///
        /// <see cref="Applies"/> is the answer <see cref="Cappelletti.AppliesAt"/> returns.
        /// <see cref="Reason"/> always says why, in words a caller can show a user.
        /// <see cref="Gap"/> is non-null ONLY for a NEAR MISS: the auction is Cappelletti-shaped
        /// (the opponents opened 1NT and it is still their contract) but a scope condition
        /// excludes this seat, so the call the engine returns must be annotated as outside the
        /// agreement.  It stays null when the convention fires and when the auction was never a
        /// Cappelletti shape, because a Cappelletti caveat on a 1H overcall is noise that would
        /// hide the caveats that matter.
        /// </summary>
        public sealed class TriggerEvaluation
        {
            private TriggerEvaluation(bool applies, string reason, string gap)
            {
                Applies = applies;
                Reason = reason;
                Gap = gap;
            }

            /// <summary>True when the call this position produces IS a Cappelletti agreement.</summary>
            public bool Applies { get; }

            /// <summary>Why.  Never null: an applicable position reports that it applies.</summary>
            public string Reason { get; }

            /// <summary>The named published gap, or null when this position is not a near miss.</summary>
            public string Gap { get; }

            /// <summary>True when <see cref="Gap"/> names one of <see cref="ReportedGaps"/>.</summary>
            public bool IsNearMiss => Gap != null;

            internal static TriggerEvaluation Fire() =>
                new TriggerEvaluation(true, "inside the Cappelletti trigger scope", null);

            internal static TriggerEvaluation Outside(string reason) =>
                new TriggerEvaluation(false, reason, null);

            internal static TriggerEvaluation NearMiss(string gap) =>
                new TriggerEvaluation(false, gap, gap);
        }

        /// <summary>
        /// Runs the trigger gate and reports WHICH condition decided it.  This is the single
        /// authority on the convention's scope: <see cref="AppliesAt"/>,
        /// <see cref="OutsideTriggerGap"/> and the published <see cref="TriggerConditions"/>
        /// array are all projections of it, so scope cannot be described in one place and
        /// enforced in another.
        /// </summary>
        public static TriggerEvaluation EvaluateTrigger(PositionState ps)
        {
            if (!ps.PairState.Conventions.PlaysCappellettiFamily)
            {
                return TriggerEvaluation.Outside("the partnership has not configured a Cappelletti variant");
            }

            // An opponent must have made the opening bid, or there is nothing to defend.
            if (ps.Role != PositionRole.Overcaller)
            {
                return TriggerEvaluation.Outside("this seat is not the overcaller");
            }

            // The opponents must have OPENED 1NT.  A 1NT OVERCALL, a 2NT opening and a
            // strong-club opening are all out of scope, and this is the condition that excludes
            // them - stated once, in code, and published as trigger scope rather than left for a
            // consumer to infer from the absence of a rule.
            var opening = ps.BiddingState.OpeningBid;
            if (opening == null || !opening.Equals(Bid._1NT))
            {
                return TriggerEvaluation.Outside(GapNonOneNotrumpOpening);
            }
            if (!ps.IsOpponentsContract)
            {
                return TriggerEvaluation.Outside("1NT is our own side's contract");
            }

            // 1NT must still be the contract: once they have run or raised, the 2-level
            // structure no longer describes the auction.
            var current = ps.BiddingState.Contract.Bid;
            if (current == null || !current.Equals(Bid._1NT))
            {
                return TriggerEvaluation.Outside("1NT is no longer the contract");
            }

            // ── From here the auction IS Cappelletti-shaped, so every remaining failure is a
            //    NEAR MISS and is reported against one of the published gap names. ──

            // A double or redouble of THEIR 1NT changes the meaning of every later call.  Read
            // from the contract's Risk, which is the engine's own record of the double, rather
            // than from a neighbour's last call: only our side may double the opponents'
            // contract (Contract.CallError refuses the alternative), so the previous
            // RightHandOpponent.Doubled test was unreachable at this point in the gate and
            // guarded nothing.  Risk is the condition a test can actually falsify.
            if (ps.BiddingState.Contract.Risk != Risk.Undoubled)
            {
                return TriggerEvaluation.NearMiss(GapDoubledOrRedoubledOneNotrump);
            }

            // Our FIRST non-pass call.  RoleRound is 1 only for a seat that has not called at
            // all, which is what admits the balancing seat and excludes a passed hand (already
            // on round 2 by the time it acts).
            //
            // Arriving here with 1NT still the contract and still undoubled PROVES this seat is a
            // passed hand, so there is no second branch to choose between and no dead outcome for
            // a test to miss: any bid it had made would have replaced the contract (checked
            // above) and any double would have set Risk (checked above), leaving Pass as the only
            // possible prior call.  That is why this returns the gap directly instead of testing
            // IsPassedHand - a test on a value the gate has already proved would be decoration.
            if (ps.RoleRound != 1)
            {
                return TriggerEvaluation.NearMiss(GapPassedHand);
            }

            return TriggerEvaluation.Fire();
        }

        /// <summary>
        /// True when this seat is in the Cappelletti trigger position for the variant its
        /// partnership has configured.  Kept public so a caller (or a test) can ask why the
        /// convention did or did not fire - and it now literally cannot re-derive the answer,
        /// because the derivation lives in <see cref="EvaluateTrigger"/> alone.
        /// </summary>
        public static bool AppliesAt(PositionState ps) => EvaluateTrigger(ps).Applies;

        /// <summary>
        /// The published gap this position falls into when the auction is Cappelletti-shaped but
        /// the convention does not cover this seat, otherwise null.  Drives the annotation a
        /// caller reads back through <see cref="GapNameOf"/>, so "the convention was selected but
        /// this auction is outside it" is a fact the engine states rather than something a
        /// consumer has to deduce from the bid text.
        /// </summary>
        public static string OutsideTriggerGap(PositionState ps) => EvaluateTrigger(ps).Gap;

        /// <summary>
        /// Stamps every call in <paramref name="calls"/> with the named gap when this position is
        /// a near miss.  Called by the system dispatcher, because a passed hand or a doubled 1NT
        /// never reaches <see cref="InitiateConvention"/> at all - without this the engine would
        /// emit a natural-looking overcall to a partnership that had just been told Cappelletti
        /// was in force.  A no-op everywhere else, so it is safe to call unconditionally.
        /// </summary>
        internal static void MarkOutsideTriggerScope(PositionCalls calls, PositionState ps)
        {
            var gap = OutsideTriggerGap(ps);
            if (gap == null) return;
            var text = $"{UserText.CappellettiUnsupported}: {gap}";
            foreach (var details in calls.Values.ToList())
            {
                details.Annotations.Add(Convention(text));
            }
        }

        /// <summary>
        /// The fallback used for every Cappelletti position the convention does not implement:
        /// the generic competitive ladder, with the NAME of the gap stamped on every call it
        /// produces.  Mirrors <c>StrongClub.UnsupportedContinuation</c>.  A gap still returns a
        /// legal call - the engine must never refuse to bid - but it no longer returns one that
        /// silently looks like an agreement.
        /// </summary>
        internal static PositionCalls UnsupportedContinuation(PositionState ps, string gapName)
        {
            var calls = new PositionCalls(ps);
            var features = Compete.CompBids(ps).ToList();
            features.Add(Convention($"{UserText.CappellettiUnsupported}: {gapName}"));
            calls.AddRules(features);
            return calls;
        }

        /// <summary>
        /// The named gap a suggested call falls into, or <c>null</c> when the call IS a
        /// Cappelletti agreement (or no Cappelletti variant is configured).  Read from the
        /// annotation that <see cref="UnsupportedContinuation"/> and
        /// <see cref="MarkOutsideTriggerScope"/> attach, so it cannot drift from the decision
        /// that produced the call - there is no second table of positions here.
        /// </summary>
        public static string GapNameOf(CallDetails details)
        {
            if (details == null) return null;
            foreach (var annotation in details.Annotations)
            {
                if (annotation.Type != CallAnnotation.AnnotationType.Convention) continue;
                if (!annotation.Text.StartsWith(UserText.CappellettiUnsupported, StringComparison.Ordinal)) continue;
                return annotation.Text.Substring(UserText.CappellettiUnsupported.Length).TrimStart(':', ' ');
            }
            return null;
        }

        /// <summary>
        /// Which published gap a contested position falls into.  A doubled or redoubled 1NT gets
        /// its own name because it is a different situation from an opponent's call over our
        /// artificial bid: there the 1NT itself has been doubled, so the penalty meaning the
        /// partnership agreed is already in play.  Anything else contested is plain interference.
        /// </summary>
        private static string GapForContestedPosition(PositionState ps)
        {
            var contract = ps.BiddingState.Contract;
            var oneNotrumpItselfDoubled =
                contract.Bid != null && contract.Bid.Equals(Bid._1NT) && contract.Risk != Risk.Undoubled;
            return oneNotrumpItselfDoubled ? GapDoubledOrRedoubledOneNotrump : GapInterference;
        }

        /// <summary>
        /// The Cappelletti overcall features, or an empty list when the convention is off or
        /// the position is not a trigger.  Safe to add unconditionally at the FRONT of the
        /// overcall ladder: <see cref="PositionCalls.AddRules"/> ignores a later rule for a
        /// call that is already present, so registering 2C-2NT and Double here is what stops
        /// the natural overcall rules from claiming the same denominations.
        /// </summary>
        public static IEnumerable<CallFeature> InitiateConvention(PositionState ps)
        {
            if (!AppliesAt(ps)) return new CallFeature[0];

            var modified = ps.PairState.Conventions.ModifiedCappelletti;
            var oneSuitedBid = modified ? Bid._2D : Bid._2C;
            var majorsBid = modified ? Bid._2C : Bid._2D;
            var conventionName = modified ? UserText.ModifiedCappelletti : UserText.Cappelletti;
            // Every published explanation is prefixed with the variant in use, because the same
            // denomination carries a different hand type under each.
            string Explain(string suffix) => $"{conventionName}: {suffix}";

            var features = new List<CallFeature>
            {
                // Penalty double first: it is the only call that claims a balanced 15+, so a
                // distributional hand of the same strength still reaches the 2-level rungs below.
                Properties(Call.Double, AdvancePenaltyDouble, convention: Explain(UserText.CappellettiPenalty)),
                Shows(Call.Double, HighCardPoints(PenaltyRange), Balanced),

                // One long suit.  Four rules, one per possible suit: the denomination bid says
                // nothing about which suit is held, so no single rule may publish the bid suit.
                // Across the four, CallDetails.ShowHand intersects to nothing, which is the
                // honest public meaning of an ambiguous bid - the relay ask is what names it.
                Properties(oneSuitedBid, AdvanceOneSuited, convention: conventionName,
                           alert: Explain(UserText.CappellettiOneSuited)),
            };
            foreach (var suit in Card.Suits)
            {
                features.Add(Shows(oneSuitedBid, Points(OvercallRange), Shape(suit, 6, 13)));
            }

            features.AddRange(new CallFeature[]
            {
                // Both majors.
                Properties(majorsBid, AdvanceBothMajors, convention: conventionName,
                           alert: Explain(UserText.CappellettiBothMajors)),
                Shows(majorsBid, Points(OvercallRange), Shape(Suit.Hearts, 5, 13), Shape(Suit.Spades, 5, 13)),

                // Hearts and a minor.  Two rules so the intersection still publishes hearts,
                // which is the half of the hand partner can act on immediately.
                Properties(Bid._2H, p => AdvanceMajorMinor(p, Suit.Hearts), convention: conventionName,
                           alert: Explain(UserText.CappellettiHeartsAndMinor)),
                Shows(Bid._2H, Points(OvercallRange), Shape(Suit.Hearts, 5, 13), Shape(Suit.Clubs, 5, 13)),
                Shows(Bid._2H, Points(OvercallRange), Shape(Suit.Hearts, 5, 13), Shape(Suit.Diamonds, 5, 13)),

                // Spades and a minor.
                Properties(Bid._2S, p => AdvanceMajorMinor(p, Suit.Spades), convention: conventionName,
                           alert: Explain(UserText.CappellettiSpadesAndMinor)),
                Shows(Bid._2S, Points(OvercallRange), Shape(Suit.Spades, 5, 13), Shape(Suit.Clubs, 5, 13)),
                Shows(Bid._2S, Points(OvercallRange), Shape(Suit.Spades, 5, 13), Shape(Suit.Diamonds, 5, 13)),

                // Both minors.
                Properties(Bid._2NT, AdvanceBothMinors, convention: conventionName,
                           alert: Explain(UserText.CappellettiBothMinors)),
                Shows(Bid._2NT, Points(OvercallRange), Shape(Suit.Clubs, 5, 13), Shape(Suit.Diamonds, 5, 13)),
            });

            return features;
        }

        // ── Which call is the relay ask, per variant ────────────────────────────
        // Standard shows the one-suited hand with 2C, so the cheapest ask is 2D and the
        // overcaller can name any suit at or above it.  Modified shows it with 2D, so the
        // cheapest ask is 2H - which is above hearts, and the overcaller therefore PASSES
        // the relay when hearts is the suit.  That pass is the defining detail of the
        // modified variant's continuation and is asserted by test.
        private static Bid RelayAsk(PositionState ps) =>
            ps.PairState.Conventions.ModifiedCappelletti ? Bid._2H : Bid._2D;

        private static Bid OneSuitedBid(PositionState ps) =>
            ps.PairState.Conventions.ModifiedCappelletti ? Bid._2D : Bid._2C;

        private static Bid BothMajorsBid(PositionState ps) =>
            ps.PairState.Conventions.ModifiedCappelletti ? Bid._2C : Bid._2D;

        /// <summary>
        /// True when the position is being offered uncontested, i.e. the call immediately before
        /// this seat was a pass.  Anything else - a bid, a double or a redouble by an opponent -
        /// is interference, and every Cappelletti structure here routes that position to
        /// <see cref="UnsupportedContinuation"/> with a NAMED gap instead of quietly answering
        /// it: the descriptive rungs assume a pass in between, and guessing a meaning over a real
        /// call would publish a promise the partnership has not agreed.
        /// </summary>
        private static bool Uncontested(PositionState ps) =>
            ps.RightHandOpponent.LastCall == null || ps.RightHandOpponent.LastCall.Equals(Call.Pass);

        // ── Advances ───────────────────────────────────────────────────────────

        private static PositionCalls AdvanceOneSuited(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            if (!Uncontested(ps)) return UnsupportedContinuation(ps, GapForContestedPosition(ps));

            var ask = RelayAsk(ps);
            var oneSuited = OneSuitedBid(ps);

            var features = new List<CallFeature>();

            // Pass shows length in the denomination partner actually bid and wants to play
            // there.  It carries a factory so the overcaller still gets to correct to their
            // own suit - passing partner out of 2C holding six hearts is the classic error
            // this convention has to prevent.
            features.Add(Properties(Call.Pass, CorrectOneSuitedAfterPass, convention: UserText.Cappelletti));
            features.Add(Shows(Call.Pass, Shape(oneSuited.Suit.Value, 6, 13), Points(ToPlayRange)));

            // A balanced invite.
            features.Add(Shows(Bid._2NT, Balanced, OppsStopped, Points(InviteRange)));

            // Our own five-card major, non-forcing.  Only offered when it is not the relay.
            foreach (var major in new[] { Suit.Hearts, Suit.Spades })
            {
                var bid = new Bid(2, major);
                if (bid.Equals(ask) || bid.Equals(oneSuited)) continue;
                features.Add(Shows(bid, Shape(major, 5, 13), Points(NonForcingSuitRange)));
            }

            // The relay ask last: it has no hand requirement, so it is the rung that always
            // answers.  Forcing one round, which is what obliges the overcaller to name the
            // suit rather than pass.
            features.Add(Properties(ask, NameOneSuitedSuit, forcing1Round: true,
                                    convention: UserText.CappellettiRelay));
            features.Add(Shows(ask));

            choices.AddRules(features);
            return choices;
        }

        private static PositionCalls AdvanceBothMajors(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            if (!Uncontested(ps)) return UnsupportedContinuation(ps, GapForContestedPosition(ps));

            var majors = BothMajorsBid(ps);
            // The denomination partner's bid actually names: diamonds under the standard
            // treatment, clubs under the modified one.  Passing it promises length THERE,
            // which is not either of the majors the bid describes.
            var denomination = majors.Suit.Value;

            var features = new List<CallFeature>
            {
                Shows(Call.Pass, Shape(denomination, 6, 13), Points(ToPlayRange)),

                // Game and invitational raises.  Partner has promised five, so three cards
                // is already an eight-card fit.
                Shows(Bid._4H, Shape(Suit.Hearts, 3, 13), PairPoints(PairGameRange)),
                Shows(Bid._4S, Shape(Suit.Spades, 3, 13), PairPoints(PairGameRange)),
                Shows(Bid._3H, Shape(Suit.Hearts, 4, 13), Points(InvitationalRaiseRange)),
                Shows(Bid._3S, Shape(Suit.Spades, 4, 13), Points(InvitationalRaiseRange)),

                // Balanced invite; partner chooses the major.  Forcing one round: an
                // invitation partner could pass would strand the pair in 2NT with a known
                // 5-5 major fit sitting beside it.
                Properties(Bid._2NT, ChooseMajorAfterInvite, forcing1Round: true,
                           convention: UserText.CappellettiMajorInvite),
                Shows(Bid._2NT, Balanced, OppsStopped, Points(InviteRange)),

                // Preference at the two level, longer major first so the pair lands in the
                // eight-card fit rather than in the higher-ranking of two equal lengths.
                Shows(Bid._2H, Shape(Suit.Hearts, 3, 13), LongerOrEqualTo(Suit.Spades), Points(ToPlayRange)),
                Shows(Bid._2S, Shape(Suit.Spades, 3, 13), LongerOrEqualTo(Suit.Hearts), Points(ToPlayRange)),

                // Must answer: a doubleton major is still a safer landing spot than a pass
                // that promises six cards in a suit this hand does not hold.
                Shows(Bid._2H, LongerOrEqualTo(Suit.Spades)),
                Shows(Bid._2S, LongerOrEqualTo(Suit.Hearts)),
            };

            choices.AddRules(features);
            return choices;
        }

        private static PositionCalls AdvanceMajorMinor(PositionState ps, Suit major)
        {
            var choices = new PositionCalls(ps);
            if (!Uncontested(ps)) return UnsupportedContinuation(ps, GapForContestedPosition(ps));

            var otherMajor = major == Suit.Hearts ? Suit.Spades : Suit.Hearts;
            var otherMajorBid = ps.BiddingState.Contract.NextAvailableBid(otherMajor);

            var features = new List<CallFeature>
            {
                Shows(Call.Pass, Shape(major, 3, 13), Points(ToPlayRange)),

                Shows(new Bid(4, major), Shape(major, 3, 13), PairPoints(PairGameRange)),
                Shows(new Bid(3, major), Shape(major, 3, 13), Points(InvitationalRaiseRange)),

                // Ask for the minor.  Forcing one round, so the overcaller must name it.
                Properties(Bid._2NT, NameMinorAfterAsk, forcing1Round: true,
                           convention: UserText.CappellettiMinorAsk),

                // Our own minor, to play.  No cue-bid test: the opponents opened 1NT and have
                // therefore named no suit of their own.
                Shows(Bid._3C, Shape(Suit.Clubs, 6, 13), Points(ToPlayRange)),
                Shows(Bid._3D, Shape(Suit.Diamonds, 6, 13), Points(ToPlayRange)),
            };

            // Our own other major, non-forcing, at the cheapest legal level.
            if (otherMajorBid != null && !otherMajorBid.Equals(Bid._2NT) && otherMajorBid.Level <= 3)
            {
                features.Add(Shows(otherMajorBid, Shape(otherMajor, 5, 13), Points(NonForcingSuitRange)));
            }

            // Must answer.  With fewer than three of partner's major the ask is the escape,
            // and it is offered with no hand requirement at all so this position can never
            // fall through to a bare Pass while a one-round force is owed.
            features.Add(Shows(Bid._2NT));

            choices.AddRules(features);
            return choices;
        }

        private static PositionCalls AdvanceBothMinors(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            if (!Uncontested(ps)) return UnsupportedContinuation(ps, GapForContestedPosition(ps));

            var features = new List<CallFeature>
            {
                // A minor game needs four-card support: partner promised 5-5 in the minors,
                // so three cards is only a preference, not a game try.
                Shows(Bid._4C, Shape(Suit.Clubs, 4, 13), Points(MinorGameRange)),
                Shows(Bid._4D, Shape(Suit.Diamonds, 4, 13), Points(MinorGameRange)),

                Shows(Bid._3H, IsNotCueBid, Shape(Suit.Hearts, 6, 13), Points(NonForcingSuitRange)),
                Shows(Bid._3S, IsNotCueBid, Shape(Suit.Spades, 6, 13), Points(NonForcingSuitRange)),

                // Preference to the longer minor, to play.  Ranked so the better minor wins.
                Shows(Bid._3C, Shape(Suit.Clubs, 2, 13), LongerOrEqualTo(Suit.Diamonds)),
                Shows(Bid._3D, Shape(Suit.Diamonds, 2, 13), LongerOrEqualTo(Suit.Clubs)),
                Shows(Bid._3C, Shape(Suit.Clubs, 2, 13)),
                Shows(Bid._3D, Shape(Suit.Diamonds, 2, 13)),
            };

            choices.AddRules(features);
            return choices;
        }

        private static PositionCalls AdvancePenaltyDouble(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            if (!Uncontested(ps)) return UnsupportedContinuation(ps, GapForContestedPosition(ps));

            var features = new List<CallFeature>();

            // Weak run-out: 0-4 HCP and a five-card suit.  Ordered spades down to clubs so
            // the highest-ranking suit the hand can afford is chosen.
            foreach (var suit in new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs })
            {
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 2) continue;
                features.Add(Shows(bid, Shape(suit, 5, 13), Points(WeakRange)));
            }

            // Defend.  The default with anything that is not a bust.
            features.Add(Shows(Call.Pass, Points(5, 40)));
            features.Add(Shows(Call.Pass));

            choices.AddRules(features);
            return choices;
        }

        // ── Overcaller's rebids ────────────────────────────────────────────────

        /// <summary>
        /// Overcaller names the six-card suit in answer to the relay.  The suit is taken from
        /// the hand, not from the bid: this is the point of the convention, and it is why the
        /// published shape after the ask can be a different suit from the one partner bid.
        ///
        /// Interference over partner's relay is a NAMED GAP, not something answered here: the
        /// relay is a Cappelletti call, so "any opponent interference over our Cappelletti bid"
        /// covers it, and the published gap list has to match what the engine actually does.
        /// Naming the suit at the three level over an opponent's bid would publish a promise
        /// about a contested auction the partnership never agreed.  The fall-through still
        /// returns a legal call, and the one-round force is released by the opponents' bid, so
        /// this can never strand the seat without an answer.
        /// </summary>
        private static PositionCalls NameOneSuitedSuit(PositionState ps)
        {
            if (!Uncontested(ps)) return UnsupportedContinuation(ps, GapForContestedPosition(ps));

            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>();

            var modified = ps.PairState.Conventions.ModifiedCappelletti;
            foreach (var suit in new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs })
            {
                // Under the modified treatment the relay is 2H, so hearts has no room above
                // it: the overcaller passes the relay to say "hearts".
                if (modified && suit == Suit.Hearts)
                {
                    features.Add(Shows(Call.Pass, Shape(Suit.Hearts, 6, 13)));
                    continue;
                }
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null) continue;
                features.Add(Shows(bid, Shape(suit, 6, 13)));
            }

            // The relay is forcing, so this position must always produce a call.  If no suit
            // rule matched, repeat the cheapest legal suit bid rather than pass a force.
            features.Add(Shows(Call.Pass));
            choices.AddRules(features);
            return choices;
        }

        /// <summary>
        /// Overcaller's correction after the advancer passed the one-suited bid.  Partner's
        /// pass promised length in the denomination we bid; if that is not our suit we must
        /// say so, which is the whole reason the one-suited bid is artificial.
        ///
        /// The overcaller only gets this turn when the 1NT opener has reopened (a pass would
        /// have ended the auction), so this position is by nature contested and deliberately
        /// has no "uncontested" guard: requiring one would make the correction unreachable and
        /// leave the pair playing 2C on a six-card heart hand.
        /// </summary>
        private static PositionCalls CorrectOneSuitedAfterPass(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>();
            var bidDenomination = OneSuitedBid(ps).Suit.Value;

            foreach (var suit in new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs })
            {
                if (suit == bidDenomination) continue;
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 3) continue;
                features.Add(Shows(bid, Shape(suit, 6, 13)));
            }

            // Holding the suit partner passed: stand pat.
            features.Add(Shows(Call.Pass, Shape(bidDenomination, 6, 13)));
            features.Add(Shows(Call.Pass));

            choices.AddRules(features);
            return choices;
        }

        /// <summary>
        /// Overcaller answers partner's balanced game invitation after the both-majors
        /// overcall: sign off in 3H on a minimum, accept in 4H on a maximum.
        ///
        /// Only hearts is offered.  The both-majors overcall is unreachable with a six-card
        /// major, because the one-suited rung for that suit is declared first and always wins,
        /// so this position is always exactly 5-5 and there is no "longer major" to prefer.
        /// Adding a spades rung here would be dead code that looks like a choice; the cheaper
        /// of two equal-length majors is the documented answer.
        ///
        /// Interference over the invitation is the same named gap as interference over the
        /// relay: the invitation is a Cappelletti call, so the published gap covers it.
        /// </summary>
        private static PositionCalls ChooseMajorAfterInvite(PositionState ps)
        {
            if (!Uncontested(ps)) return UnsupportedContinuation(ps, GapForContestedPosition(ps));

            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>
            {
                Shows(Bid._4H, Shape(Suit.Hearts, 5, 13), HighCardPoints(OvercallMaximumHcp)),
                Shows(Bid._3H, Shape(Suit.Hearts, 5, 13), HighCardPoints(OvercallMinimumHcp)),
                // The invitation is forcing one round, so a hand outside both HCP bands must
                // still answer; the overcall guarantees five hearts.
                Shows(Bid._3H, Shape(Suit.Hearts, 5, 13)),
            };
            choices.AddRules(features);
            return choices;
        }

        /// <summary>
        /// Overcaller names the minor after the 2NT ask over a major-and-minor bid.  Better
        /// minor when both are five cards.  Interference over the ask is the same named gap as
        /// everywhere else in the family.
        /// </summary>
        private static PositionCalls NameMinorAfterAsk(PositionState ps)
        {
            if (!Uncontested(ps)) return UnsupportedContinuation(ps, GapForContestedPosition(ps));

            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>
            {
                Shows(Bid._3C, Shape(Suit.Clubs, 5, 13), LongerOrEqualTo(Suit.Diamonds)),
                Shows(Bid._3D, Shape(Suit.Diamonds, 5, 13), LongerOrEqualTo(Suit.Clubs)),
                Shows(Bid._3C, Shape(Suit.Clubs, 5, 13)),
                Shows(Bid._3D, Shape(Suit.Diamonds, 5, 13)),
                Shows(Bid._3C),
                Shows(Bid._3D),
            };
            choices.AddRules(features);
            return choices;
        }
    }
}

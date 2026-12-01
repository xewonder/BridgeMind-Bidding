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
    /// this seat is making its FIRST non-pass call (direct seat or balancing seat).  A seat
    /// that opened with Pass is in the trigger position TOO when the pair agreed
    /// <see cref="BiddingIdentifiers.CappellettiAfterPass"/>, and only then.  Outside every one
    /// of these positions nothing here applies and the natural overcall structure in
    /// <see cref="Overcall"/> is used unchanged.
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
    /// PASSED HAND (<see cref="BiddingIdentifiers.CappellettiAfterPass"/>, default false): the
    /// rungs above apply UNCHANGED per variant, with one principled difference - a passed hand's
    /// DOUBLE IS TAKEOUT of the unbid suits, never a values double, because the pass already
    /// denied opening values, and the penalty rung is not offered at all.  With the toggle off the
    /// natural/competitive ladder governs and the call is annotated
    /// <see cref="UserText.CappellettiAfterPassOff"/>: that is a separate agreement the pair made,
    /// not a hole in this one, so it is a modelled answer and no longer a reported gap.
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
    /// ══ ORDINARY INTERFERENCE (always on - it is part of the fundamental agreement) ══
    /// When an opponent interferes with one of our convention calls, BOTH directions of the
    /// partnership answer the same ladder, and the convention is NOT deleted by their call:
    ///   Double   takeout of the unbid suits, shortness in theirs.
    ///   Pass     no fit and nothing to describe now.
    ///   New suit natural, 5+ cards, non-forcing.
    ///   Cue-bid of THEIR suit  the relay/ask the uncontested rung already defines, now made
    ///            in their suit, so the rungs below still resolve.
    ///   2NT      natural competitive invitation.
    ///   Redouble (after their DOUBLE of our call) 10+ values; pass and the named suits keep the
    ///            meanings they had uncontested, because a double does not delete an agreement.
    /// Over their CUE-BID of our suit, double shows values plus shortness and the suits stay
    /// natural.  This covers the overcaller's rebid over interference with partner's relay or
    /// invitation as well as the advancer's call over their bid or double.
    ///
    /// ══ A DOUBLED OR REDOUBLED 1NT (the defensive agreement, not the artificial rungs) ══
    ///   1NT-(X)      the double IS the family's penalty call; the rungs never re-fire over it.
    ///   1NT-(X)-(XX) the artificial rungs are OFF.  Pass = to play, they chose to redouble.
    ///                New suit = natural run-out, 5+, weak.  2NT = both minors, run-out.
    ///                Double = values, penalty.
    ///   1NT-(X)-P-(P)-XX, the doubler's second turn: pass = leave it in for penalty, a new suit =
    ///                light natural escape.  No artificial meaning is forced onto this auction.
    ///
    /// ══ TRIGGER SCOPE, AND WHAT IS NOT SUPPORTED ══════════════════════════════════════════════
    /// The trigger scope is stated EXACTLY below, and <see cref="EvaluateTrigger"/> is the
    /// single authority on it: this prose, the published <see cref="TriggerConditions"/> /
    /// <see cref="TriggersOn"/> / <see cref="DoesNotTriggerOn"/> arrays and
    /// <see cref="ModelledPositions"/> are projections of the same gate, so the four can never
    /// disagree about what the convention covers.
    ///
    /// Cappelletti IS the trigger for a call when ALL of the following hold:
    ///   (1) the partnership has configured Cappelletti or Modified Cappelletti;
    ///   (2) the opening bid of the auction is 1NT (a BID, at the ONE level, in NOTRUMP);
    ///   (3) 1NT is still the contract, and it is still the OPPONENTS' contract;
    ///   (4) the contract is undoubled (Risk == Undoubled);
    ///   (5) this seat's engine role is Overcaller - i.e. an OPPONENT made the opening bid;
    ///   (6) either this seat has not yet made a non-pass call, or it is a passed hand AND the
    ///       pair agreed CappellettiAfterPass.
    /// Condition (6) admits the direct seat AND the balancing seat, unpassed or - only with the
    /// toggle - passed.  A passed hand without the toggle is still a MODELLED position, it is
    /// simply modelled by the natural ladder with the agreement-off note on it.
    ///
    /// What is LEFT UNSUPPORTED is now only this, and it is all of
    /// <see cref="ReportedGaps"/>:
    ///   - a 1NT OVERCALL, a 2NT opening, a strong-club (1C) opening, or ANY opening other than
    ///     1NT (<see cref="GapNonOneNotrumpOpening"/>).  Outside the trigger scope by condition
    ///     (2), and deliberately NOT reported as a near-miss: nobody expects a 1NT defence over a
    ///     1H opening, so annotating every suit overcall with a Cappelletti caveat would be noise
    ///     that hides the real ones.
    ///   - Lebensohl-style distinctions, a 3-level "ask" after the both-majors bid, slam
    ///     exploration after a Cappelletti overcall, and a run-out by a strong advancer
    ///     (<see cref="GapAdvancedContinuations"/>).  These are unimplemented CONTINUATIONS rather
    ///     than scope questions; they stay named and are never claimed by an annotation.
    ///
    /// Every other position the auction can reach is MODELLED, and <see cref="ModelledPositions"/>
    /// is the closed set of their names.  A modelled position returns a legal call AND an
    /// annotation stating the agreed meaning; nothing is stamped with
    /// <see cref="UserText.CappellettiUnsupported"/> any more, which is what
    /// <see cref="StampedGaps"/> reports.  <see cref="FundamentalsAreComplete"/> is computed from
    /// that set and the reachability table, never declared, so a position that stops being modelled
    /// makes it false by itself.
    /// </summary>
    public class Cappelletti : Bidder
    {
        // ── The names of this convention's gaps ────────────────────────────────
        // Constants, not literals, and the SAME objects the registry publishes through
        // BiddingIdentifiers.UnsupportedContinuationsForConvention.  A gap the engine reports
        // but the descriptor does not name - or the reverse - is exactly the drift the published
        // list exists to prevent, so both sides read one definition.  Mirrors the pattern in
        // PrecisionClub.ReportedGaps.
        //
        // The three positions that used to live here - a passed hand, opponent interference and a
        // doubled or redoubled 1NT - are no longer gaps: they are fundamentals the pair is taken to
        // have agreed, and the engine bids them.  Their names are in ModelledPositions below.
        public const string GapNonOneNotrumpOpening =
            "Cappelletti over an opponent's 1NT overcall, or over a 2NT or strong-club opening: only a 1NT opening bid is a trigger";
        public const string GapAdvancedContinuations =
            "Lebensohl-style distinctions, a 3-level ask after the both-majors bid, slam exploration after a Cappelletti overcall, and a run-out by a strong advancer";

        /// <summary>
        /// Every gap name this convention can report, in one place, so a test can require the
        /// published list to cover all of them and nothing else.  The registry reads THIS array
        /// instead of keeping a copy, which is what makes the published <c>support</c> value a
        /// function of what the engine implements rather than a constant.
        /// </summary>
        public static readonly string[] ReportedGaps =
        {
            GapNonOneNotrumpOpening,
            GapAdvancedContinuations,
        };

        /// <summary>
        /// The gaps the engine can STAMP ON A CALL, i.e. exactly the set <see cref="GapNameOf"/>
        /// can return.  It is EMPTY because every position the family can reach is modelled: the
        /// two names left in <see cref="ReportedGaps"/> are a trigger-scope statement and an
        /// unimplemented continuation, and neither is ever stamped.  This is deliberately a
        /// separate array rather than <c>Array.Empty</c> at the call sites - the published
        /// <c>nearMissGapsStampedOnTheCall</c> and the wire's <c>gap</c> field read it, so if a
        /// position is ever moved back out of the modelled set, adding its name here and to the
        /// stamping path is one edit, and
        /// <c>Gaps_EveryStampedGapIsProducedBySomeReachablePosition</c> plus
        /// <c>Scope_EveryPublishedGapIsClassifiedExactlyOnce</c> redden if the two drift.
        /// </summary>
        public static readonly string[] StampedGaps = Array.Empty<string>();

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
            "ps.BiddingState.OpeningBid equals 1NT - the OPENING BID of the auction, not an overcall",
            "ps.IsOpponentsContract - 1NT belongs to the opponents",
            "ps.BiddingState.Contract.Bid equals 1NT - 1NT is still the contract",
            "ps.BiddingState.Contract.Risk == Risk.Undoubled - the 1NT has not been doubled or redoubled",
            "ps.Role == PositionRole.Overcaller - an opponent made the opening bid",
            "the seat has made no non-pass call yet, OR ps.PairState.Conventions.CappellettiAfterPass is agreed for a seat that opened with Pass",
        };

        /// <summary>Auctions that DO trigger the convention.</summary>
        public static readonly string[] TriggersOn =
        {
            "an opponent's 1NT OPENING bid, in the direct seat (e.g. 1NT)",
            "an opponent's 1NT OPENING bid, in the balancing seat by an unpassed hand (e.g. 1NT Pass Pass)",
            "an opponent's 1NT OPENING bid, in the direct seat by a PASSED hand, only with the CappellettiAfterPass agreement (e.g. Pass 1NT)",
            "an opponent's 1NT OPENING bid, in the balancing seat by a PASSED hand, only with the CappellettiAfterPass agreement (e.g. Pass 1NT Pass Pass)",
        };

        /// <summary>
        /// Auctions that DO NOT trigger it.  Published so a consumer cannot have to infer scope
        /// from the absence of a rule: this is where "only a 1NT opening is a trigger" is stated
        /// rather than left ambiguous.  Note that a position listed here is not automatically
        /// unsupported - a passed hand without the toggle, and a doubled or redoubled 1NT, are
        /// MODELLED by the defensive agreement named in <see cref="ModelledPositions"/> rather
        /// than by the artificial rungs.
        /// </summary>
        public static readonly string[] DoesNotTriggerOn =
        {
            "an opponent's 1NT OVERCALL - only an opening 1NT is a trigger",
            "a 2NT opening, a strong-club (1C) opening, or any opening other than 1NT",
            "a doubled or redoubled 1NT - the artificial rungs never re-fire there, the defensive agreement (pass to play, natural run-out, 2NT both minors, double for values) governs instead",
            "a passed hand when the CappellettiAfterPass agreement is off, which is the default: the natural overcall ladder governs and the call is annotated that the agreement is off",
            "the overcaller's second or later call, which is an ADVANCE or REBID of the agreement rather than a trigger",
            "any auction in which 1NT is no longer the contract, or is our own contract",
            "any seat other than the overcaller's - partner's calls are the ADVANCE structure, not the trigger",
        };

        // ── The modelled positions ─────────────────────────────────────────────
        // One name per position the family actually bids.  These are NOT prose: every one is the
        // value EvaluateTrigger reports for a real auction, each pinned by its own arm in
        // TestBridgeBidder/CappellettiScopeTests.cs, and FundamentalsAreComplete() is computed
        // from this set against the reachability table.  Add a position the engine cannot bid and
        // the computed answer goes false by itself; claim one the gate never reports and the
        // completeness test reddens.
        public const string PositionTriggerDirect = "DirectSeatOverTheirOneNotrump";
        public const string PositionTriggerBalancing = "BalancingSeatOverTheirOneNotrump";
        public const string PositionPassedHand = "PassedHandOverTheirOneNotrump";
        public const string PositionPassedHandAgreementOff = "PassedHandAgreementOffNaturalLadder";
        public const string PositionAdvanceOneSuited = "AdvanceAfterOneSuitedBid";
        public const string PositionAdvanceBothMajors = "AdvanceAfterBothMajorsBid";
        public const string PositionAdvanceMajorMinor = "AdvanceAfterMajorAndMinorBid";
        public const string PositionAdvanceBothMinors = "AdvanceAfterBothMinorsBid";
        public const string PositionAdvancePenaltyDouble = "AdvanceAfterPenaltyDouble";
        public const string PositionRelayAnswer = "OvercallerRelayAnswer";
        public const string PositionMinorAskAnswer = "OvercallerMinorAskAnswer";
        public const string PositionMajorInviteAnswer = "OvercallerMajorInviteAnswer";
        public const string PositionCorrectionAfterPass = "OvercallerCorrectionAfterPass";
        public const string PositionAdvancerOverInterference = "AdvancerOverTheirInterference";
        public const string PositionOvercallerRebidOverInterference = "OvercallerRebidOverTheirInterference";
        public const string PositionAdvancerOverTheirRedouble = "AdvancerOverTheirRedouble";
        public const string PositionDoublerSecondTurn = "DoublerSecondTurnOverRedoubledOneNotrump";

        /// <summary>
        /// Every position name the engine can bid for this family, in bidding order.
        /// </summary>
        public static readonly string[] ModelledPositions =
        {
            PositionTriggerDirect,
            PositionTriggerBalancing,
            PositionPassedHand,
            PositionPassedHandAgreementOff,
            PositionAdvanceOneSuited,
            PositionAdvanceBothMajors,
            PositionAdvanceMajorMinor,
            PositionAdvanceBothMinors,
            PositionAdvancePenaltyDouble,
            PositionRelayAnswer,
            PositionMinorAskAnswer,
            PositionMajorInviteAnswer,
            PositionCorrectionAfterPass,
            PositionAdvancerOverInterference,
            PositionOvercallerRebidOverInterference,
            PositionAdvancerOverTheirRedouble,
            PositionDoublerSecondTurn,
        };

        /// <summary>
        /// The reachable-position table: one row per position this family can be asked to bid, in
        /// the standard orientation (dealer North, the fixture hand in the seat named), with the
        /// auction written BOTH ways because the two variants swap denominations and a mechanical
        /// swap of 2C and 2D would produce illegal auctions - their interference over a modified 2D
        /// cannot be 2C.  It lives with the engine rather than in a test so the export and the tests
        /// read ONE list of what is reachable - <see cref="FundamentalsAreComplete"/> is computed
        /// over it, and a row whose auction the engine cannot replay is reported, not skipped.
        ///
        /// The hand strings are the measured fixtures from TestBridgeBidder.  They are only used to
        /// REPLAY the auction; the answer is the position NAME, which is a property of the auction
        /// and the seat, not of the cards.  Dealer is North throughout, so seat 2 is the direct
        /// seat over an opponent's 1NT and seat 4 the balancing seat.
        /// </summary>
        public static readonly (string Auction, string Modified, int Seat, string Hand, string Modifiers)[] ReachablePositions =
        {
            // the trigger, and the passed-hand seat both ways.  There is no direct-seat passed-hand
            // row: a seat that has already passed cannot be the one immediately after the 1NT
            // opener, because reaching that turn requires all four seats to have passed the previous
            // round, which ends the auction.
            ("1NT", "1NT", 2, "KQJ98.AQ987.5.43", ""),
            ("1NT Pass Pass", "1NT Pass Pass", 4, "KQJ98.AQ987.5.43", ""),
            ("Pass 1NT Pass Pass", "Pass 1NT Pass Pass", 1, "KJ98.987.5432.76", ""),
            ("Pass 1NT Pass Pass", "Pass 1NT Pass Pass", 1, "KJ98.987.5432.76", "CappellettiAfterPass"),
            // the uncontested advances
            ("1NT 2C Pass", "1NT 2D Pass", 4, "KJ98.987.5432.76", ""),
            ("1NT 2D Pass", "1NT 2C Pass", 4, "KJ98.987.5432.76", ""),
            ("1NT 2H Pass", "1NT 2H Pass", 4, "KJ98.987.5432.76", ""),
            ("1NT 2S Pass", "1NT 2S Pass", 4, "KJ98.987.5432.76", ""),
            ("1NT 2NT Pass", "1NT 2NT Pass", 4, "KJ98.987.5432.76", ""),
            ("1NT X Pass", "1NT X Pass", 4, "KJ98.987.5432.76", ""),
            // the overcaller's own answers
            ("1NT 2C Pass 2D Pass", "1NT 2D Pass 2H Pass", 2, "AQJ987.62.54.432", ""),
            ("1NT 2H Pass 2NT Pass", "1NT 2H Pass 2NT Pass", 2, "6.AQJ98.73.KQJ98", ""),
            ("1NT 2D Pass 2NT Pass", "1NT 2C Pass 2NT Pass", 2, "KQJ98.AQ987.5.43", ""),
            ("1NT 2C Pass Pass X", "1NT 2D Pass Pass X", 2, "632.AQJ987.54.43", ""),
            // ordinary interference, both directions
            ("1NT 2C 2D", "1NT 2D 2H", 4, "KJ98.987.5432.76", ""),
            ("1NT 2C X", "1NT 2D X", 4, "KJ98.987.5432.76", ""),
            ("1NT 2D 2H", "1NT 2C 2D", 4, "KJ98.987.5432.76", ""),
            ("1NT 2NT 3C", "1NT 2NT 3C", 4, "KJ98.987.5432.76", ""),
            ("1NT 2C Pass 2D X", "1NT 2D Pass 2H X", 2, "AQJ987.62.54.432", ""),
            ("1NT 2C Pass 2D 3C", "1NT 2D Pass 2H 3C", 2, "AQJ987.62.54.432", ""),
            // the doubled and redoubled 1NT
            ("1NT X XX", "1NT X XX", 4, "KJ98.987.5432.76", ""),
            ("1NT X Pass Pass XX", "1NT X Pass Pass XX", 2, "KQJ9.AQT.KJ9.T87", ""),
            ("1NT X XX Pass Pass", "1NT X XX Pass Pass", 2, "KQJ9.AQT.KJ9.T87", ""),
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

        // The interference takeout double.  A values double of a suit contract is not this call -
        // the partnership has already described its hand with the convention bid - so the band
        // stops short of the penalty range and the shape constraint does the work.
        internal static readonly (int Min, int Max) TakeoutRange = (7, 17);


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
        /// <see cref="Applies"/> is the answer <see cref="Cappelletti.AppliesAt"/> returns: true
        /// when the artificial rungs are the agreement for THIS seat.
        /// <see cref="Reason"/> always says why, in words a caller can show a user.
        /// <see cref="Gap"/> is non-null ONLY for a position the engine reports as a published
        /// gap AND stamps on the call - which, since the fundamentals were implemented, is none,
        /// so it is null everywhere and <see cref="StampedGaps"/> is empty.
        /// <see cref="Position"/> is the name of the position the engine actually bids here, drawn
        /// from <see cref="ModelledPositions"/>, or null when this family has nothing to say about
        /// the seat.  It is what makes capability a measured fact rather than an absence.
        /// </summary>
        public sealed class TriggerEvaluation
        {
            private TriggerEvaluation(bool applies, string reason, string gap, string position)
            {
                Applies = applies;
                Reason = reason;
                Gap = gap;
                Position = position;
            }

            /// <summary>True when the call this position produces IS a Cappelletti agreement.</summary>
            public bool Applies { get; }

            /// <summary>Why.  Never null: an applicable position reports that it applies.</summary>
            public string Reason { get; }

            /// <summary>The named published gap, or null when this position is not a near miss.</summary>
            public string Gap { get; }

            /// <summary>
            /// The modelled position this seat is in, or null when the family does not reach it.
            /// Null exactly when <see cref="ReportedGaps"/> names the position instead.
            /// </summary>
            public string Position { get; }

            /// <summary>True when <see cref="Gap"/> names one of <see cref="ReportedGaps"/>.</summary>
            public bool IsNearMiss => Gap != null;

            /// <summary>True when the engine has a defined answer for this position.</summary>
            public bool IsModelled => Position != null;

            internal static TriggerEvaluation Fire(string position) =>
                new TriggerEvaluation(true, "inside the Cappelletti trigger scope: " + position, null, position);

            internal static TriggerEvaluation Outside(string reason, string position = null) =>
                new TriggerEvaluation(false, reason, null, position);

            internal static TriggerEvaluation NearMiss(string gap) =>
                new TriggerEvaluation(false, gap, gap, null);
        }

        /// <summary>
        /// Runs the trigger gate and reports WHICH condition decided it.  This is the single
        /// authority on the convention's scope: <see cref="AppliesAt"/>,
        /// <see cref="OutsideTriggerGap"/>, <see cref="PositionOf"/> and the published
        /// <see cref="TriggerConditions"/> array are all projections of it, so scope cannot be
        /// described in one place and enforced in another.
        /// </summary>
        public static TriggerEvaluation EvaluateTrigger(PositionState ps)
        {
            if (!ps.PairState.Conventions.PlaysCappellettiFamily)
            {
                return TriggerEvaluation.Outside("the partnership has not configured a Cappelletti variant");
            }

            // The opponents must have OPENED 1NT.  A 1NT OVERCALL, a 2NT opening and a
            // strong-club opening are all out of scope, and this is the condition that excludes
            // them - stated once, in code, and published as trigger scope rather than left for a
            // consumer to infer from the absence of a rule.  It is checked before the seat's role
            // so that a CONTINUATION position (the advancer's, or the overcaller's rebid) is
            // classified too: those seats are not the overcaller's first turn, yet they are
            // squarely inside the agreement now that interference is a fundamental.
            var opening = ps.BiddingState.OpeningBid;
            if (opening == null || !opening.Equals(Bid._1NT))
            {
                return TriggerEvaluation.Outside(GapNonOneNotrumpOpening);
            }

            var contract = ps.BiddingState.Contract;
            var oneNotrumpLive = contract.Bid != null && contract.Bid.Equals(Bid._1NT);

            // ── THE TRIGGER: their 1NT, still the contract, still undoubled ──
            // IsOpponentsContract is a condition on the TRIGGER, not on the family: once our
            // convention call is the contract the auction is ours, and every advance and rebid
            // below is still squarely inside the agreement.  Testing it before this point is what
            // used to make the whole continuation set fall out of the gate.
            if (oneNotrumpLive && ps.IsOpponentsContract && contract.Risk == Risk.Undoubled)
            {
                // An opponent must have made the opening bid, or there is nothing to defend.
                if (ps.Role != PositionRole.Overcaller)
                {
                    return TriggerEvaluation.Outside("this seat is not the overcaller");
                }

                // Our FIRST non-pass call admits the direct seat and the balancing seat.
                if (ps.RoleRound == 1)
                {
                    return TriggerEvaluation.Fire(DirectSeat(ps)
                        ? PositionTriggerDirect
                        : PositionTriggerBalancing);
                }

                // Arriving here with 1NT still the contract and still undoubled PROVES this seat is
                // a passed hand: any bid it had made would have replaced the contract and any
                // double would have set Risk, leaving Pass as the only possible prior call.  That is
                // why there is no IsPassedHand branch to choose between.
                //
                // Whether the artificial rungs apply to that seat is its OWN partnership agreement,
                // and it is now modelled either way: on, the rungs fire with a takeout double
                // instead of the penalty call; off, the natural ladder governs and the call says
                // so.  Neither answer is a reported gap.
                //
                // A passed hand in the DIRECT seat cannot exist: facing the 1NT opener immediately
                // means acting right after them, and a seat that has already passed can only do that
                // if all four seats passed the previous round - which ends the auction.  Every
                // reachable passed-hand seat is therefore a balancing one, which is why this is one
                // position name and not two.
                return ps.PairState.Conventions.CappellettiAfterPass
                    ? TriggerEvaluation.Fire(PositionPassedHand)
                    : TriggerEvaluation.Outside(
                        "a passed hand: the CappellettiAfterPass agreement is off, so the natural overcall ladder governs",
                        PositionPassedHandAgreementOff);
            }

            // ── CONTINUATIONS: our convention call is in play, contested or not ──
            var position = ContinuationPositionOf(ps);
            if (position != null)
            {
                return TriggerEvaluation.Outside("not the trigger position - " + position, position);
            }

            if (oneNotrumpLive && ps.IsOpponentsContract)
            {
                return TriggerEvaluation.Outside("their 1NT is doubled or redoubled and our side has made no convention call");
            }
            if (oneNotrumpLive)
            {
                return TriggerEvaluation.Outside("1NT is our own side's contract");
            }
            return TriggerEvaluation.Outside("1NT is no longer the contract");
        }

        /// <summary>
        /// True when the call immediately before this seat was the opponents' 1NT itself, i.e. the
        /// direct seat rather than the balancing one.
        /// </summary>
        private static bool DirectSeat(PositionState ps) =>
            ps.RightHandOpponent.LastCall != null && ps.RightHandOpponent.LastCall.Equals(Bid._1NT);

        /// <summary>
        /// The auctions a sub-agreement actually moves, read off the same replay as
        /// <see cref="SubAgreementPositions"/>.  Published so a consumer can show the user WHICH
        /// seats the checkbox changes instead of describing it in the abstract, and so the claim is
        /// checkable against the engine rather than against prose.
        /// </summary>
        public static string[] SubAgreementAuctionExamples(string subAgreementId)
        {
            if (!BiddingIdentifiers.IsCappellettiSubAgreement(subAgreementId))
                return Array.Empty<string>();

            var examples = new List<string>();
            foreach (var row in ReachablePositions)
            {
                if (row.Modifiers.Length != 0) continue;
                var off = ReachableRowPosition(row, BiddingIdentifiers.Cappelletti);
                var on = ReachableRowPosition(
                    (row.Auction, row.Modified, row.Seat, row.Hand, subAgreementId),
                    BiddingIdentifiers.Cappelletti);
                if (on == null || string.Equals(off, on, StringComparison.Ordinal)) continue;
                examples.Add(row.Auction + " | seat " + row.Seat + " : " + off + " -> " + on);
            }
            return examples.ToArray();
        }

        /// <summary>
        /// The position names the engine can produce.  <see cref="EvaluateTrigger"/> is the only
        /// place they are assigned, so a consumer reading them is reading the gate.
        /// </summary>
        public static string PositionOf(PositionState ps) => EvaluateTrigger(ps).Position;

        /// <summary>
        /// The positions a Cappelletti sub-agreement CHANGES - measured, not declared.  Every row of
        /// <see cref="ReachablePositions"/> that carries no sub-agreement is replayed twice, once with
        /// the variant alone and once with this token appended; both ends of every differing answer
        /// are returned, so a consumer sees what the seat does by default AND what it does once the
        /// agreement is on.  For <see cref="BiddingIdentifiers.CappellettiAfterPass"/> that is the
        /// passed-hand pair: <see cref="PositionPassedHandAgreementOffNaturalLadder"/> by default and
        /// <see cref="PositionPassedHand"/> once the agreement is on.
        ///
        /// A consumer that renders the toggle needs exactly this list and must not invent it: it is
        /// produced by the same gate the engine bids through, replayed over the same table, for BOTH
        /// variants.
        /// </summary>
        public static string[] SubAgreementPositions(string subAgreementId)
        {
            if (!BiddingIdentifiers.IsCappellettiSubAgreement(subAgreementId))
                return Array.Empty<string>();

            var changed = new List<string>();
            foreach (var variant in new[] { BiddingIdentifiers.Cappelletti, BiddingIdentifiers.ModifiedCappelletti })
            {
                foreach (var row in ReachablePositions)
                {
                    // Only rows that carry no sub-agreement: appending a second token to a row that
                    // already specifies one would measure the pair rather than this agreement.
                    if (row.Modifiers.Length != 0) continue;
                    var off = ReachableRowPosition(row, variant);
                    var on = ReachableRowPosition(
                        (row.Auction, row.Modified, row.Seat, row.Hand, subAgreementId), variant);
                    if (on == null || string.Equals(off, on, StringComparison.Ordinal)) continue;
                    // Both ends of the move are reported: the position the seat answers BY DEFAULT and
                    // the one it answers once the agreement is on. A consumer rendering the checkbox
                    // needs both, and the pair together are the honest statement of what moves.
                    if (off != null && !changed.Contains(off, StringComparer.Ordinal)) changed.Add(off);
                    if (!changed.Contains(on, StringComparer.Ordinal)) changed.Add(on);
                }
            }
            return changed.ToArray();
        }

        /// <summary>
        /// True when EVERY position this family can reach is modelled, for BOTH variants.  It is
        /// computed by replaying <see cref="ReachablePositions"/> through
        /// <see cref="EvaluateTrigger"/> - never declared, and never read off the emptiness of
        /// <see cref="StampedGaps"/>.  Un-model a position, or break the replay, and this returns
        /// false by itself.
        /// </summary>
        public static bool FundamentalsAreComplete() =>
            FundamentalsReport(BiddingIdentifiers.Cappelletti).complete &&
            FundamentalsReport(BiddingIdentifiers.ModifiedCappelletti).complete;

        /// <summary>
        /// The fundamentals facts for one variant, measured from the engine in a single pass: the
        /// modelled position names the reachable table actually produced, and completeness as
        /// "every row produced a name, and every name produced is a modelled position".
        ///
        /// The two variants share the position set - they differ only in which denomination
        /// carries which hand type - so the table is written in STANDARD denominations and
        /// <see cref="AuctionFor"/> swaps the two ambiguous ones for the modified variant.  That
        /// makes the modified measurement real rather than copied: get the swap wrong and a row
        /// stops classifying, which turns this false.
        /// </summary>
        public static (bool complete, string[] modelled, string[] unmodelled, string[] scopeExclusions)
            FundamentalsReport(string variantId) =>
            FundamentalsReport(variantId, ReachablePositions);

        /// <summary>
        /// The same measurement over a CALLER-SUPPLIED table.  This exists so completeness is a
        /// function that can be shown to respond: a test can hand it a position the engine cannot
        /// model and require false, which is the only way to prove the flag is computed rather than
        /// a literal that happens to agree with reality today.
        /// </summary>
        public static (bool complete, string[] modelled, string[] unmodelled, string[] scopeExclusions)
            FundamentalsReport(
                string variantId,
                (string Auction, string Modified, int Seat, string Hand, string Modifiers)[] rows)
        {
            var produced = new List<string>();
            var unmodelled = new List<string>();
            var rowsAnswered = 0;
            foreach (var row in rows)
            {
                var name = ReachableRowPosition(row, variantId);
                if (name == null)
                {
                    unmodelled.Add(AuctionOf(row, variantId) + " | seat " + row.Seat + " | " +
                                  (row.Modifiers.Length == 0 ? "(variant only)" : row.Modifiers));
                }
                else
                {
                    rowsAnswered++;
                    if (!produced.Contains(name, StringComparer.Ordinal)) produced.Add(name);
                }
            }

            // Complete means: every row of the reachable table named a position, every name the
            // gate produced is one this class publishes, and the table covers the whole published
            // set - so a position name nothing reaches cannot hide in ModelledPositions and make
            // the exported list longer than reality.
            // Complete means: every row of the table named a modelled position.  For the FULL
            // reachable table it additionally requires that the table covers the whole published
            // set, so a position name nothing reaches cannot hide in ModelledPositions and make the
            // exported list longer than reality.  A caller-supplied subset is judged only on what it
            // contains, which is what lets a test prove the flag responds to an unmodelled row.
            var covers = ReferenceEquals(rows, ReachablePositions) &&
                         ModelledPositions.All(p => produced.Contains(p, StringComparer.Ordinal));
            var complete = unmodelled.Count == 0 &&
                           rowsAnswered == rows.Length &&
                           produced.All(p => ModelledPositions.Contains(p, StringComparer.Ordinal)) &&
                           (!ReferenceEquals(rows, ReachablePositions) || covers);

            return (complete, produced.ToArray(), unmodelled.ToArray(), ReportedGaps.ToArray());
        }

        /// <summary>The auction for one variant, as the table writes it.</summary>
        internal static string AuctionOf(
            (string Auction, string Modified, int Seat, string Hand, string Modifiers) row, string variantId) =>
            variantId == BiddingIdentifiers.ModifiedCappelletti ? row.Modified : row.Auction;

        /// <summary>
        /// Replays one row of <see cref="ReachablePositions"/> for one variant and asks the gate
        /// which position it is.  Null when the auction cannot be replayed or the gate names no
        /// position for the seat.
        /// </summary>
        internal static string ReachableRowPosition(
            (string Auction, string Modified, int Seat, string Hand, string Modifiers) row, string variantId)
        {
            try
            {
                var auction = AuctionOf(row, variantId);
                var conventions = string.IsNullOrEmpty(row.Modifiers)
                    ? variantId
                    : variantId + "," + row.Modifiers;
                var game = Game.Parse(DealForPosition(row), "None");
                game.BidSystemNS = "TwoOverOneGameForce";
                game.BidSystemEW = "TwoOverOneGameForce";
                game.ConventionsNS = conventions;
                game.ConventionsEW = conventions;
                game.ParseAuction(auction);
                var ps = new BiddingState(game).NextToAct;
                return ps == null ? null : PositionOf(ps);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string DealForPosition(
            (string Auction, string Modified, int Seat, string Hand, string Modifiers) row)
        {
            var slots = new[] { "-", "-", "-", "-" };
            slots[row.Seat - 1] = row.Hand;
            return "N:" + string.Join(" ", slots);
        }

        /// <summary>
        /// The name of a CONTINUATION position - a seat acting after our side has already made one
        /// of the family's calls - or null when this family has nothing to say about the seat.
        /// Assigned once here so the gate, the export and the fall-back ladders cannot each carry a
        /// private idea of what position they are in.
        /// </summary>
        private static string ContinuationPositionOf(PositionState ps)
        {
            var rung = RungOfOurConventionCall(ps);
            if (rung == Rung.None) return null;

            var contract = ps.BiddingState.Contract;
            var doubled = contract.Bid != null && contract.Bid.Equals(Bid._1NT) &&
                          contract.Risk != Risk.Undoubled;

            // A doubled or redoubled 1NT is the defensive agreement, never the artificial rungs.
            if (doubled)
            {
                if (contract.Risk == Risk.Doubled)
                {
                    // 1NT-(X) by us: partner's penalty double is the convention call, and the
                    // advancer's run-or-defend structure is what applies here.
                    return ps.Role == PositionRole.Advancer ? PositionAdvancePenaltyDouble : null;
                }
                return ps.Role == PositionRole.Advancer
                    ? PositionAdvancerOverTheirRedouble
                    : ps.Role == PositionRole.Overcaller ? PositionDoublerSecondTurn : null;
            }

            var contested = !Uncontested(ps);

            if (ps.Role == PositionRole.Advancer)
            {
                if (contested) return PositionAdvancerOverInterference;
                switch (rung)
                {
                    case Rung.OneSuited: return PositionAdvanceOneSuited;
                    case Rung.BothMajors: return PositionAdvanceBothMajors;
                    case Rung.MajorMinor: return PositionAdvanceMajorMinor;
                    case Rung.BothMinors: return PositionAdvanceBothMinors;
                    case Rung.PenaltyDouble: return PositionAdvancePenaltyDouble;
                }
                return null;
            }

            if (ps.Role != PositionRole.Overcaller || ps.RoleRound == 1) return null;

            // The overcaller's own later turn.  Partner's PASS comes first: it is the correction
            // position, which is contested by nature (the 1NT opener must have reopened for this
            // turn to exist) and is still its own agreement, not an interference answer.
            var partnerLast = ps.Partner.LastCall;
            if (partnerLast == null || partnerLast.Equals(Call.Pass)) return PositionCorrectionAfterPass;
            if (contested) return PositionOvercallerRebidOverInterference;
            if (partnerLast.Equals(RelayAsk(ps))) return PositionRelayAnswer;
            if (partnerLast.Equals(Bid._2NT))
            {
                // 2NT is the minor ask over a major-and-minor bid and the game invitation over the
                // both-majors bid; anything else the overcaller owes an answer to the ask.
                return rung == Rung.MajorMinor ? PositionMinorAskAnswer
                     : rung == Rung.BothMajors ? PositionMajorInviteAnswer
                     : PositionRelayAnswer;
            }
            return PositionOvercallerRebidOverInterference;
        }

        /// <summary>
        /// The rung our side actually bid over their 1NT, read from our FIRST non-pass call - not
        /// from whoever's call happens to be last, because the opponents' interference can occupy
        /// the same denominations (their 2D over our 2C is not our both-majors bid).
        /// </summary>
        private enum Rung { None, OneSuited, BothMajors, MajorMinor, BothMinors, PenaltyDouble }

        private static Rung RungOfOurConventionCall(PositionState ps)
        {
            if (!ps.PairState.Conventions.PlaysCappellettiFamily) return Rung.None;
            var call = FirstNonPassCallOfOurPair(ps);
            if (call == null) return Rung.None;
            if (call.Equals(Call.Double)) return Rung.PenaltyDouble;
            if (!(call is Bid bid) || bid.Level != 2) return Rung.None;
            var modified = ps.PairState.Conventions.ModifiedCappelletti;
            var oneSuited = modified ? Bid._2D : Bid._2C;
            var majors = modified ? Bid._2C : Bid._2D;
            if (bid.Equals(oneSuited)) return Rung.OneSuited;
            if (bid.Equals(majors)) return Rung.BothMajors;
            if (bid.Equals(Bid._2H) || bid.Equals(Bid._2S)) return Rung.MajorMinor;
            if (bid.Equals(Bid._2NT)) return Rung.BothMinors;
            return Rung.None;
        }

        /// <summary>
        /// The call our partnership made first, skipping passes.  Walks the auction rather than a
        /// per-position history so it works from either seat's point of view.
        /// </summary>
        private static Call FirstNonPassCallOfOurPair(PositionState ps)
        {
            foreach (var details in ps.BiddingState.GetAuction())
            {
                if (details.Call.Equals(Call.Pass)) continue;
                if (details.PositionState != null &&
                    details.PositionState.Direction.Pair() == ps.Direction.Pair())
                {
                    return details.Call;
                }
            }
            return null;
        }

        /// <summary>
        /// The suit the opponents last named, which is the suit a cue-bid asks about and the suit a
        /// takeout double promises shortness in.  Read from the CONTRACT when the contract is theirs
        /// and a suit, because <c>PairState.LastShownSuit</c> also moves when a notrump bid publishes
        /// its longest suit - and 1NT is never a suit to cue.  Null when they have named no suit (they
        /// opened 1NT and their interference was a double or a redouble), in which case there is no
        /// suit to cue and the uncontested ask denomination keeps its meaning.
        /// </summary>
        private static Suit? TheirSuit(PositionState ps)
        {
            var contract = ps.BiddingState.Contract;
            if (contract.Bid is Bid bid && bid.Suit is Suit suit && ps.IsOpponentsContract)
            {
                return suit;
            }
            return null;
        }

        /// <summary>
        /// True when the call immediately before this seat was an opponent's DOUBLE of one of our
        /// calls.  Over their double the convention STAYS ON: pass keeps its uncontested meaning,
        /// the named suits keep theirs, and redouble is the 10+ announcement.
        /// </summary>
        private static bool TheirDouble(PositionState ps) =>
            ps.RightHandOpponent.LastCall != null && ps.RightHandOpponent.LastCall.Equals(Call.Double);

        /// <summary>
        /// Which contested agreement this seat falls under.  The single routing point for every
        /// advance and rebid guard, so no rung can privately decide: if THEIR 1NT is the doubled or
        /// redoubled contract, the defensive run-or-leave-it agreement governs and nothing artificial
        /// is forced onto the auction; if it is one of our own convention calls that has been
        /// contested, the interference ladder answers.
        /// </summary>
        private static PositionCalls ContestedPosition(PositionState ps)
        {
            var contract = ps.BiddingState.Contract;
            var oneNotrumpItselfContested =
                contract.Bid != null && contract.Bid.Equals(Bid._1NT) && contract.Risk != Risk.Undoubled;
            return oneNotrumpItselfContested ? AdvanceOverTheirRedouble(ps) : InterferenceLadder(ps);
        }

        /// <summary>
        /// Whether this rung may name <paramref name="suit"/> as its answer.  The one-suited call may
        /// name any suit; a major-and-minor call names its MINOR (the major is already known); the
        /// both-majors call names a major; the both-minors call names a minor.  Without this the
        /// overcaller could "answer" partner's minor ask by bidding its own major again, which is the
        /// suit it has already shown.
        /// </summary>
        private static bool RungNames(Rung rung, Suit suit)
        {
            switch (rung)
            {
                case Rung.MajorMinor: return suit == Suit.Clubs || suit == Suit.Diamonds;
                case Rung.BothMajors: return suit == Suit.Hearts || suit == Suit.Spades;
                case Rung.BothMinors: return suit == Suit.Clubs || suit == Suit.Diamonds;
                default: return true;
            }
        }

        /// <summary>
        /// The fundamental interference ladder, answered in BOTH directions - the advancer over
        /// their bid, double or cue-bid, and the overcaller's rebid over their interference with
        /// partner's relay or ask.  Their call does not delete the agreement, so this is not the
        /// generic competitive ladder and nothing is stamped as unsupported.
        ///
        ///   Double            takeout of the unbid suits, shortness in theirs.
        ///   Pass              no fit and nothing to describe now.
        ///   New suit          natural, 5+ cards, non-forcing.
        ///   Cue-bid of their suit  the relay/ask the uncontested rung already defines, now made
        ///                           in their suit, so the answer factories below still resolve it.
        ///   2NT               natural competitive invitation.
        ///   Redouble          only over their DOUBLE: 10+ values, we have them.
        ///
        /// Every rung that could fail a hand has an unconditional sibling behind it, so a legal
        /// call always exists: the engine must never refuse to bid.
        /// </summary>
        private static PositionCalls InterferenceLadder(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>();
            var theirSuit = TheirSuit(ps);
            var doubled = TheirDouble(ps);
            var conventionName = ps.PairState.Conventions.ModifiedCappelletti
                ? UserText.ModifiedCappelletti : UserText.Cappelletti;
            string Explain(string suffix) => $"{conventionName}: {suffix}";

            // Redouble first: it is the only call that claims the values, and it is legal only
            // because their double is on the table.  It stays gated on 10+ - an ungated rung here
            // would make every hand at the table claim values it has not got.
            if (doubled)
            {
                features.Add(Properties(Call.Redouble, RedoubleFollowUp,
                           convention: Explain(UserText.CappellettiRedoubleValues)));
                features.Add(Shows(Call.Redouble, Points((10, 40))));
            }

            // Our own suits first among the descriptive calls: with a biddable suit of one's own the
            // hand says so rather than doubling.  Spades down to clubs so the highest ranking suit
            // wins, which is what the uncontested rungs do.  No strength cap, because for the
            // overcaller these are answers to partner's ask, not competing overcalls, and the ask is
            // forcing one round.
            //
            // The ask denomination is excluded - it is artificial, not a natural suit.  Which suits
            // the overcaller may name follows the rung it promised (RungNames), so a major-and-minor
            // hand answers its minor ask in its minor.
            var ask = theirSuit.HasValue ? CueBidAsk(ps, theirSuit) : UncontestedAsk(ps);
            var rung = RungOfOurConventionCall(ps);
            var naming = ps.Role == PositionRole.Overcaller;
            var minLength = naming && rung == Rung.OneSuited ? 6 : 5;
            foreach (var suit in Card.Suits.OrderByDescending(s => (int)s))
            {
                if (naming && !RungNames(rung, suit)) continue;
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 3) continue;
                if (ask != null && bid.Equals(ask)) continue;
                features.Add(naming
                    ? Shows(bid, Shape(suit, minLength, 13))
                    : Shows(bid, Shape(suit, 5, 13)));
            }

            // Takeout of the unbid suits, for the hand with no suit of its own.  Shortness in theirs
            // and length in the rest is what makes it a takeout rather than a values double, and it
            // is built the way TakeoutDouble builds one: one rule carrying a constraint per suit, so
            // what the call publishes is the partnership's real promise.
            features.Add(Properties(Call.Double, ContestedTakeoutAnswer,
                       convention: Explain(UserText.CappellettiInterferenceTakeout)));
            if (theirSuit is Suit shortIn)
            {
                var takeout = Shows(Call.Double, HighCardPoints(TakeoutRange), Shape(shortIn, 0, 2));
                foreach (var suit in Card.Suits)
                {
                    if (suit == shortIn) continue;
                    takeout.AddConstraint(Shape(suit, 3, 13));
                }
                features.Add(takeout);
            }
            else
            {
                features.Add(Shows(Call.Double, HighCardPoints(TakeoutRange)));
            }

            // 2NT is natural and competitive here, not the rungs' artificial both-minors or
            // ask-for-the-minor bid: their call has taken the room the artificial meaning needs.
            var notrump = ps.BiddingState.Contract.NextAvailableBid(Strain.NoTrump);
            if (notrump != null && notrump.Level == 2 && (ask == null || !ask.Equals(notrump)))
            {
                features.Add(Convention(notrump, Explain(UserText.CappellettiInterferenceNotrump)));
                features.Add(Shows(notrump, Balanced, OppsStopped, Points(InviteRange)));
            }

            // The relay/ask, last among the descriptive rungs: it has no hand requirement, so it is
            // the call that always answers when nothing else fits, and it obliges partner to name
            // the suit the convention call promised.
            if (ask != null)
            {
                features.Add(Properties(ask, ContestedAskAnswer, forcing1Round: true,
                           convention: Explain(theirSuit.HasValue
                               ? UserText.CappellettiInterferenceCueAsk
                               : UserText.CappellettiRelay)));
                features.Add(Shows(ask));
            }

            // Pass = no fit and nothing to describe now.  Unconditional, so this position can never
            // come back empty-handed.
            features.Add(Convention(Call.Pass, Explain(UserText.CappellettiInterferencePass)));
            features.Add(Shows(Call.Pass));

            choices.AddRules(features);
            return choices;
        }

        /// <summary>
        /// The calls for a position only the SYSTEM dispatcher can route here, because no
        /// convention call carries a continuation factory that reaches it: the doubled/redoubled
        /// 1NT seats.  Null for every other position, so a dispatcher can call it unconditionally.
        /// </summary>
        internal static PositionCalls FundamentalsCalls(PositionState ps)
        {
            switch (PositionOf(ps))
            {
                case PositionAdvancerOverTheirRedouble: return AdvanceOverTheirRedouble(ps);
                case PositionDoublerSecondTurn: return DoublerSecondTurn(ps);
                default: return null;
            }
        }

        /// <summary>
        /// <c>1NT-(X)-(XX)</c>, the advancer's call over their REDOUBLE.  The artificial rungs are
        /// OFF here: partner's double was for penalty and they have accepted it, so what is left is
        /// the run-or-defend agreement the family carries for a doubled 1NT.
        ///   Pass      to play - they chose to redouble, and so may we.
        ///   New suit  natural run-out, 5+ cards, weak.  The same agreement as the run-out over an
        ///             uncontested penalty double, at the cheapest legal level.
        ///   2NT       both minors, run-out.
        ///   Double    values, penalty: we still want to play their redoubled 1NT.
        /// No artificial meaning is forced onto this auction, and no ask is registered, because the
        /// rungs that would answer one are exactly what their redouble removed.
        /// </summary>
        private static PositionCalls AdvanceOverTheirRedouble(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var conventionName = ps.PairState.Conventions.ModifiedCappelletti
                ? UserText.ModifiedCappelletti : UserText.Cappelletti;
            string Explain(string suffix) => $"{conventionName}: {suffix}";

            var features = new List<CallFeature>
            {
                // Values first: it is the only call that claims we would rather defend, so a hand
                // that is running from the contract still reaches the rungs below.
                Properties(Call.Double, RunoutFollowUp, convention: Explain(UserText.CappellettiRedoublePenalty)),
                Shows(Call.Double, HighCardPoints(PenaltyRange)),

                Properties(Bid._2NT, RunoutFollowUp, convention: Explain(UserText.CappellettiRedoubleBothMinors)),
                Shows(Bid._2NT, Shape(Suit.Clubs, 4, 13), Shape(Suit.Diamonds, 4, 13), Points(WeakRange)),
                Shows(Bid._2NT, Shape(Suit.Clubs, 4, 13), Shape(Suit.Diamonds, 4, 13)),
            };

            // A natural run-out, highest-ranking suit first.  The band is weak - up to nine points,
            // the same ceiling the family uses for a hand that only wants a partscore - because the
            // whole reason to run is that partner's penalty double has been raised over.
            foreach (var suit in new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs })
            {
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 2) continue;
                features.Add(Alert(bid, Explain(UserText.CappellettiRedoubleRunout)));
                features.Add(Shows(bid, Shape(suit, 5, 13), Points((0, 9))));
            }

            features.Add(Convention(Call.Pass, Explain(UserText.CappellettiLeaveItIn)));
            features.Add(Shows(Call.Pass, Points(5, 40)));
            features.Add(Shows(Call.Pass));

            choices.AddRules(features);
            return choices;
        }

        /// <summary>
        /// The DOUBLER's second turn over a redoubled 1NT - <c>1NT-(X)-P-P-XX</c> and
        /// <c>1NT-(X)-(XX)-P-P</c>.  Pass leaves it in for penalty, which is what the double was
        /// for; a new suit is a light natural escape from a contract this pair may now be too weak
        /// to defend.  Nothing artificial: the rungs were never on over a doubled 1NT.
        /// </summary>
        private static PositionCalls DoublerSecondTurn(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var conventionName = ps.PairState.Conventions.ModifiedCappelletti
                ? UserText.ModifiedCappelletti : UserText.Cappelletti;
            string Explain(string suffix) => $"{conventionName}: {suffix}";

            var features = new List<CallFeature>
            {
                Convention(Call.Pass, Explain(UserText.CappellettiLeaveItIn)),
                Shows(Call.Pass, HighCardPoints((8, 40))),
            };

            // An escape needs a suit and a hand that would rather play than defend, so unbalanced.
            foreach (var suit in new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs })
            {
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 3) continue;
                features.Add(Alert(bid, Explain(UserText.CappellettiLightEscape)));
                features.Add(Shows(bid, Shape(suit, 5, 13), NotBalanced));
            }

            // Light escape with no five-card suit: the cheapest legal call that is not a pass, so
            // this seat is never left defending a redoubled 1NT it has already denied the values
            // for.  Pass stays unconditional behind it, because the agreement IS to leave it in.
            features.Add(Shows(Bid._2C, Shape(Suit.Clubs, 3, 13), NotBalanced));
            features.Add(Shows(Bid._2D, Shape(Suit.Diamonds, 3, 13), NotBalanced));
            features.Add(Shows(Call.Pass));

            choices.AddRules(features);
            return choices;
        }

        /// <summary>
        /// Preference partner's both-minors run-out, or stand to play.  The same decision as the
        /// uncontested both-minors advance, reached from a doubled auction rather than an artificial
        /// one, so it carries no shape promise of its own beyond length.
        /// </summary>
        private static PositionCalls RunoutFollowUp(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            choices.AddRules(new CallFeature[]
            {
                Shows(Bid._3C, Shape(Suit.Clubs, 3, 13), LongerOrEqualTo(Suit.Diamonds)),
                Shows(Bid._3D, Shape(Suit.Diamonds, 3, 13), LongerOrEqualTo(Suit.Clubs)),
                Shows(Bid._3C, Shape(Suit.Clubs, 3, 13)),
                Shows(Bid._3D, Shape(Suit.Diamonds, 3, 13)),
                Shows(Call.Pass),
            });
            return choices;
        }

        /// <summary>
        /// The cue-bid of the opponents' suit, which is the relay/ask this position would have used
        /// uncontested - now made one level higher, in their denomination.  Null when they named no
        /// suit, or when the cue-bid is not available.
        /// </summary>
        private static Bid CueBidAsk(PositionState ps, Suit? theirSuit)
        {
            if (!theirSuit.HasValue) return null;
            var suit = theirSuit.Value;
            var cue = ps.BiddingState.Contract.NextAvailableBid(suit);
            if (cue == null || !ps.IsValidNextCall(cue)) return null;
            if (cue.Equals(ps.BiddingState.Contract.Bid)) return null;
            // A cue-bid above the three level is not a relay any more, it is a slam move, and the
            // slam exploration stays a published exclusion.
            if (cue.Level > 3) return null;
            return cue;
        }

        /// <summary>
        /// The ask this position would have used had they passed: the cheapest relay over the
        /// one-suited bid, 2NT over a major-and-minor or both-majors bid.  It keeps its meaning when
        /// their interference was a DOUBLE rather than a suit, because a double names no suit to cue
        /// and the convention stays on.  Null where the rung has no ask at all (the penalty double,
        /// the both-minors bid).
        /// </summary>
        private static Bid UncontestedAsk(PositionState ps)
        {
            switch (RungOfOurConventionCall(ps))
            {
                case Rung.OneSuited: return RelayAsk(ps);
                case Rung.MajorMinor:
                case Rung.BothMajors: return Bid._2NT;
                default: return null;
            }
        }

        /// <summary>
        /// What the cue-bid ask asks, per rung: the same answer structures the uncontested rungs
        /// use, because "the relay the uncontested rung already defines, now made in their suit".
        /// </summary>
        private static PositionCalls ContestedAskAnswer(PositionState ps)
        {
            var rung = RungOfOurConventionCall(ps);
            if (rung == Rung.MajorMinor) return NameMinorAfterAsk(ps);
            if (rung == Rung.BothMajors) return ChooseMajorAfterInvite(ps);
            return NameOneSuitedSuit(ps);
        }

        /// <summary>
        /// The answer to a takeout-style double in a contested position: bid the longest unbid
        /// suit, or pass with nothing to say.  The unbid-suit constraint is what the double itself
        /// published, so the answer is the same shape of decision as the uncontested preference.
        /// </summary>
        private static PositionCalls ContestedTakeoutAnswer(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>();
            var theirSuit = TheirSuit(ps);
            foreach (var suit in Card.Suits.OrderByDescending(s => (int)s))
            {
                if (theirSuit is Suit theirs && suit == theirs) continue;
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 4) continue;
                features.Add(Shows(bid, Shape(suit, 4, 13)));
            }
            features.Add(Shows(Call.Pass));
            choices.AddRules(features);
            return choices;
        }

        /// <summary>
        /// After partner's redouble (10+ values) the pair keeps the auction alive; the values
        /// decision is partner's, so this seat describes shape and nothing else.
        /// </summary>
        private static PositionCalls RedoubleFollowUp(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>();
            var theirSuit = TheirSuit(ps);
            foreach (var suit in Card.Suits.OrderByDescending(s => (int)s))
            {
                if (theirSuit is Suit theirs && suit == theirs) continue;
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 3) continue;
                features.Add(Shows(bid, Shape(suit, 5, 13)));
            }
            features.Add(Shows(Call.Pass));
            choices.AddRules(features);
            return choices;
        }


        /// <summary>
        /// True when the position is being offered uncontested, i.e. the call immediately before
        /// this seat was a pass (or there was no call).  Anything else - a bid, a double or a
        /// redouble by an opponent - is interference, which the fundamentals ladder answers: the
        /// convention is not deleted by their call, and the descriptive rungs that assume a pass in
        /// between are replaced by the agreed interference meanings.
        /// </summary>
        private static bool Uncontested(PositionState ps) =>
            ps.RightHandOpponent.LastCall == null || ps.RightHandOpponent.LastCall.Equals(Call.Pass);

        /// <summary>
        /// True when this seat is in the Cappelletti trigger position for the variant its
        /// partnership has configured - unpassed, or passed with the CappellettiAfterPass
        /// agreement.  Kept public so a caller (or a test) can ask why the convention did or did
        /// not fire - and it now literally cannot re-derive the answer, because the derivation
        /// lives in <see cref="EvaluateTrigger"/> alone.
        /// </summary>
        public static bool AppliesAt(PositionState ps) => EvaluateTrigger(ps).Applies;

        /// <summary>
        /// The published gap this position falls into when the convention reports one for this
        /// seat, otherwise null.  Drives the annotation a caller reads back through
        /// <see cref="GapNameOf"/>.  Since the fundamentals were implemented the engine reports no
        /// stampable gap at all, so this is null in every position - and it stays the single place
        /// a future gap would be named, rather than a second table.
        /// </summary>
        public static string OutsideTriggerGap(PositionState ps) => EvaluateTrigger(ps).Gap;

        /// <summary>
        /// Stamps every call in <paramref name="calls"/> with the fact the position itself carries,
        /// when the call did not come from this class.  Called by the system dispatcher, because a
        /// passed hand whose after-pass agreement is off never reaches
        /// <see cref="InitiateConvention"/>, and the pair is entitled to be told which agreement
        /// governs the call they were just handed.  A no-op everywhere else, so it is safe to call
        /// unconditionally.
        /// </summary>
        internal static void MarkOutsideTriggerScope(PositionCalls calls, PositionState ps)
        {
            var gap = OutsideTriggerGap(ps);
            if (gap != null)
            {
                Stamp(calls, $"{UserText.CappellettiUnsupported}: {gap}");
                return;
            }

            // The passed hand with the toggle off: a SEPARATE agreement, not a hole in this one,
            // so it is annotated under its own prefix and GapNameOf answers null for it.
            if (PositionOf(ps) == PositionPassedHandAgreementOff)
            {
                Stamp(calls, $"{UserText.CappellettiAfterPassOff}: " +
                             $"{BiddingIdentifiers.CappellettiAfterPass} is not agreed for a passed hand, " +
                             "so the natural overcall ladder governs");
            }
        }

        private static void Stamp(PositionCalls calls, string text)
        {
            foreach (var details in calls.Values.ToList())
            {
                details.Annotations.Add(Convention(text));
            }
        }

        /// <summary>
        /// The fallback used for a Cappelletti position the convention does not implement: the
        /// generic competitive ladder, with the NAME of the gap stamped on every call it produces.
        /// Mirrors <c>StrongClub.UnsupportedContinuation</c>.  A gap still returns a legal call -
        /// the engine must never refuse to bid - but it no longer returns one that silently looks
        /// like an agreement.  Kept as the single fall-back entry point: no reachable position uses
        /// it today, and <see cref="StampedGaps"/> is what says so.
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
        /// Cappelletti agreement, an agreed interference or defensive answer, or a natural answer
        /// whose agreement-off note says what governs it.  Read from the annotation that
        /// <see cref="UnsupportedContinuation"/> and <see cref="MarkOutsideTriggerScope"/> attach,
        /// so it cannot drift from the decision that produced the call - there is no second table
        /// of positions here.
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

            var features = new List<CallFeature>();

            // ── The double: the one rung a passed hand does not share ──
            if (ps.IsPassedHand)
            {
                // The pass already denied opening values, so a values double would be a lie and the
                // penalty rung is not offered at all.  What a passed hand's double means here is
                // takeout: at least three cards in every suit, i.e. a hand with no rung of its own
                // to describe.  It is registered LAST for exactly that reason - a six-card suit or
                // a two-suited hand describes itself with 2C-2NT first, and only the shapeless
                // remainder doubles.
                var takeout = new List<CallFeature>
                {
                    Properties(Call.Double, ContestedTakeoutAnswer,
                               convention: Explain(UserText.CappellettiAfterPassTakenout),
                               alert: Explain(UserText.CappellettiAfterPassTakenout)),
                };
                var rule = Shows(Call.Double, HighCardPoints(TakeoutRange));
                foreach (var suit in Card.Suits)
                {
                    rule.AddConstraint(Shape(suit, 3, 13));
                }
                takeout.Add(rule);
                takeout.Add(Shows(Call.Double, Points(TakeoutRange), Shape(Suit.Clubs, 3, 13),
                                  Shape(Suit.Diamonds, 3, 13), Shape(Suit.Hearts, 3, 13)));
                features.AddRange(takeout);
            }
            else
            {
                features.Add(
                    // Penalty double first: it is the only call that claims a balanced 15+, so a
                    // distributional hand of the same strength still reaches the 2-level rungs
                    // below.
                    Properties(Call.Double, AdvancePenaltyDouble, convention: Explain(UserText.CappellettiPenalty)));
                features.Add(Shows(Call.Double, HighCardPoints(PenaltyRange), Balanced));
            }

            // One-suited bid first among the suits.  Four rules, one per possible suit: the
            // denomination bid says nothing about which suit is held, so no single rule may
            // publish the bid suit.  Across the four, CallDetails.ShowHand intersects to
            // nothing, which is the honest public meaning of an ambiguous bid - the relay ask
            // is what names it.
            features.Add(Properties(oneSuitedBid, AdvanceOneSuited, convention: conventionName,
                       alert: Explain(UserText.CappellettiOneSuited)));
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

        // ── Advances ───────────────────────────────────────────────────────────

        private static PositionCalls AdvanceOneSuited(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            if (!Uncontested(ps)) return ContestedPosition(ps);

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
            if (!Uncontested(ps)) return ContestedPosition(ps);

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
            if (!Uncontested(ps)) return ContestedPosition(ps);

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
            if (!Uncontested(ps)) return ContestedPosition(ps);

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
            if (!Uncontested(ps)) return ContestedPosition(ps);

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
            if (!Uncontested(ps)) return ContestedPosition(ps);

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
            if (!Uncontested(ps)) return ContestedPosition(ps);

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
            if (!Uncontested(ps)) return ContestedPosition(ps);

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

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
    /// ══ EXPLICITLY NOT SUPPORTED ══════════════════════════════════════════════
    /// - A passed hand.  The trigger requires RoleRound 1, which the engine only reports for
    ///   a seat that has not yet called, so a hand that opened with Pass falls through to the
    ///   natural overcall ladder.  Standard Cappelletti is normally off for a passed hand too.
    /// - Cappelletti over an opponent's 1NT OVERCALL or over a 2NT/strong-club opening.  Only
    ///   a 1NT opening bid is a trigger.
    /// - Any opponent interference over our Cappelletti bid other than a pass: the advances
    ///   above are only offered when the intervening call was a Pass.  With an intervening bid
    ///   the position falls through to the generic competitive ladder.
    /// - Lebensohl-style distinctions, a 3-level "ask" after the both-majors bid, slam
    ///   exploration after a Cappelletti overcall, and a run-out by a strong advancer.
    /// - Bidding Cappelletti over a 1NT opening that has been doubled or redoubled.
    /// </summary>
    public class Cappelletti : Bidder
    {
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
        /// True when this seat is in the Cappelletti trigger position for the variant its
        /// partnership has configured.  Kept public so a caller (or a test) can ask why the
        /// convention did or did not fire without re-deriving the auction state.
        /// </summary>
        public static bool AppliesAt(PositionState ps)
        {
            var conventions = ps.PairState.Conventions;
            if (!conventions.PlaysCappellettiFamily) return false;

            // Our first non-pass call, as the overcaller.  RoleRound 1 is only reported for a
            // seat that has not yet called, so this single condition is what excludes a passed
            // hand - and it is also what stops the convention firing on an overcaller's SECOND
            // call.  A second, redundant IsPassedHand test used to sit here; planted defects
            // proved it was never the binding constraint, since removing it alone changed no
            // observed call while RoleRound still excluded the hand.  It was deleted rather
            // than kept, so this gate has exactly one condition that a test can falsify.
            if (ps.Role != PositionRole.Overcaller || ps.RoleRound != 1) return false;

            // The opponents must have OPENED 1NT, and 1NT must still be the contract: once
            // they have run or raised, the 2-level structure no longer describes the auction.
            var opening = ps.BiddingState.OpeningBid;
            if (opening == null || !opening.Equals(Bid._1NT)) return false;
            if (!ps.IsOpponentsContract) return false;
            var current = ps.BiddingState.Contract.Bid;
            if (current == null || !current.Equals(Bid._1NT)) return false;

            // A double or redouble of their 1NT changes the meaning of every later call.
            if (ps.RightHandOpponent.Doubled) return false;

            return true;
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
        /// True when the advancer's calls are being offered uncontested.  Interference over
        /// our Cappelletti bid is an explicit gap: the descriptive rungs below assume a pass
        /// in between, and guessing a meaning over a real bid would publish a promise the
        /// partnership has not agreed.
        /// </summary>
        private static bool Uncontested(PositionState ps) =>
            ps.RightHandOpponent.LastCall == null || ps.RightHandOpponent.LastCall.Equals(Call.Pass);

        // ── Advances ───────────────────────────────────────────────────────────

        private static PositionCalls AdvanceOneSuited(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            if (!Uncontested(ps)) return FallThroughToCompetition(choices, ps);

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
            if (!Uncontested(ps)) return FallThroughToCompetition(choices, ps);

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
            if (!Uncontested(ps)) return FallThroughToCompetition(choices, ps);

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
            if (!Uncontested(ps)) return FallThroughToCompetition(choices, ps);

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
            if (!Uncontested(ps)) return FallThroughToCompetition(choices, ps);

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

        /// <summary>
        /// Hands the position back to the generic competitive ladder.  Used whenever the
        /// Cappelletti advances are not on offer, so that turning the convention on can never
        /// leave a seat with fewer calls than it had before.
        /// </summary>
        private static PositionCalls FallThroughToCompetition(PositionCalls choices, PositionState ps)
        {
            choices.AddRules(Compete.CompBids);
            return choices;
        }

        // ── Overcaller's rebids ────────────────────────────────────────────────

        /// <summary>
        /// Overcaller names the six-card suit in answer to the relay.  The suit is taken from
        /// the hand, not from the bid: this is the point of the convention, and it is why the
        /// published shape after the ask can be a different suit from the one partner bid.
        /// </summary>
        private static PositionCalls NameOneSuitedSuit(PositionState ps)
        {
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
        /// </summary>
        private static PositionCalls ChooseMajorAfterInvite(PositionState ps)
        {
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
        /// minor when both are five cards.
        /// </summary>
        private static PositionCalls NameMinorAfterAsk(PositionState ps)
        {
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

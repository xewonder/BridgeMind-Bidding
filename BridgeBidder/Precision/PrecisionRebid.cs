using System.Collections.Generic;
using System.Linq;

namespace BridgeBidding
{
    /// <summary>
    /// The OPENER's rebid after a response to a Precision limited or weak opening.
    ///
    /// This is the second half of the response structure in <see cref="PrecisionRespond"/>:
    /// every response there carries one of these two factories, so a forcing response is always
    /// answered by a Precision agreement rather than by the generic competitive ladder, and a
    /// non-forcing one is only ever raised by a hand that has already been limited.
    ///
    /// ══ DOCUMENTED BASELINE ════════════════════════════════════════════════════════════
    /// The opener has described its strength with its opening bid - 11-15 HCP for a limited
    /// opening, 6-10 for a weak two or a three-level preempt - so the rebid is DESCRIPTIVE,
    /// not exploratory:
    ///
    /// AFTER A FORCING RESPONSE (<see cref="AfterForcingResponse"/>):
    ///   game in partner's suit   8-card fit and a maximum (14+ for a limited opening).
    ///   raise one level          8-card fit and 11-13 HCP.
    ///   rebid own suit           6+ cards (7+ after a preempt, which already promised six).
    ///   cheapest notrump         with the opponents' suits stopped; and then unconditionally,
    ///                            so a one-round force is never answered with a pass.
    ///
    /// AFTER A NON-FORCING RESPONSE (<see cref="AfterSignOff"/>):
    ///   accept partner's three-level suit invitation   8-card fit and a maximum.
    ///   accept partner's 2NT invitation                balanced, stoppers, and a maximum.
    ///   rebid own suit over partner's 1NT sign-off     6+ cards and a maximum.
    ///   Pass                                           every minimum.
    ///
    /// A maximum is 14-15 HCP after a limited opening and 9-10 after a weak two or a preempt,
    /// derived from the opening bid itself rather than from a second copy of the range table.
    ///
    /// ══ EXPLICITLY NOT SUPPORTED ════════════════════════════════════════════════════════
    /// - Any rebid when an opponent has made a real call over partner's response.  Both
    ///   factories hand that position to <see cref="StrongClub.UnsupportedContinuation"/>, which
    ///   is a NAMED gap.  Guessing a competitive agreement here would publish one the pair has
    ///   not made.
    /// - Responder's own rebid after opener's rebid over a limited opening.  That position
    ///   routes to <see cref="PrecisionClub.GetPositionCalls"/> and is likewise a named gap.
    /// - Reverse bids, jump shifts, splinters, fourth-suit forcing, and any slam try.
    /// </summary>
    public class PrecisionRebid : Bidder
    {
        /// <summary>A limited opening's maximum.</summary>
        internal static readonly (int Min, int Max) LimitedMaximum = (14, 15);

        /// <summary>A weak two's or a preempt's maximum.</summary>
        internal static readonly (int Min, int Max) WeakMaximum = (9, 10);

        /// <summary>Below a limited opening's maximum.</summary>
        internal static readonly (int Min, int Max) LimitedMinimum = (11, 13);

        /// <summary>True when RHO made a real bid, which makes this a named gap.</summary>
        private static bool Interfered(PositionState ps) =>
            ps.RightHandOpponent.GetBidHistory(0) is Bid;

        /// <summary>
        /// The top of the range the opener's own opening bid promised.  Taken from the opening
        /// itself so the two tables cannot drift: a weak two or a three-level preempt capped at
        /// 10, anything else capped at 15.  The Precision 2C and 2D openings are limited, not
        /// weak, and are minors, so they correctly take the limited maximum.
        /// </summary>
        private static (int Min, int Max) Maximum(PositionState ps)
        {
            var own = ps.Bid;
            if (own == null) return LimitedMaximum;
            if (own.Level >= 3) return WeakMaximum;
            if (own.Level == 2 && own.Suit is Suit s && s.IsMajor()) return WeakMaximum;
            return LimitedMaximum;
        }

        /// <summary>The suit in the opener's own last call, or null when it was notrump.</summary>
        private static Suit? OwnSuit(PositionState ps) => ps.Bid?.Suit;

        /// <summary>Partner's last call when it was a bid in a suit.</summary>
        private static Bid PartnerLastBid(PositionState ps) => ps.Partner.GetBidHistory(0) as Bid;

        /// <summary>
        /// Opener's rebid after partner made a FORCING response.  Every rung is offered in the
        /// order a Precision pair would consider it - support first, then re-describing the
        /// opener's own length, then notrump - and the notrump rungs end with an unconditional
        /// one so that a hand with no fit, no sixth card and no stopper still answers the force.
        /// </summary>
        public static PositionCalls AfterForcingResponse(PositionState ps)
        {
            if (Interfered(ps)) return StrongClub.UnsupportedContinuation(ps, PrecisionRespond.GapInterference);

            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>();
            var partnerBid = PartnerLastBid(ps);
            var partnerSuit = partnerBid?.Suit;
            var maximum = Maximum(ps);

            // Support partner's suit.  The game rung is declared first so a maximum cannot be
            // caught by the invitational band below it.
            if (partnerSuit is Suit agreed)
            {
                var game = new Bid(agreed.IsMajor() ? 4 : 5, agreed);
                if (ps.IsValidNextCall(game))
                {
                    features.Add(Properties(game, agreeTrump: true,
                                            convention: UserText.PrecisionRebid));
                    features.Add(Shows(game, Shape(agreed, 3, 13), Fit(8, agreed),
                                       HighCardPoints(maximum.Min, 40)));
                }

                var cheap = ps.BiddingState.Contract.NextAvailableBid(agreed);
                if (cheap != null && !cheap.Equals(game) && cheap.Level < game.Level)
                {
                    // A simple raise of a MINOR needs a genuine nine-card fit: partner's
                    // response promised five and three small cards opposite that is not worth
                    // the three level.  A major needs only eight, because partner's five plus
                    // our three is already the fit the pair is playing in.
                    var fit = agreed.IsMajor() ? 8 : 9;
                    features.Add(Properties(cheap, agreeTrump: true,
                                            convention: UserText.PrecisionRebid));
                    features.Add(Shows(cheap, Shape(agreed, 3, 13), Fit(fit, agreed),
                                       HighCardPoints(LimitedMinimum)));
                }
            }

            // Re-describe the opener's own suit.  After a weak two or a preempt the suit was
            // already promised six long, so a rebid has to show a seventh card to say anything.
            if (OwnSuit(ps) is Suit own)
            {
                var required = maximum == WeakMaximum ? 7 : 6;
                var rebid = ps.BiddingState.Contract.NextAvailableBid(own);
                if (rebid != null && rebid.Level <= 3)
                {
                    features.Add(Shows(rebid, Shape(own, required, 13)));
                }
            }

            // Notrump: with a stopper first, then unconditionally.  The unconditional rung is
            // what guarantees the one-round force is answered - without it a hand with no fit,
            // no sixth card and no stopper would fall through to a pass, which converts a
            // forcing response into a sign-off.
            var notrump = ps.BiddingState.Contract.NextAvailableBid(Strain.NoTrump);
            if (notrump != null)
            {
                features.Add(Shows(notrump, Balanced, OppsStopped));
                features.Add(Shows(notrump));
            }

            features.Add(Shows(Call.Pass));

            choices.AddRules(features);
            return choices;
        }

        /// <summary>
        /// Opener's rebid after partner made a NON-FORCING response.  The opener has already
        /// limited its hand and partner has limited theirs, so the only decision left is whether
        /// a maximum accepts an invitation.  A minimum passes: bidding again on a minimum is how
        /// a pair arrives in a game opposite a sign-off.
        /// </summary>
        public static PositionCalls AfterSignOff(PositionState ps)
        {
            if (Interfered(ps)) return StrongClub.UnsupportedContinuation(ps, PrecisionRespond.GapInterference);

            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>();
            var partnerBid = PartnerLastBid(ps);
            var maximum = Maximum(ps);

            if (partnerBid != null)
            {
                if (partnerBid.Suit is Suit invited)
                {
                    // Partner's THREE-level suit bid is the invitation, whether it raised our
                    // own suit (1H-3H, 2H-3H) or preferred one of the suits we promised with a
                    // three-suited 2D (2D-3S).  A two-level suit bid is a sign-off and is passed
                    // even by a maximum, because the pair is already at the level the combined
                    // values support.  Support is asked at two, not three: a preference over the
                    // three-suited 2D is only promised four cards on each side.
                    if (partnerBid.Level >= 3)
                    {
                        var game = new Bid(invited.IsMajor() ? 4 : 5, invited);
                        if (ps.IsValidNextCall(game))
                        {
                            features.Add(Properties(game, agreeTrump: true,
                                                    convention: UserText.PrecisionRebid));
                            features.Add(Shows(game, Shape(invited, 2, 13), Fit(8, invited),
                                               HighCardPoints(maximum.Min, 40)));
                        }
                    }
                }
                else if (partnerBid.Strain == Strain.NoTrump)
                {
                    // 2NT is the invitational band; 3NT is the game one and is passed.  No shape
                    // requirement on the acceptance: a maximum (14-15) opposite partner's 13-15
                    // is 27-30 points, which is 3NT whatever the opener's distribution, and
                    // demanding "balanced" would strand a 4-4-4-1 maximum in 2NT.
                    if (partnerBid.Level == 2 && ps.IsValidNextCall(Bid._3NT))
                    {
                        features.Add(Shows(Bid._3NT, OppsStopped,
                                           HighCardPoints(maximum.Min, 40)));
                    }
                    // Over a 1NT sign-off a maximum with a sixth card re-describes the opening
                    // suit rather than letting the pair play notrump with a known fit nowhere.
                    else if (partnerBid.Level == 1 && OwnSuit(ps) is Suit own)
                    {
                        var rebid = ps.BiddingState.Contract.NextAvailableBid(own);
                        if (rebid != null && rebid.Level == 2)
                        {
                            features.Add(Shows(rebid, Shape(own, 6, 13),
                                               HighCardPoints(maximum.Min, 40)));
                        }
                    }
                }
            }

            features.Add(Shows(Call.Pass));
            choices.AddRules(features);
            return choices;
        }
    }
}

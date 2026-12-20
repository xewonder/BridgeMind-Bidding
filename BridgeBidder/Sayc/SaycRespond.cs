using System.Collections.Generic;

namespace BridgeBidding
{
    /// <summary>
    /// Responses to the SAYC one-level suit openings - the half of the system that differs
    /// from the standard 2/1 structure.  The openings themselves are shared (5-card majors,
    /// prepared minors, 15-17 1NT, 20-21 2NT, strong 2C, weak twos); see <see cref="SaycOpen"/>.
    ///
    /// ══ DOCUMENTED BASELINE: "BridgeMind SAYC v1" responses ═══════════════════════
    /// All ranges are starting points except the raises, which are dummy points in the agreed
    /// suit.  The agreements that DIFFER from the standard structure are:
    ///   - A new suit at the TWO level is 10+ HCP and forcing ONE round, NOT game forcing.
    ///     (The standard structure plays it as 13+ game forcing.)  Its continuation reuses the
    ///     natural non-GF rebid chain, so the pair can stop below game.
    ///   - The 1NT response over a MAJOR is 6-10 and NON-FORCING; the opener may always pass.
    ///     (The standard structure plays it 6-12 semi-forcing.)
    ///   - Jump shifts are STRONG (16+ HCP, a good five-card suit, game forcing), not weak.
    ///   - Jacoby 2NT is NOT agreed: the 2NT response over a major is natural and invitational
    ///     (11-12), and 3NT is 13-15 balanced, to play.
    ///   - The 3NT response over a minor is 13-15 balanced.
    ///   - A limit raise of a major (3M, 11-12 dummy points, 4+ trumps) takes PRIORITY over a
    ///     two-level new-suit response.  Because SAYC's new suit is only 10+ (not game forcing),
    ///     an invitational hand with a fit describes the fit immediately; there is no Jacoby 2NT
    ///     or Bergen raise to show it later.  Stronger hands (14+ dummy) still start with a new suit.
    ///   - Minor-suit raises count DUMMY points (like the major raises), not starting points.
    ///   - Over 1D the response priority is: a 4-card major first (6+), then a diamond raise
    ///     (5-card support, dummy points), then a notrump response (6-12, no 4-card major);
    ///     the 10+ forcing 2C is the residual call and never steals one of those descriptions.
    ///
    /// ══ WHAT IS DELIBERATELY SHARED ═══════════════════════════════════════════════
    /// The one-level new-suit responses (6+, forcing one round), the limit raises (2M 6-10,
    /// 3M 11-12 dummy), the passed-hand rungs, and the natural rebid chain
    /// (<see cref="OpenBid2.ResponderChangedSuits"/> -> <see cref="RespondBid2.SecondBid"/>) are
    /// the standard agreements and are reused unchanged.  Responses over an opponent's
    /// intervention reuse <see cref="Respond.OppsInterferred"/>, whose immediate bids are
    /// natural competitive bidding.
    ///
    /// ══ EXPLICITLY NOT SUPPORTED ══════════════════════════════════════════════════
    /// - Jacoby 2NT, Bergen raises, Drury, splinters, and inverted minors.
    /// - A forcing 1NT over a major (SAYC's is non-forcing by design).
    /// - Responder's third and later calls in complex sequences; those fall through to the
    ///   generic competitive ladder and are named as gaps by <see cref="Sayc"/>.
    /// </summary>
    public class SaycRespond : Bidder
    {
        static protected (int, int) RespondPass = (0, 5);
        static protected (int, int) Respond1Level = (6, 40);
        static protected (int, int) Raise1 = (6, 10);
        static protected (int, int) LimitRaise = (11, 12);
        // SAYC: a two-level new suit is 10+, forcing one round (the standard structure uses 13+ GF).
        static protected (int, int) NewSuit2Level = (10, 40);
        static protected (int, int) LimitRaiseOrBetter = (11, 40);
        // SAYC: 3NT is 13-15 balanced (the standard structure uses 13-16).
        static protected (int, int) RaiseTo3NT = (13, 15);
        static protected (int, int) Weak4Level = (0, 10);
        static protected (int, int) MediumHand = (11, 13);
        static protected (int, int) MaxPassed = (10, 11);
        static protected (int, int) Weak5Level = (0, 10);

        static protected (int, int) Respond1NTOverMinor = (6, 10);
        static protected (int, int) Respond2NTOverMinor = (11, 12);
        static protected (int, int) Respond3NTOverClubs = (13, 15);
        // SAYC: 1NT over a major is 6-10 NON-forcing; 2NT is natural invitational 11-12.
        static protected (int, int) Respond1NTOverMajor = (6, 10);
        static protected (int, int) Respond2NTOverMajor = (11, 12);
        // SAYC: strong jump shift, game forcing (the standard structure plays weak jump shifts).
        static protected (int, int) StrongJumpShiftPoints = (16, 40);

        /// <summary>
        /// STRONG jump shifts: a single jump in a new suit shows 16+ HCP, a good five-card suit,
        /// and is game forcing.  Replaces the standard <see cref="Respond.WeakJumpShift"/>.
        /// </summary>
        public static IEnumerable<CallFeature> StrongJumpShift(Suit openSuit)
        {
            var bids = new List<CallFeature>();
            foreach (var suit in Card.Suits)
            {
                if (suit == openSuit) continue;
                foreach (var level in new[] { 2, 3 })
                {
                    var bid = new Bid(level, suit);
                    bids.Add(Properties(bid, SaycRebid.AfterStrongJumpShift, forcingToGame: true,
                                        announce: UserText.SaycStrongJumpShift));
                    bids.Add(Shows(bid, IsSingleJump, Points(StrongJumpShiftPoints), Shape(5, 10), GoodPlusSuit));
                }
            }
            return bids;
        }

        // ── 1C ────────────────────────────────────────────────────────────────────
        public static PositionCalls OneClub(PositionState ps)
        {
            if (!ps.RHO.Passed) return Respond.OppsInterferred(ps, Suit.Clubs);

            var choices = new PositionCalls(ps);
            if (ps.IsPassedHand)
            {
                choices.AddRules(new CallFeature[]
                {
                    PartnerBids(OpenBid2.ResponderChangedSuits),
                    Shows(Bid._1D, Points(Respond1Level), Shape(5, 10), LongestMajor(3)),
                    Shows(Bid._1H, Points(Respond1Level), Shape(4), Shape(Suit.Spades, 0, 4)),
                    Shows(Bid._1H, Points(Respond1Level), Shape(5, 10), LongerThan(Suit.Spades)),
                    Shows(Bid._1S, Points(Respond1Level), Shape(4, 10), LongerOrEqualTo(Suit.Hearts)),
                    Properties(new[] { Bid._2C, Bid._3C, Bid._4C, Bid._5C }, OpenBid2.ResponderRaisedMinor, agreeTrump: true),
                    Shows(Bid._2C, DummyPoints(Raise1), Shape(5), LongestMajor(3)),
                    Shows(Bid._3C, DummyPoints(LimitRaise), Shape(5), LongestMajor(3)),
                    Shows(Bid._5C, Points(Weak5Level), Shape(7, 10)),
                    Shows(Bid._4C, Points(Weak4Level), Shape(6)),
                });
            }
            else
            {
                choices.AddRules(SolidSuit.Bids);
                choices.AddRules(new CallFeature[]
                {
                    Properties(new[] { Bid._1D, Bid._1H, Bid._1S }, OpenBid2.ResponderChangedSuits, forcing1Round: true),
                    Shows(Bid._1D, Points(Respond1Level), Shape(5, 10), LongestMajor(3)),
                    Shows(Bid._1D, Points(LimitRaiseOrBetter), Shape(5, 10), LongerThan(Suit.Hearts), LongerThan(Suit.Spades)),
                    Shows(Bid._1H, Points(Respond1Level), Shape(4), Shape(Suit.Spades, 0, 4)),
                    Shows(Bid._1H, Points(Respond1Level), Shape(5, 10), LongerThan(Suit.Spades)),
                    Shows(Bid._1S, Points(Respond1Level), Shape(4, 10), LongerOrEqualTo(Suit.Hearts)),
                    Properties(new[] { Bid._2C, Bid._3C, Bid._4C, Bid._5C }, OpenBid2.ResponderRaisedMinor, agreeTrump: true),
                    Shows(Bid._2C, DummyPoints(Raise1), Shape(5), LongestMajor(3)),
                    Shows(Bid._3C, DummyPoints(LimitRaise), Shape(5), LongestMajor(3)),
                    Shows(Bid._5C, Points(Weak5Level), Shape(7, 10)),
                    Shows(Bid._4C, Points(Weak4Level), Shape(6)),
                });
            }
            choices.AddRules(NoTrumpResponsesToMinor(Suit.Clubs));
            choices.AddRules(StrongJumpShift(Suit.Clubs));
            choices.AddPassRule(Points(RespondPass));
            return choices;
        }

        // ── 1D ────────────────────────────────────────────────────────────────────
        public static PositionCalls OneDiamond(PositionState ps)
        {
            if (!ps.RHO.Passed) return Respond.OppsInterferred(ps, Suit.Diamonds);

            var choices = new PositionCalls(ps);
            choices.AddRules(SolidSuit.Bids);
            Bid[] raises = { Bid._2D, Bid._3D, Bid._4D, Bid._5D };
            Bid[] forcingBids = { Bid._1H, Bid._1S };
            choices.AddRules(new CallFeature[]
            {
                Properties(raises, OpenBid2.ResponderRaisedMinor, agreeTrump: true),
                Properties(forcingBids, OpenBid2.ResponderChangedSuits, forcing1Round: true),
                // SAYC response priority over 1D: a 4-card major comes FIRST (6+), then a
                // diamond raise with 5-card support (dummy points), then a notrump response
                // with 6-12 and no 4-card major.  The 2C forcing bid is declared LAST (below):
                // it must not steal a major-suit response, a limit raise, or a balanced
                // invitational 2NT from a hand that has a better descriptive call.
                Shows(Bid._1H, Points(Respond1Level), Shape(4), Shape(Suit.Spades, 0, 4)),
                Shows(Bid._1H, Points(Respond1Level), Shape(5, 10), LongerThan(Suit.Spades)),
                Shows(Bid._1S, Points(Respond1Level), Shape(4, 10), LongerOrEqualTo(Suit.Hearts)),
                Shows(Bid._2D, DummyPoints(Raise1), Shape(5), LongestMajor(3)),
                Shows(Bid._3D, DummyPoints(LimitRaise), Shape(5), LongestMajor(3)),
                Shows(Bid._5D, Points(Weak5Level), Shape(7, 10)),
                Shows(Bid._4D, Points(Weak4Level), Shape(6)),
            });
            choices.AddRules(NoTrumpResponsesToMinor(Suit.Diamonds));
            // Strong jump shifts (16+, a good 5+ card suit) are declared BEFORE the residual 2C:
            // a strong hand with no 4-card major ALSO satisfies the 2C rule below, and must jump
            // shift (the SAYC agreement) rather than be stolen by the residual forcing 2C.
            choices.AddRules(StrongJumpShift(Suit.Diamonds));
            choices.AddRules(new CallFeature[]
            {
                // SAYC: 2C is 10+, forcing ONE round (not game forcing).  It is the residual
                // forcing response: no 4-card major (those responded above), no 5-card diamond
                // support, not a 6-12 notrump hand, and not a strong jump shift (declared above).
                // Properties and rule stay in the SAME AddRules: a properties-only call is dropped
                // by CallGroup.
                Properties(Bid._2C, OpenBid2.ResponderChangedSuits, forcing1Round: true,
                           announce: UserText.SaycTwoLevelNewSuit),
                Shows(Bid._2C, Points(NewSuit2Level), LongestMajor(3)),
            });
            choices.AddRules(new CallFeature[] { Shows(Bid.Pass, Points(RespondPass)) });
            return choices;
        }

        // ── 1H ────────────────────────────────────────────────────────────────────
        public static PositionCalls OneHeart(PositionState ps)
        {
            if (!ps.RHO.Passed) return Respond.OppsInterferred(ps, Suit.Hearts);

            var choices = new PositionCalls(ps);
            var raises = new Call[] { Bid._2H, Bid._3H, Bid._4H };
            if (ps.IsPassedHand)
            {
                choices.AddRules(
                    PartnerBids(OpenBid2.ResponderChangedSuits),
                    Properties(raises, OpenBid2.ResponderRaisedMajor, agreeTrump: true),
                    Shows(Bid._2H, DummyPoints(Raise1), Shape(3, 5)),
                    Shows(Bid._3H, DummyPoints(MediumHand), Shape(3, 5)),
                    Shows(Bid._4H, Points(Weak4Level), Shape(5, 10)),
                    Shows(Bid._1S, Shape(4, 10), Points(Respond1Level), Shape(Suit.Hearts, 0, 3)),
                    Shows(Bid._2C, Points(MaxPassed), Shape(5, 10)),
                    Shows(Bid._2D, Points(MaxPassed), Shape(5, 10)),
                    Shows(Bid._1NT, Points(6, 10), Shape(Suit.Hearts, 0, 2), Shape(Suit.Spades, 0, 3)),
                    Shows(Bid._2NT, Points(11, 12), Shape(Suit.Hearts, 0, 2), Shape(Suit.Spades, 0, 3))
                );
            }
            else
            {
                choices.AddRules(SolidSuit.Bids);
                // NO Jacoby 2NT in SAYC: the 2NT response below is natural and invitational.
                Bid[] twoLevelSuits = { Bid._2C, Bid._2D };
                choices.AddRules(
                    PartnerBids(OpenBid2.ResponderChangedSuits),
                    // SAYC: a two-level new suit is 10+, forcing ONE round (not game forcing).
                    Properties(twoLevelSuits, OpenBid2.ResponderChangedSuits, forcing1Round: true,
                               announce: UserText.SaycTwoLevelNewSuit),

                    // SAYC: with 4+ hearts and limit-raise values (11-12 dummy points) the
                    // direct limit raise is the agreement - there is no Jacoby 2NT or Bergen
                    // raise to describe the fit, so 3H must not be stolen by a 10+ two-level
                    // new suit.  Stronger hands (14+ dummy) still start with a new suit.
                    Shows(Bid._3H, DummyPoints(MediumHand), Shape(4, 5)),

                    Shows(Bid._2C, Points(NewSuit2Level), LongerThan(Suit.Diamonds), Shape(Suit.Spades, 0, 4)),
                    Shows(Bid._2C, Points(NewSuit2Level), Shape(4), LongerOrEqualTo(Suit.Diamonds), Shape(Suit.Spades, 0, 4)),
                    Shows(Bid._2C, DummyPoints(Suit.Hearts, NewSuit2Level), LongerThan(Suit.Diamonds), Shape(Suit.Spades, 0, 4)),
                    Shows(Bid._2C, DummyPoints(Suit.Hearts, NewSuit2Level), Shape(4), LongerOrEqualTo(Suit.Diamonds), Shape(Suit.Spades, 0, 4)),
                    Shows(Bid._2D, Points(NewSuit2Level), LongerOrEqualTo(Suit.Clubs), Shape(Suit.Spades, 0, 4)),
                    Shows(Bid._2D, DummyPoints(Suit.Hearts, NewSuit2Level), LongerOrEqualTo(Suit.Clubs), Shape(Suit.Spades, 0, 4)),

                    Properties(raises, OpenBid2.ResponderRaisedMajor, agreeTrump: true),
                    Shows(Bid._2H, DummyPoints(Raise1), Shape(3, 5)),
                    Shows(Bid._4H, Points(Weak4Level), Shape(5, 10)),

                    Properties(Bid._1S, forcing1Round: true),
                    Shows(Bid._1S, Points(Respond1Level), Shape(4, 10), Shape(Suit.Hearts, 0, 3)),

                    // SAYC: 1NT over a major is 6-10 NON-forcing.
                    Properties(Bid._1NT, SaycRebid.AfterNonForcing1NT, announce: UserText.SaycNonForcing1NT),
                    Shows(Bid._1NT, Points(Respond1NTOverMajor), Shape(Suit.Hearts, 0, 3), Shape(Suit.Spades, 0, 3)),

                    // SAYC: natural invitational 2NT (11-12) and 13-15 balanced 3NT.
                    Properties(Bid._2NT, SaycRebid.AfterNaturalNT),
                    Shows(Bid._2NT, Points(Respond2NTOverMajor), Flat, Shape(Suit.Hearts, 0, 2)),
                    Properties(Bid._3NT, SaycRebid.AfterNaturalNT),
                    Shows(Bid._3NT, Flat, Points(RaiseTo3NT))
                );
                choices.AddRules(StrongJumpShift(Suit.Hearts));
            }
            choices.AddPassRule(Points(RespondPass));
            return choices;
        }

        // ── 1S ────────────────────────────────────────────────────────────────────
        public static PositionCalls OneSpade(PositionState ps)
        {
            if (!ps.RHO.Passed) return Respond.OppsInterferred(ps, Suit.Spades);

            var choices = new PositionCalls(ps);
            Bid[] raises = { Bid._2S, Bid._3S, Bid._4S };
            if (ps.IsPassedHand)
            {
                choices.AddRules(new CallFeature[]
                {
                    PartnerBids(OpenBid2.ResponderChangedSuits),
                    Properties(raises, OpenBid2.ResponderRaisedMajor, agreeTrump: true),
                    Shows(Bid._2S, DummyPoints(6, 10), Shape(3, 5)),
                    Shows(Bid._3S, DummyPoints(11, 12), Shape(3, 5)),
                    Shows(Bid._4S, Points(Weak4Level), Shape(5, 10)),
                    Shows(Bid._2C, Points(MaxPassed), Shape(5, 10)),
                    Shows(Bid._2D, Points(MaxPassed), Shape(5, 10)),
                    Shows(Bid._2H, Points(MaxPassed), Shape(5, 10)),
                    Shows(Bid._1NT, Points(6, 10), Shape(Suit.Spades, 0, 2)),
                    Shows(Bid._2NT, Points(11, 12), Shape(Suit.Spades, 0, 2)),
                });
            }
            else
            {
                choices.AddRules(SolidSuit.Bids);
                // NO Jacoby 2NT in SAYC.
                Bid[] twoLevelBids = { Bid._2C, Bid._2D, Bid._2H };
                choices.AddRules(
                    PartnerBids(OpenBid2.ResponderChangedSuits),
                    // SAYC: a two-level new suit is 10+, forcing ONE round (not game forcing).
                    Properties(twoLevelBids, OpenBid2.ResponderChangedSuits, forcing1Round: true,
                               announce: UserText.SaycTwoLevelNewSuit),

                    // SAYC: with 4+ spades and limit-raise values (11-12 dummy points) the
                    // direct limit raise is the agreement - there is no Jacoby 2NT or Bergen
                    // raise to describe the fit, so 3S must not be stolen by a 10+ two-level
                    // new suit.  Stronger hands (14+ dummy) still start with a new suit.
                    Shows(Bid._3S, DummyPoints(MediumHand), Shape(4, 5)),

                    Shows(Bid._2C, Points(NewSuit2Level), LongerThan(Suit.Diamonds), Shape(Suit.Hearts, 0, 4)),
                    Shows(Bid._2C, Points(NewSuit2Level), Shape(4), LongerOrEqualTo(Suit.Diamonds), Shape(Suit.Hearts, 0, 4)),
                    Shows(Bid._2C, DummyPoints(Suit.Spades, NewSuit2Level), LongerThan(Suit.Diamonds), Shape(Suit.Hearts, 0, 4)),
                    Shows(Bid._2C, DummyPoints(Suit.Spades, NewSuit2Level), Shape(4), LongerOrEqualTo(Suit.Diamonds), Shape(Suit.Hearts, 0, 4)),
                    Shows(Bid._2D, Points(NewSuit2Level), LongerOrEqualTo(Suit.Clubs), Shape(Suit.Hearts, 0, 4)),
                    Shows(Bid._2D, DummyPoints(Suit.Spades, NewSuit2Level), LongerOrEqualTo(Suit.Clubs), Shape(Suit.Hearts, 0, 4)),
                    Shows(Bid._2H, Shape(5, 10), Points(NewSuit2Level)),

                    Properties(raises, OpenBid2.ResponderRaisedMajor, agreeTrump: true),
                    Shows(Bid._2S, DummyPoints(Raise1), Shape(3, 5)),
                    Shows(Bid._4S, Points(Weak4Level), Shape(5, 10)),

                    // SAYC: 1NT over a major is 6-10 NON-forcing.
                    Properties(Bid._1NT, SaycRebid.AfterNonForcing1NT, announce: UserText.SaycNonForcing1NT),
                    Shows(Bid._1NT, Points(Respond1NTOverMajor), Shape(Suit.Spades, 0, 3)),

                    // SAYC: natural invitational 2NT (11-12) and 13-15 balanced 3NT.
                    Properties(Bid._2NT, SaycRebid.AfterNaturalNT),
                    Shows(Bid._2NT, Points(Respond2NTOverMajor), Flat, Shape(Suit.Spades, 0, 2)),
                    Properties(Bid._3NT, SaycRebid.AfterNaturalNT),
                    Shows(Bid._3NT, Flat, Points(RaiseTo3NT))
                );
                choices.AddRules(StrongJumpShift(Suit.Spades));
            }
            choices.AddPassRule(Points(RespondPass));
            return choices;
        }

        // ── notrump responses to a minor ──────────────────────────────────────────
        private static IEnumerable<CallFeature> NTResponseToMinor(Suit minor, int level, (int, int) pointRange, PositionCallsFactory partnerBids)
        {
            var bid = new Bid(level, Strain.NoTrump);
            var rule = Shows(bid, Points(pointRange), Shape(Suit.Hearts, 0, 3), Shape(Suit.Spades, 0, 3));
            if (minor == Suit.Clubs) rule.AddConstraint(Shape(Suit.Diamonds, 0, 4));
            return new CallFeature[]
            {
                PartnerBids(bid, partnerBids),
                rule
            };
        }

        protected static IEnumerable<CallFeature> NoTrumpResponsesToMinor(Suit minor)
        {
            var bids = new List<CallFeature>();
            bids.AddRange(NTResponseToMinor(minor, 1, Respond1NTOverMinor, SaycRebid.AfterNaturalNT));
            bids.AddRange(NTResponseToMinor(minor, 2, Respond2NTOverMinor, SaycRebid.AfterNaturalNT));
            if (minor == Suit.Clubs)
            {
                bids.AddRange(NTResponseToMinor(minor, 3, Respond3NTOverClubs, SaycRebid.AfterNaturalNT));
            }
            return bids;
        }
    }
}

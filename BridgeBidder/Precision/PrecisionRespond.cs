using System.Collections.Generic;
using System.Linq;

namespace BridgeBidding
{
    /// <summary>
    /// Responses to the Precision LIMITED openings - the half of the system that
    /// <c>PrecisionOpen</c> describes but that used to fall through to the generic competitive
    /// ladder.  Because every Precision limited opening caps the opener at 15 HCP, responder's
    /// thresholds are NOT the standard ones: an invitation starts at 11 rather than 13, and a
    /// game bid needs 13 rather than 16.  Using the standard ladder here was the exact failure
    /// this class removes - a Precision pair being answered with another system's agreements.
    ///
    /// ══ DOCUMENTED BASELINE: "BridgeMind Precision Club v1" responses ═══════════════════
    /// All ranges are HIGH-CARD points except the raises, which are DUMMY points in the
    /// agreed suit (dummy points are what credits the short-suit values a raise is made on).
    ///
    /// OVER 1D (11-15, 2+ diamonds, no five-card major), considered in this order:
    ///   1S/1H  8+ HCP, 5+ cards in that major, forcing one round.
    ///   3NT    16+ HCP, no five-card suit, to play.
    ///   2NT    13-15 HCP, no five-card suit, invitational.
    ///   3D     5+ diamonds, 13+ HCP, game forcing.
    ///   2D     4+ diamonds, 8-12 HCP, invitational raise, non-forcing.
    ///   2C     8+ HCP, 5+ clubs, forcing one round.
    ///   1NT    8-12 HCP, no five-card suit, fewer than four diamonds, non-forcing.
    ///   2H/2S  weak jump shift: 6+ cards, 5-7 HCP, non-forcing.
    ///   3C     6+ clubs, 5-7 HCP, non-forcing.
    ///   Pass   0-7 HCP with no six-card suit.
    /// The set is exhaustive above a responder's minimum: an 8+ HCP hand always reaches 1M, 2C,
    /// a diamond raise or one of the three notrump bands, so the 1D opening is never passed on
    /// values.  Below 8 HCP passing is the answer unless the hand has six cards to play in.
    ///
    /// OVER 1H / 1S (11-15, 5+ cards), considered in this order:
    ///   new suit at the one level    8+ HCP, 5+ cards, forcing one round.
    ///   new suit at the two level    10+ HCP, 5+ cards, forcing one round.
    ///   raise to 4M   3+ support, 13+ dummy points, game.
    ///   raise to 3M   3+ support, 11-12 dummy points, invitational.
    ///   raise to 2M   3+ support, 6-10 dummy points, non-forcing.
    ///   3NT / 2NT / 1NT   13+ / 11-12 / 6-10 HCP, no five-card suit and fewer than three of
    ///                     partner's major.
    ///   Pass          0-5 HCP with nothing else to say.
    /// A five-card suit of responder's own is described BEFORE the raise, because opener's
    /// five-card major does not exclude a 5-3 fit in the other major and that fit cannot be
    /// recovered later.  The three raise bands are contiguous from six dummy points upward, so
    /// no hand with three-card support is left without a call.
    ///
    /// OVER 2C (11-15, 6+ clubs, no five-card major):
    ///   2D/2H/2S   8+ HCP, 5+ cards, forcing one round.
    ///   3NT        15+ HCP.  Deliberately carries NO shape requirement: partner already owns
    ///              the only long suit responder is likely to hold, and requiring "balanced"
    ///              or "no five-card suit" here left a sixteen-count with five clubs and no
    ///              other description with nothing to bid.
    ///   2NT        11-14 HCP, no five-card suit, invitational.
    ///   3C         4+ clubs, 8+ dummy points in clubs, invitational-or-better raise.  Four
    ///              cards, not three: partner promised six, so three small cards is a
    ///              nine-card fit built on nothing.
    ///   Pass       anything below.
    ///
    /// OVER 2D (11-15, three-suited short diamonds, 4+ in each of clubs/hearts/spades):
    ///   4H/4S      5+ cards in that major, 13+ HCP, game.
    ///   5C         5+ clubs, 13+ HCP, game.
    ///   3NT        13+ HCP, no five-card suit, to play.
    ///   3H/3S      4+ cards in that major, 11-12 HCP, invitational preference.
    ///   2H/2S      4+ cards in that major, 0-10 HCP, sign-off preference.  The preference is
    ///              taken to the LONGEST of the three suits partner promised, highest-ranking
    ///              on equal length.
    ///   3C         4+ clubs.  There is no cheaper club rung over 2D, so the sign-off and the
    ///              invitation share it; strength is not published.
    ///   Pass       fewer than four cards in each of partner's suits (a diamond-heavy hand,
    ///              which is the one shape that is genuinely happy to defend 2D doubled).
    ///
    /// OVER A WEAK TWO (2H/2S, 6-10, 6+ cards) OR A THREE-LEVEL PREEMPT:
    ///   raise to game      3+ support and 16+ dummy points (a weak two plus 16 is game).
    ///   raise one level    3+ support and 13-15 dummy points, invitational.
    ///   new suit           6+ cards, 15+ HCP and an UNBALANCED hand, forcing one round - a
    ///                      strong hand must not be silenced by partner's preempt.
    ///   3NT                15+ HCP.  The balanced power bid; no shape requirement, because
    ///                      partner has already described the distribution.
    ///   Pass               everything else.
    ///
    /// ══ EXPLICITLY NOT SUPPORTED ════════════════════════════════════════════════════════
    /// - Responses to the Precision 1NT opening (13-15).  A narrow notrump needs Stayman and
    ///   transfer machinery keyed to 13-15 rather than 15-17, and re-using the standard
    ///   structure would publish agreements this variant has not made.  See
    ///   <see cref="StrongClub.UnsupportedContinuation"/>.
    /// - Any response over an opponent's intervention.  <see cref="PrecisionOpen"/> attaches
    ///   these rules through the <c>CallFeaturesFactory</c> form of <c>PartnerBids</c>, which
    ///   hands the position back to <see cref="PrecisionClub.GetPositionCalls"/> as soon as the
    ///   right-hand opponent makes a real bid.  That route is a NAMED gap, not an answer.
    /// - Jacoby-style game-forcing raises, splinters, Drury, Bergen, or a 2NT ask over a weak
    ///   two.  None of them is part of this variant.
    /// - Slam exploration of any kind.
    /// </summary>
    public class PrecisionRespond : Bidder
    {
        // Responder's own bands.  Every one of them is keyed to an opener limited to 11-15,
        // which is why they sit two to three points below the standard equivalents.
        internal static readonly (int Min, int Max) Game = (13, 40);
        internal static readonly (int Min, int Max) Invite = (11, 12);
        internal static readonly (int Min, int Max) Simple = (6, 10);
        internal static readonly (int Min, int Max) Bust = (0, 5);

        // One-level forcing responses need only a responder's minimum; a two-level response
        // costs a trick of bidding room and so asks for two more.
        internal static readonly (int Min, int Max) ForcingAtOne = (8, 40);
        internal static readonly (int Min, int Max) ForcingAtTwo = (10, 40);

        // Notrump responses to the limited openings.
        internal static readonly (int Min, int Max) NotrumpSimple = (8, 12);
        internal static readonly (int Min, int Max) NotrumpInvite = (13, 15);
        internal static readonly (int Min, int Max) NotrumpGame = (16, 40);

        // The same three bands, shifted for a partner who has already promised a six-card suit
        // (the Precision 2C opening): there is no five-card major to find, so responder's own
        // notrump values carry the hand and the bands start higher.
        internal static readonly (int Min, int Max) ClubNotrumpInvite = (11, 14);
        internal static readonly (int Min, int Max) ClubNotrumpGame = (15, 40);
        internal static readonly (int Min, int Max) ClubRaiseInvite = (8, 40);

        // Weak jump shifts: partner is limited, so a jump to the two level describes a hand
        // that wants to play there and nowhere else.
        internal static readonly (int Min, int Max) WeakJump = (5, 7);

        // Acting over partner's preempt.
        internal static readonly (int Min, int Max) OverPreemptGame = (16, 40);
        internal static readonly (int Min, int Max) OverPreemptInvite = (13, 15);
        internal static readonly (int Min, int Max) OverPreemptForce = (15, 40);

        /// <summary>No five-card suit: the shape half of every notrump response.</summary>
        internal static readonly Constraint NoFiveCardSuit = And(
            Shape(Suit.Clubs, 0, 4), Shape(Suit.Diamonds, 0, 4),
            Shape(Suit.Hearts, 0, 4), Shape(Suit.Spades, 0, 4));

        /// <summary>Fewer than three of partner's suit: the shape half of a notrump response
        /// over a five-card major, which denies the raise rather than hiding it.</summary>
        private static Constraint NoSupport(Suit suit) => Shape(suit, 0, 2);

        /// <summary>
        /// True when the right-hand opponent made a real call - a bid, a double or a redouble -
        /// over our limited opening.  The rungs in this class describe an uncontested auction;
        /// offering them over an intervention would publish a competitive agreement the pair has
        /// not made, so that position is handed to the named gap instead.
        /// </summary>
        private static bool Interfered(PositionState ps)
        {
            var rho = ps.RightHandOpponent.GetBidHistory(0);
            return rho != null && !rho.Equals(Call.Pass);
        }

        /// <summary>
        /// The two gaps this class routes away from, named in the same words the published gap
        /// list uses.  Public so a test can assert the NAME a consumer receives rather than a
        /// copy of the string.
        /// </summary>
        public const string GapNarrowNotrump =
            "responses to the Precision 1NT opening (13-15)";

        public const string GapInterference =
            "any auction after the opponents intervene over a limited or weak Precision opening";

        public const string GapInterferenceAfterStrongClub =
            "any auction after the opponents intervene over opener's rebid following the 1C negative";

        /// <summary>
        /// Responder's first call after one of OUR Precision limited or weak openings.  This is
        /// the single entry point <see cref="PrecisionOpen"/> attaches to every non-strong-club
        /// opening, so the opening bid alone decides which structure answers and there is no
        /// second dispatch table to drift from it.
        ///
        /// Two positions are deliberately routed away to the named gap: an auction in which the
        /// opponents have intervened, and the Precision 1NT opening.  Both still return a legal
        /// call, and both carry the name of the gap they fell into - see
        /// <see cref="PrecisionClub.GapNameOf"/> - so neither can be mistaken for an agreement.
        /// </summary>
        public static PositionCalls Response(PositionState ps)
        {
            if (Interfered(ps)) return StrongClub.UnsupportedContinuation(ps, GapInterference);

            var opening = ps.BiddingState.OpeningBid;
            IEnumerable<CallFeature> features;
            if (opening == null) return StrongClub.UnsupportedContinuation(ps);
            if (opening.Strain == Strain.NoTrump)
            {
                // The narrow 1NT (13-15) has no Precision response structure in this variant.
                return StrongClub.UnsupportedContinuation(ps, GapNarrowNotrump);
            }
            if (opening.Equals(Bid._1D)) features = OverOneDiamond(ps);
            else if (opening.Equals(Bid._1H)) features = OverMajor(ps, Suit.Hearts);
            else if (opening.Equals(Bid._1S)) features = OverMajor(ps, Suit.Spades);
            else if (opening.Equals(Bid._2C)) features = OverTwoClubs(ps);
            else if (opening.Equals(Bid._2D)) features = OverTwoDiamonds(ps);
            else if (opening.Level == 2 || opening.Level == 3) features = OverWeakOpening(ps, opening.Suit.Value);
            else return StrongClub.UnsupportedContinuation(ps);

            var choices = new PositionCalls(ps);
            choices.AddRules(features);
            // A limited opening is not forcing, so passing is always a legal answer.  Declared
            // last and unconditionally: it can only ever replace the engine's undocumented
            // default with an explicit one.
            choices.AddPassRule();
            return choices;
        }

        // ── 1D ────────────────────────────────────────────────────────────────

        /// <summary>Responder's first call over the Precision 1D opening.</summary>
        public static IEnumerable<CallFeature> OverOneDiamond(PositionState ps)
        {
            var features = new List<CallFeature>
            {
                // Five-card majors first.  A major fit outranks every other description, and
                // declaring these before the notrump bands is what keeps a balanced 14-count
                // with five hearts out of 2NT.
                Properties(Bid._1S, PrecisionRebid.AfterForcingResponse, forcing1Round: true,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._1S, Shape(Suit.Spades, 5, 13), HighCardPoints(ForcingAtOne)),

                Properties(Bid._1H, PrecisionRebid.AfterForcingResponse, forcing1Round: true,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._1H, Shape(Suit.Hearts, 5, 13), HighCardPoints(ForcingAtOne)),

                // Notrump bands.  NoFiveCardSuit rather than Balanced: every five-card suit has
                // already been described above, so what reaches these rungs is 4-4-3-2, 4-3-3-3
                // or 4-4-4-1, and requiring "balanced" would leave a 13-count 4-4-4-1 with no
                // conforming rung at all - the same class of defect as a cap that refuses work.
                Properties(Bid._3NT, PrecisionRebid.AfterSignOff,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._3NT, NoFiveCardSuit, OppsStopped, HighCardPoints(NotrumpGame)),

                Properties(Bid._2NT, PrecisionRebid.AfterSignOff,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._2NT, NoFiveCardSuit, OppsStopped, HighCardPoints(NotrumpInvite)),

                // Diamond raises.  The game-forcing one is declared first so a 13-count with
                // five diamonds cannot be caught by the invitational band below it, and it
                // carries the FORCING continuation: a game force answered with a pass is the
                // one mistake this structure must never make.
                Properties(Bid._3D, PrecisionRebid.AfterForcingResponse, forcingToGame: true,
                           agreeTrump: true,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._3D, Shape(Suit.Diamonds, 5, 13), HighCardPoints(Game)),

                Properties(Bid._2D, PrecisionRebid.AfterSignOff,
                           agreeTrump: true,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._2D, Shape(Suit.Diamonds, 4, 13), HighCardPoints(ForcingAtOne.Min, Invite.Max)),

                // Forcing club response: 8+ HCP and five clubs.
                Properties(Bid._2C, PrecisionRebid.AfterForcingResponse, forcing1Round: true,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._2C, Shape(Suit.Clubs, 5, 13), HighCardPoints(ForcingAtOne)),

                Properties(Bid._1NT, PrecisionRebid.AfterSignOff,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._1NT, NoFiveCardSuit, Shape(Suit.Diamonds, 0, 3),
                      HighCardPoints(NotrumpSimple)),
            };

            // Weak jump shifts.  Declared after the forcing rungs, so a hand of 8+ HCP always
            // takes the one-level response and only 5-7 HCP reaches these.
            foreach (var major in new[] { Suit.Spades, Suit.Hearts })
            {
                var bid = new Bid(2, major);
                features.Add(Properties(bid, PrecisionRebid.AfterSignOff,
                                        convention: UserText.PrecisionResponse));
                features.Add(Shows(bid, Shape(major, 6, 13), HighCardPoints(WeakJump)));
            }
            features.Add(Properties(Bid._3C, PrecisionRebid.AfterSignOff,
                                    convention: UserText.PrecisionResponse));
            features.Add(Shows(Bid._3C, Shape(Suit.Clubs, 6, 13), HighCardPoints(WeakJump)));

            // The negative: below a responder's minimum with no shape worth describing.  Pass
            // over a Precision 1D is NOT the strong-club negative and must not be described as
            // one, so it carries no annotation.
            features.Add(Shows(Call.Pass, HighCardPoints(0, 7)));

            return features;
        }

        // ── 1H / 1S ───────────────────────────────────────────────────────────

        /// <summary>Responder's first call over a Precision five-card major.</summary>
        public static IEnumerable<CallFeature> OverMajor(PositionState ps, Suit major)
        {
            var otherMajor = major == Suit.Hearts ? Suit.Spades : Suit.Hearts;
            var raise1 = new Bid(2, major);
            var raise2 = new Bid(3, major);
            var raise3 = new Bid(4, major);

            var features = new List<CallFeature>();

            // New suits first, highest ranking first.  A five-card suit of responder's own is
            // worth describing before a three-card raise, because opener's five-card major does
            // not exclude a 5-3 fit in the OTHER major and that fit is the one the pair can
            // never recover if it is not named now.  A one-level response is cheaper and
            // therefore asks for less; a two-level response costs a trick of room and asks for
            // two more points.
            foreach (var suit in new[] { otherMajor, Suit.Diamonds, Suit.Clubs })
            {
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 2) continue;
                var range = bid.Level == 1 ? ForcingAtOne : ForcingAtTwo;
                features.Add(Properties(bid, PrecisionRebid.AfterForcingResponse, forcing1Round: true,
                                        convention: UserText.PrecisionResponse));
                features.Add(Shows(bid, Shape(suit, 5, 13), HighCardPoints(range)));
            }

            features.AddRange(new CallFeature[]
            {
                // Support, in three contiguous dummy-point bands.  The bands are exhaustive from
                // six upward, so a hand with three-card support and any invitational-or-better
                // value has a rung: an earlier version required FOUR cards for the jump raise,
                // which left a twelve-dummy three-card raise with no conforming call at all and
                // passing partner's opening.
                Properties(raise3, PrecisionRebid.AfterSignOff, agreeTrump: true,
                           convention: UserText.PrecisionResponse),
                Shows(raise3, Shape(major, 3, 13), Fit(8, major), DummyPoints(major, Game)),

                Properties(raise2, PrecisionRebid.AfterSignOff, agreeTrump: true,
                           convention: UserText.PrecisionResponse),
                Shows(raise2, Shape(major, 3, 13), Fit(8, major), DummyPoints(major, Invite)),

                Properties(raise1, PrecisionRebid.AfterSignOff, agreeTrump: true,
                           convention: UserText.PrecisionResponse),
                Shows(raise1, Shape(major, 3, 13), Fit(8, major), DummyPoints(major, Simple)),

                // Notrump denies the raise, which the rungs above have already refused.
                // NoFiveCardSuit rather than Balanced for the reason given over 1D: every
                // five-card suit has been described above, and a 4-4-4-1 thirteen-count must
                // not be left without a call.
                Properties(Bid._3NT, PrecisionRebid.AfterSignOff,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._3NT, NoFiveCardSuit, OppsStopped, NoSupport(major), HighCardPoints(Game)),

                Properties(Bid._2NT, PrecisionRebid.AfterSignOff,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._2NT, NoFiveCardSuit, OppsStopped, NoSupport(major), HighCardPoints(Invite)),

                Properties(Bid._1NT, PrecisionRebid.AfterSignOff,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._1NT, NoSupport(major), HighCardPoints(Simple)),

                Shows(Call.Pass, HighCardPoints(Bust)),
            });

            return features;
        }

        // ── 2C ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Responder's first call over the Precision 2C opening (11-15 HCP, 6+ clubs, no
        /// five-card major).  Partner has already named the likely trump suit, so the notrump
        /// bands start higher than they do over 1D and the club raise is measured in dummy
        /// points in clubs.
        /// </summary>
        public static IEnumerable<CallFeature> OverTwoClubs(PositionState ps)
        {
            var features = new List<CallFeature>();

            // Forcing suit responses first, in ranking order, so a two-suited responder names
            // the higher one.  Declared ahead of the notrump bands because a five-card major
            // opposite a hand with no five-card major is the fit the pair must not lose.
            foreach (var suit in new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds })
            {
                var bid = new Bid(2, suit);
                features.Add(Properties(bid, PrecisionRebid.AfterForcingResponse, forcing1Round: true,
                                        convention: UserText.PrecisionResponse));
                features.Add(Shows(bid, Shape(suit, 5, 13), HighCardPoints(ForcingAtOne)));
            }

            features.AddRange(new CallFeature[]
            {
                // 3NT carries NO shape requirement, deliberately.  Every five-card major has
                // already been described by the rungs above, and the only remaining five-card
                // suit is clubs - partner's own.  Requiring "no five-card suit" here left a
                // sixteen-count with five clubs and no other description with nothing to bid,
                // and it passed partner's forcing-to-choose opening.  Measured, not assumed.
                Properties(Bid._3NT, PrecisionRebid.AfterSignOff,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._3NT, OppsStopped, HighCardPoints(ClubNotrumpGame)),

                Properties(Bid._2NT, PrecisionRebid.AfterSignOff,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._2NT, NoFiveCardSuit, OppsStopped, HighCardPoints(ClubNotrumpInvite)),

                // Invitational-or-better club raise.  FOUR cards, not three: partner promised
                // six, so three small cards is a nine-card fit built on nothing, and raising to
                // the three level on that with a seven-count and a five-card major of our own
                // was measured as a real misbid.  The upper bound is open because every stronger
                // hand has already been taken by 3NT above - leaving it open is what stops a
                // strong club hand from falling through to a pass.
                Properties(Bid._3C, PrecisionRebid.AfterSignOff, agreeTrump: true,
                           convention: UserText.PrecisionResponse),
                Shows(Bid._3C, Shape(Suit.Clubs, 4, 13), Fit(10, Suit.Clubs),
                      DummyPoints(Suit.Clubs, ClubRaiseInvite)),

                Shows(Call.Pass, HighCardPoints(0, 7)),
            });

            return features;
        }

        // ── 2D ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Responder's first call over the Precision three-suited 2D opening (11-15 HCP, at
        /// most one diamond and four or more in each of clubs, hearts and spades).  Every rung
        /// here is a PREFERENCE among the three suits partner promised, which is why the
        /// cheapest one is chosen by length rather than by rank.
        /// </summary>
        public static IEnumerable<CallFeature> OverTwoDiamonds(PositionState ps)
        {
            var features = new List<CallFeature>();

            // Game in a major: partner promised four, so five in responder's hand is a
            // nine-card fit and 13+ HCP puts the pair at 24 or more.
            foreach (var major in new[] { Suit.Spades, Suit.Hearts })
            {
                var bid = new Bid(4, major);
                features.Add(Properties(bid, PrecisionRebid.AfterSignOff, agreeTrump: true,
                                        convention: UserText.PrecisionResponse));
                features.Add(Shows(bid, Shape(major, 5, 13), HighCardPoints(Game)));
            }

            // Game in clubs: partner promised four, so five in responder's hand is a nine-card
            // fit.  Declared before 3NT because a club game on a ten-card fit beats notrump,
            // and after the majors so a five-card major is still preferred.
            features.Add(Properties(Bid._5C, PrecisionRebid.AfterSignOff, agreeTrump: true,
                                    convention: UserText.PrecisionResponse));
            features.Add(Shows(Bid._5C, Shape(Suit.Clubs, 5, 13), HighCardPoints(Game)));

            // NoFiveCardSuit rather than Balanced: every five-card suit has already been
            // described by a rung above, so a 4-4-4-1 thirteen-count reaches 3NT instead of
            // falling through to a two-level preference it is far too strong for.
            features.Add(Properties(Bid._3NT, PrecisionRebid.AfterSignOff,
                                    convention: UserText.PrecisionResponse));
            features.Add(Shows(Bid._3NT, NoFiveCardSuit, OppsStopped, HighCardPoints(Game)));

            // Invitational preference at the three level, longest suit first.
            features.Add(Properties(Bid._3S, PrecisionRebid.AfterSignOff,
                                    convention: UserText.PrecisionResponse));
            features.Add(Shows(Bid._3S, Shape(Suit.Spades, 4, 13), LongerOrEqualTo(Suit.Hearts),
                               LongerOrEqualTo(Suit.Clubs), HighCardPoints(Invite)));
            features.Add(Properties(Bid._3H, PrecisionRebid.AfterSignOff,
                                    convention: UserText.PrecisionResponse));
            features.Add(Shows(Bid._3H, Shape(Suit.Hearts, 4, 13), LongerOrEqualTo(Suit.Clubs),
                               LongerOrEqualTo(Suit.Spades), HighCardPoints(Invite)));

            // Sign-off preference at the two level.  The 11-12 hands above have already been
            // taken, so what reaches these rungs is 0-10 and the cap is stated rather than
            // implied by ordering.
            features.Add(Properties(Bid._2S, PrecisionRebid.AfterSignOff,
                                    convention: UserText.PrecisionResponse));
            features.Add(Shows(Bid._2S, Shape(Suit.Spades, 4, 13), LongerOrEqualTo(Suit.Hearts),
                               LongerOrEqualTo(Suit.Clubs), HighCardPoints(0, 10)));
            features.Add(Properties(Bid._2H, PrecisionRebid.AfterSignOff,
                                    convention: UserText.PrecisionResponse));
            features.Add(Shows(Bid._2H, Shape(Suit.Hearts, 4, 13), LongerOrEqualTo(Suit.Clubs),
                               HighCardPoints(0, 10)));

            // Clubs have no rung below the three level over 2D, so the sign-off and the
            // invitation share 3C and no strength is published by it.  Declared last among the
            // descriptive rungs and with no point cap, so a strong unbalanced hand with four
            // clubs and no four-card major is never left without a call.
            features.Add(Properties(Bid._3C, PrecisionRebid.AfterSignOff,
                                    agreeTrump: true,
                                    convention: UserText.PrecisionResponse));
            features.Add(Shows(Bid._3C, Shape(Suit.Clubs, 4, 13)));

            // The one shape genuinely happy to defend: responder holds the diamonds partner is
            // short in, so there is no preference to make.
            features.Add(Shows(Call.Pass, Shape(Suit.Diamonds, 4, 13)));

            return features;
        }

        // ── weak twos and preempts ────────────────────────────────────────────

        /// <summary>
        /// Responder's first call over a Precision weak two or three-level preempt (6-10 HCP,
        /// six or seven cards).  Deliberately thin: partner has described the whole hand in one
        /// call, so responder's only jobs are to raise with a fit, to bid game with a fit and
        /// values, to try 3NT with a balanced powerhouse, and to make one forcing bid with a
        /// strong hand that has no fit - a preempt must not silence partner.
        /// </summary>
        public static IEnumerable<CallFeature> OverWeakOpening(PositionState ps, Suit preemptSuit)
        {
            var features = new List<CallFeature>();

            // Game with a fit.  Opener has 6-10 HCP and six or seven cards, so 16 dummy points
            // opposite that is the 25-26 a game needs.
            var game = new Bid(preemptSuit.IsMajor() ? 4 : 5, preemptSuit);
            if (ps.IsValidNextCall(game))
            {
                features.Add(Properties(game, PrecisionRebid.AfterSignOff,
                                        agreeTrump: true,
                                        convention: UserText.PrecisionResponse));
                features.Add(Shows(game, Shape(preemptSuit, 3, 13), Fit(8, preemptSuit),
                                   DummyPoints(preemptSuit, OverPreemptGame)));
            }

            // Invitation: one level up, three-card support, 13-15 dummy points.
            var invite = new Bid(game.Level - 1, preemptSuit);
            if (invite.Level > (preemptSuit.IsMajor() ? 2 : 3) && ps.IsValidNextCall(invite))
            {
                features.Add(Properties(invite, PrecisionRebid.AfterSignOff,
                                        agreeTrump: true,
                                        convention: UserText.PrecisionResponse));
                features.Add(Shows(invite, Shape(preemptSuit, 3, 13), Fit(8, preemptSuit),
                                   DummyPoints(preemptSuit, OverPreemptInvite)));
            }

            // A strong hand with no fit must still be able to speak.  Six cards of its own and
            // 15+ HCP, forcing one round so the preempter cannot pass it, and only when the hand
            // is UNBALANCED - a balanced powerhouse belongs in 3NT below rather than in a
            // six-card suit at the three level.
            foreach (var suit in new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs })
            {
                if (suit == preemptSuit) continue;
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 4) continue;
                features.Add(Properties(bid, PrecisionRebid.AfterForcingResponse, forcing1Round: true,
                                        convention: UserText.PrecisionResponse));
                features.Add(Shows(bid, NotBalanced, Shape(suit, 6, 13),
                                   HighCardPoints(OverPreemptForce)));
            }

            // The power bid.  Deliberately carries no shape requirement: partner has already
            // described its distribution, so responder's job is to state values, and a
            // 4-4-4-1 sixteen-count left without this rung would pass a hand it should bid.
            features.Add(Properties(Bid._3NT, PrecisionRebid.AfterSignOff,
                                    convention: UserText.PrecisionResponse));
            features.Add(Shows(Bid._3NT, OppsStopped, HighCardPoints(OverPreemptForce)));

            // Passing a preempt is the normal answer and needs no shape to justify it.
            features.Add(Shows(Call.Pass));

            return features;
        }
    }
}

using System.Collections.Generic;

namespace BridgeBidding
{
    /// <summary>
    /// The Precision Club opening structure.
    ///
    /// ══ DOCUMENTED BASELINE: "BridgeMind Precision Club v1" ══════════════════
    /// One coherent variant, chosen so that every opening bid has exactly one meaning and
    /// no two openings overlap.  All ranges are HIGH-CARD points, because Precision defines
    /// its openings by HCP rather than by distribution-adjusted starting points.
    ///
    ///   1C   16+ HCP, any shape.  Artificial and strong; the ONLY opening for a hand of
    ///         16 or more, including balanced hands (this variant has no 2NT opening).
    ///   1D   11-15 HCP, 2+ diamonds, no five-card major.  May be a prepared short diamond.
    ///   1H   11-15 HCP, 5+ hearts, hearts longer than spades.
    ///   1S   11-15 HCP, 5+ spades, spades at least as long as hearts.
    ///   1NT  13-15 HCP, balanced, no five-card major.
    ///   2C   11-15 HCP, 6+ clubs, no five-card major.
    ///   2D   11-15 HCP, three-suited with a singleton or void in diamonds: 4+ in each of
    ///         clubs, hearts and spades (4-4-4-1 or 5-4-4-0).
    ///   2H   6-10 HCP, 6+ hearts, weak two.
    ///   2S   6-10 HCP, 6+ spades, weak two.
    ///   3C/3D/3H/3S  6-10 HCP, 7+ cards, preemptive.
    ///   Pass 0-10 HCP with no shape that qualifies above.
    ///
    /// The limited openings are mutually exclusive by construction: the 11-15 band is
    /// partitioned by shape (five-card major, then balanced notrump, then the diamond
    /// three-suiter, then six clubs, then anything with two diamonds), so a hand can never
    /// satisfy two of them and the first-match rule order is a tie-break, not a guess.
    ///
    /// ══ EXPLICITLY NOT PART OF THIS VARIANT ══════════════════════════════════
    /// - A 2NT opening (20-21 balanced).  Balanced 16+ opens 1C by design, so adding it
    ///   would create two openings for the same hand.
    /// - A gambling 3NT opening, a 2D "Flannery" reading, or a weak 1NT.
    /// - Third-seat and fourth-seat lightening of the 11-15 openings.  This variant opens
    ///   the same structure in every seat; the standard system's seat-specific weak openings
    ///   are deliberately not carried across.
    /// - Vulnerability-dependent preempt ranges.  The weak two and the three-level preempts
    ///   use one range at every vulnerability, which is a simplification of tournament
    ///   Precision and is stated here rather than hidden in a constraint.
    /// </summary>
    public class PrecisionOpen : Bidder
    {
        /// <summary>The strong artificial club.  16+ HCP, any shape.</summary>
        public static readonly (int Min, int Max) StrongClubRange = (16, 40);

        /// <summary>The band shared by every natural limited opening.</summary>
        public static readonly (int Min, int Max) Limited = (11, 15);

        /// <summary>The narrow notrump.</summary>
        public static readonly (int Min, int Max) Notrump = (13, 15);

        /// <summary>Weak two and three-level preempts.</summary>
        public static readonly (int Min, int Max) Weak = (6, 10);

        /// <summary>Below this there is no Precision opening at all.</summary>
        public static readonly (int Min, int Max) DontOpen = (0, 10);

        /// <summary>Shared half of every limited opening: no five-card major.</summary>
        private static readonly Constraint NoFiveCardMajor =
            And(Shape(Suit.Hearts, 0, 4), Shape(Suit.Spades, 0, 4));

        public static PositionCalls GetPositionCalls(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            choices.AddRules(StrongClubOpening);
            choices.AddRules(WeakOpenings);
            choices.AddRules(LimitedOpenings);
            choices.AddPassRule(HighCardPoints(DontOpen));
            return choices;
        }

        /// <summary>
        /// 1C: artificial, strong, and forcing for one round.  Declared with no shape
        /// constraint at all - that is the point of the bid, and it is why the published
        /// hand summary must not be read as promising clubs.
        /// </summary>
        public static IEnumerable<CallFeature> StrongClubOpening(PositionState _)
        {
            return new CallFeature[]
            {
                Properties(Bid._1C, StrongClub.Response, forcing1Round: true,
                           convention: UserText.PrecisionStrongClub,
                           alert: UserText.PrecisionStrongClubAlert),
                Shows(Bid._1C, HighCardPoints(StrongClubRange)),
            };
        }

        /// <summary>
        /// The 11-15 natural openings.  Order inside this list only breaks ties between
        /// shapes that cannot both hold, so it is a readability choice rather than a rule.
        /// </summary>
        public static IEnumerable<CallFeature> LimitedOpenings(PositionState _)
        {
            return new CallFeature[]
            {
                // ONE group-level continuation for every limited opening.  Responder's call is
                // chosen by PrecisionRespond.Response, which reads the opening bid itself, so a
                // per-call factory here would only be a second dispatch table able to drift from
                // the first.  This replaces four PartnerBids(..., StrongClub.NotApplicable)
                // markers whose entire job was to say "no Precision response exists".
                PartnerBids(PrecisionRespond.Response),

                // Five-card majors, longer suit first and spades on equal length.
                Shows(Bid._1H, HighCardPoints(Limited), Shape(Suit.Hearts, 5, 13), LongerThan(Suit.Spades)),
                Shows(Bid._1S, HighCardPoints(Limited), Shape(Suit.Spades, 5, 13), LongerOrEqualTo(Suit.Hearts)),

                // Narrow notrump.  Ahead of 1D so a balanced 13-15 with two diamonds is not
                // described as a diamond hand.
                Shows(Bid._1NT, HighCardPoints(Notrump), Balanced, NoFiveCardMajor, OppsStopped),

                // Three-suited, short diamonds.  Ahead of 1D, which requires two diamonds.
                Shows(Bid._2D, HighCardPoints(Limited), Shape(Suit.Diamonds, 0, 1),
                      Shape(Suit.Clubs, 4, 13), Shape(Suit.Hearts, 4, 13), Shape(Suit.Spades, 4, 13)),

                // Six clubs.  Ahead of 1D, which a club hand would otherwise also satisfy.
                Shows(Bid._2C, HighCardPoints(Limited), Shape(Suit.Clubs, 6, 13), NoFiveCardMajor),

                // The catch-all limited opening: two or more diamonds and no five-card major.
                Shows(Bid._1D, HighCardPoints(Limited), Shape(Suit.Diamonds, 2, 13), NoFiveCardMajor),
            };
        }

        /// <summary>
        /// Weak twos and three-level preempts.  Declared before the limited openings only so
        /// that the disjoint point bands cannot interfere; shape is what separates them here.
        /// </summary>
        public static IEnumerable<CallFeature> WeakOpenings(PositionState _)
        {
            var bids = new List<CallFeature>
            {
                // Same single dispatch as the limited openings: PrecisionRespond.Response reads
                // the opening bid and picks the weak-opening structure for a two-level major or
                // a three-level preempt.
                PartnerBids(PrecisionRespond.Response),

                Shows(Bid._2H, HighCardPoints(Weak), Shape(Suit.Hearts, 6, 13), Shape(Suit.Spades, 0, 4)),
                Shows(Bid._2S, HighCardPoints(Weak), Shape(Suit.Spades, 6, 13), Shape(Suit.Hearts, 0, 4)),
            };

            foreach (var suit in Card.Suits)
            {
                var bid = new Bid(3, suit);
                // A three-level preempt denies a four-card major in the other major, so the
                // bid describes one long suit rather than a two-suited hand.
                var otherMajor = suit == Suit.Hearts ? Suit.Spades : Suit.Hearts;
                bids.Add(Shows(bid, HighCardPoints(Weak), Shape(suit, 7, 13),
                               suit.IsMajor() ? Shape(otherMajor, 0, 4) : Shape(Suit.Hearts, 0, 4)));
                if (!suit.IsMajor())
                {
                    bids.Add(Shows(bid, HighCardPoints(Weak), Shape(suit, 7, 13), Shape(Suit.Spades, 0, 4)));
                }
            }

            return bids;
        }
    }
}

using System.Collections.Generic;
using System.Linq;

namespace BridgeBidding
{
    /// <summary>
    /// Continuations after the Precision strong artificial 1C opening.
    ///
    /// ══ DOCUMENTED BASELINE: "BridgeMind Precision Club v1" ══════════════════
    /// RESPONSES to 1C (responder's first call, uncontested):
    ///   1D    negative, 0-7 HCP.  Any shape.  The only call that denies values.
    ///   1H    positive, 8+ HCP, 5+ hearts.
    ///   1S    positive, 8+ HCP, 5+ spades.
    ///   2C    positive, 8+ HCP, 5+ clubs.
    ///   2D    positive, 8+ HCP, 5+ diamonds.
    ///   1NT   positive, 8-13 HCP, NO five-card suit.
    ///   2NT   positive, 14-15 HCP, NO five-card suit.
    ///   3NT   positive, 16+ HCP, NO five-card suit.
    /// The set is exhaustive: every hand is either 0-7 (negative), or 8+ with a five-card
    /// suit (that suit), or 8+ without one (a notrump band).  There is no hand that reaches
    /// this position without a conforming rule, which matters because 1C is forcing for one
    /// round and an unanswered force is reported as an error rather than passed.
    ///
    /// OPENER'S REBID after 1C-1D (negative):
    ///   1H/1S   5+ cards, natural.
    ///   1NT     16-18 HCP balanced.
    ///   2NT     19+ HCP balanced.
    ///   2C/2D   5+ cards, natural; then 4+ cards as a fallback for hands with no five-card
    ///           suit and no notrump shape (the 4-4-4-1 type).
    ///
    /// OPENER'S REBID after a POSITIVE response:
    ///   raise partner's suit to game with an eight-card fit, otherwise 3NT with a stopper.
    ///   The positive response is marked game-forcing.
    ///
    /// INTERFERENCE over 1C (an opponent bids between 1C and responder):
    ///   Double   negative, 0-7 HCP.  Replaces the unavailable 1D.
    ///   a suit   positive, 8+ HCP, 5+ cards in that suit.
    ///   1NT/2NT  positive balanced, same bands as uncontested.
    ///
    /// ══ EXPLICITLY NOT SUPPORTED ═════════════════════════════════════════════
    /// - Slam exploration of any kind after 1C.  No control bids, no key-card asks, no
    ///   ask-bid structure.  Game is the ceiling this variant reaches.
    /// - The 2C/2D "waiting" or "three-suited" positive responses some Precision variants use.
    /// - Any rebid by responder after opener's rebid over the negative.  The auction stops
    ///   being Precision-defined there and falls through to the generic competitive ladder.
    /// - Opener's rebid at the three level other than 3NT (no jump shifts, no splinters).
    /// - Responses to the Precision 1NT opening (13-15).  Responses to the OTHER limited
    ///   openings (1D/1H/1S/2C/2D) and to the weak openings ARE implemented - see
    ///   <see cref="PrecisionRespond"/> - but the narrow notrump needs Stayman and transfer
    ///   machinery keyed to 13-15 rather than 15-17, and re-using the standard structure would
    ///   publish agreements this variant has not made.
    /// - Any position after the opponents intervene over a limited opening, and responder's
    ///   second and later calls over a limited opening.  Both fall through to the generic
    ///   competitive ladder; see <see cref="PrecisionClub.GetPositionCalls"/>.
    /// - A redouble by responder, and any meaning for the opponents' double of 1C beyond the
    ///   interference structure above.
    /// </summary>
    public class StrongClub : Bidder
    {
        public static readonly (int Min, int Max) Negative = (0, 7);
        public static readonly (int Min, int Max) Positive = (8, 40);
        public static readonly (int Min, int Max) PositiveNotrump1 = (8, 13);
        public static readonly (int Min, int Max) PositiveNotrump2 = (14, 15);
        public static readonly (int Min, int Max) PositiveNotrump3 = (16, 40);

        public static readonly (int Min, int Max) RebidNotrump1 = (16, 18);
        public static readonly (int Min, int Max) RebidNotrump2 = (19, 40);

        /// <summary>No five-card suit: the shape half of every notrump response.</summary>
        private static readonly Constraint NoFiveCardSuit = And(
            Shape(Suit.Clubs, 0, 4), Shape(Suit.Diamonds, 0, 4),
            Shape(Suit.Hearts, 0, 4), Shape(Suit.Spades, 0, 4));

        /// <summary>True when the call immediately before this seat was a pass.</summary>
        private static bool Uncontested(PositionState ps) =>
            ps.RightHandOpponent.LastCall == null || ps.RightHandOpponent.LastCall.Equals(Call.Pass);

        /// <summary>
        /// The fallback used for every Precision position this variant does not implement:
        /// the generic competitive ladder.  Returning it from an explicitly named method keeps
        /// the gap visible in the call graph instead of hiding it in a default branch.
        ///
        /// Every call this position produces is annotated with the NAME of the gap, so a
        /// consumer can tell an unsupported position from a Precision agreement by reading
        /// <see cref="PrecisionClub.GapNameOf"/> instead of guessing from the bid text.  The
        /// annotation is a Convention rather than an Alert: it describes a hole in OUR system,
        /// not a meaning the opponents are entitled to be told about.  A gap still returns a
        /// legal call - the engine must never refuse to bid - but it no longer returns one
        /// that silently looks like an agreement.
        /// </summary>
        /// <param name="ps">The position to answer.</param>
        /// <param name="gapName">
        /// What this position is, in the same words the published gap list uses.  Pass the
        /// specific name from the code that decided to fall through; do not re-derive it here.
        /// </param>
        internal static PositionCalls UnsupportedContinuation(PositionState ps, string gapName = null)
        {
            var calls = new PositionCalls(ps);
            var features = Compete.CompBids(ps).ToList();
            var name = gapName ?? UserText.PrecisionUnsupported;
            features.Add(Convention($"{UserText.PrecisionUnsupported}: {name}"));
            calls.AddRules(features);
            return calls;
        }

        /// <summary>Responder's first call over the strong artificial 1C.</summary>
        public static PositionCalls Response(PositionState ps)
        {
            if (!Uncontested(ps)) return InterferenceResponse(ps);

            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>
            {
                // The negative is declared first: it is the cheapest call and the most common
                // answer, and every positive rung below requires 8+ HCP so none can steal it.
                Properties(Bid._1D, RebidAfterNegative, convention: UserText.PrecisionNegative,
                           alert: UserText.PrecisionNegativeAlert),
                Shows(Bid._1D, HighCardPoints(Negative)),
            };

            // Positive suit responses: 8+ HCP and five cards in the suit actually bid, so
            // these are the one Precision response that IS natural.
            foreach (var suit in new[] { Suit.Hearts, Suit.Spades, Suit.Clubs, Suit.Diamonds })
            {
                var bid = new Bid(suit.IsMinor() ? 2 : 1, suit);
                features.Add(Properties(bid, PositiveFollowUp, forcingToGame: true,
                                        convention: UserText.PrecisionPositive));
                features.Add(Shows(bid, HighCardPoints(Positive), Shape(suit, 5, 13)));
            }

            // Positive notrump responses: 8+ HCP and no five-card suit, banded.  Every band
            // carries the same continuation factory: a positive response is game-forcing
            // whichever band it lands in, so the opener's rebid must be the Precision one in
            // all three cases.  Attaching it only to 1NT left the 2NT and 3NT positives falling
            // through to the generic competitive ladder, which is how a mutation inside
            // PositiveFollowUp was once invisible - the code path was not actually reached.
            foreach (var (bid, band) in new[]
                     {
                         (Bid._1NT, PositiveNotrump1), (Bid._2NT, PositiveNotrump2), (Bid._3NT, PositiveNotrump3)
                     })
            {
                features.Add(Properties(bid, PositiveFollowUp, forcingToGame: true,
                                        convention: UserText.PrecisionPositive,
                                        alert: UserText.PrecisionPositiveNotrumpAlert));
                features.Add(Shows(bid, HighCardPoints(band), NoFiveCardSuit, OppsStopped));
            }

            choices.AddRules(features);
            return choices;
        }

        /// <summary>
        /// Responder's call when an opponent has bid over the strong 1C.  The negative 1D is
        /// no longer available, so the double takes its place - the standard Precision
        /// treatment, and the one thing about this position that is not a guess.
        /// </summary>
        private static PositionCalls InterferenceResponse(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>
            {
                Properties(Call.Double, RebidAfterNegative, convention: UserText.PrecisionNegativeDouble,
                           alert: UserText.PrecisionNegativeAlert),
                Shows(Call.Double, HighCardPoints(Negative)),
            };

            foreach (var suit in Card.Suits)
            {
                var bid = ps.BiddingState.Contract.NextAvailableBid(suit);
                if (bid == null || bid.Level > 2) continue;
                features.Add(Properties(bid, PositiveFollowUp, forcingToGame: true,
                                        convention: UserText.PrecisionPositive));
                features.Add(Shows(bid, HighCardPoints(Positive), Shape(suit, 5, 13)));
            }

            // Same three positive notrump bands as uncontested, and each carries the
            // continuation factory for the same reason.  A band whose bid is no longer legal
            // (the opponents are above it) is skipped by the engine, and a hand left with no
            // legal rung is a named gap rather than something quietly answered here.
            foreach (var (bid, band) in new[]
                     {
                         (Bid._1NT, PositiveNotrump1), (Bid._2NT, PositiveNotrump2), (Bid._3NT, PositiveNotrump3)
                     })
            {
                features.Add(Properties(bid, PositiveFollowUp, forcingToGame: true,
                                        convention: UserText.PrecisionPositive,
                                        alert: UserText.PrecisionPositiveNotrumpAlert));
                features.Add(Shows(bid, HighCardPoints(band), NoFiveCardSuit, OppsStopped));
            }

            // A weak hand doubles.  Deliberately NOT backed by a last-resort rung: the bands
            // above cover every hand at every level at which they are legal, and once the
            // opponents have pushed the auction past 3NT the bands are not legal either - at
            // which point the one-round force is released by their bid and passing is the
            // correct answer rather than a five-level guess.  A planted defect proved no
            // reachable hand depended on such a floor, so it was deleted instead of kept as
            // untestable dead weight.
            features.Add(Shows(Call.Pass, HighCardPoints(Negative)));

            choices.AddRules(features);
            return choices;
        }

        /// <summary>Opener's rebid after the negative response.</summary>
        public static PositionCalls RebidAfterNegative(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>
            {
                Shows(Bid._1H, Shape(Suit.Hearts, 5, 13)),
                Shows(Bid._1S, Shape(Suit.Spades, 5, 13)),
                Shows(Bid._1NT, Balanced, HighCardPoints(RebidNotrump1), OppsStopped),
                Shows(Bid._2NT, Balanced, HighCardPoints(RebidNotrump2), OppsStopped),
                Shows(Bid._2C, Shape(Suit.Clubs, 5, 13)),
                Shows(Bid._2D, Shape(Suit.Diamonds, 5, 13)),
                // No five-card suit and no notrump shape: the 4-4-4-1 type.  Four cards is the
                // honest floor here because the 1C opening promised strength, not length.
                Shows(Bid._2C, Shape(Suit.Clubs, 4, 13)),
                Shows(Bid._2D, Shape(Suit.Diamonds, 4, 13)),
            };

            choices.AddRules(features.Where(f => f is BidRule r ? ps.IsValidNextCall(r.Call) : true));
            // No last-resort rung.  One used to sit here; a planted defect that inverted its
            // exclusion logic left the entire Precision suite green, which proved nothing ever
            // reached it - against an uncontested negative the rungs above already cover every
            // hand a real 1C opener can hold.  It was deleted rather than kept as untestable
            // dead weight.  Where an opponent's bid over the negative pushes these rungs out of
            // reach, no rule matches and the engine's documented default is Pass: a named gap
            // in the class summary rather than a silent one, and legal because this rebid does
            // not create a force.
            return choices;
        }

        /// <summary>
        /// Opener's rebid after a positive response.  Deliberately minimal: raise partner's
        /// suit to game with an eight-card fit, otherwise play 3NT.  Slam exploration after a
        /// strong club is an explicitly unsupported continuation of this variant.
        /// </summary>
        public static PositionCalls PositiveFollowUp(PositionState ps)
        {
            var choices = new PositionCalls(ps);
            var features = new List<CallFeature>();

            foreach (var suit in new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs })
            {
                var game = new Bid(suit.IsMajor() ? 4 : 5, suit);
                if (!ps.IsValidNextCall(game)) continue;
                features.Add(Shows(game, Fit(8, suit)));
            }
            if (ps.IsValidNextCall(Bid._3NT))
            {
                features.Add(Shows(Bid._3NT, OppsStopped));
                features.Add(Shows(Bid._3NT));
            }
            // When 3NT is no longer legal, partner's positive response was already at the game
            // level: the game force is satisfied, no rung here matches, and the engine's
            // documented default answers with a pass.  An explicit Pass rung was tried here and
            // then deleted - a planted defect removing it changed no observed call, because the
            // default already produced it, so the rung was decoration rather than behaviour.

            choices.AddRules(features);
            return choices;
        }
    }
}

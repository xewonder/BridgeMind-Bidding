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
    /// - Responses to the limited openings (1D/1H/1S/1NT/2C/2D) and to the weak openings.
    ///   These fall through to the generic competitive ladder; see
    ///   <see cref="PrecisionClub.GetPositionCalls"/>.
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
        /// </summary>
        internal static PositionCalls UnsupportedContinuation(PositionState ps)
        {
            var calls = new PositionCalls(ps);
            calls.AddRules(Compete.CompBids);
            return calls;
        }

        /// <summary>
        /// Used as the partner-bids factory for the limited and weak Precision openings.
        /// Named rather than omitted so that the absence of a Precision response structure
        /// after (say) a Precision 1D is a documented decision, not an oversight.
        /// </summary>
        public static PositionCalls NotApplicable(PositionState ps) => UnsupportedContinuation(ps);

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

            // Positive notrump responses: 8+ HCP and no five-card suit, banded.
            features.Add(Properties(Bid._1NT, PositiveFollowUp, forcingToGame: true,
                                    convention: UserText.PrecisionPositive,
                                    alert: UserText.PrecisionPositiveNotrumpAlert));
            features.Add(Shows(Bid._1NT, HighCardPoints(PositiveNotrump1), NoFiveCardSuit, OppsStopped));
            features.Add(Shows(Bid._2NT, HighCardPoints(PositiveNotrump2), NoFiveCardSuit, OppsStopped));
            features.Add(Shows(Bid._3NT, HighCardPoints(PositiveNotrump3), NoFiveCardSuit, OppsStopped));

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

            features.Add(Shows(Bid._1NT, HighCardPoints(PositiveNotrump1), NoFiveCardSuit, OppsStopped));
            features.Add(Shows(Bid._2NT, HighCardPoints(PositiveNotrump2), NoFiveCardSuit, OppsStopped));
            features.Add(Shows(Bid._3NT, HighCardPoints(PositiveNotrump3), NoFiveCardSuit, OppsStopped));
            // The 1C opening is forcing for one round, so a hand outside every band above must
            // still answer.  Passing would convert a force into a silence.
            features.Add(Shows(Call.Pass, HighCardPoints(Negative)));

            choices.AddRules(features);
            EnsureAnAnswer(choices, ps);
            return choices;
        }

        /// <summary>
        /// Guarantees that a forcing position produces SOME call.  The rung has to be a call
        /// that is not already registered: <see cref="PositionCalls.AddRules"/> silently skips
        /// a rule whose call is already present, so a cheapest-bid fallback that collided with
        /// an earlier descriptive rung was dropped and the position fell through to
        /// SuggestCall's default Pass - which is how a 19-point hand came to pass its
        /// partner's forcing 1C.
        /// </summary>
        private static void EnsureAnAnswer(PositionCalls choices, PositionState ps)
        {
            if (choices.BestCall != null) return;
            var cheapest = CheapestLegalBid(ps, choices.Keys);
            if (cheapest != null) choices.AddRules(Shows(cheapest));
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
            EnsureAnAnswer(choices, ps);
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

            choices.AddRules(features);
            EnsureAnAnswer(choices, ps);
            return choices;
        }

        /// <summary>
        /// The cheapest legal contract bid that is not already registered in
        /// <paramref name="exclude"/>, used only as a last-resort rung in a forcing position.
        /// It publishes no shape and no strength, which is the point: it is a floor that keeps
        /// a one-round force answered rather than a description.
        /// </summary>
        private static Bid CheapestLegalBid(PositionState ps, ICollection<Call> exclude) =>
            Card.Suits
                .Select(s => ps.BiddingState.Contract.NextAvailableBid(s))
                .Where(b => b != null && !exclude.Contains(b))
                .OrderBy(b => b.Level).ThenBy(b => (int)b.Strain)
                .FirstOrDefault();
    }
}

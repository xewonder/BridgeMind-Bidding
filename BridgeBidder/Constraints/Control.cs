namespace BridgeBidding
{
    // A control in a side suit, used for slam exploration: first round (Ace or void) or second round
    // (King or singleton). HandEvaluator sets these per suit (HandEvaluator.cs:110-111). When the
    // holding is unknown the constraint does not block (the engine's "if we don't know, we don't know"
    // rule, as in KeyCards), so a cuebid is never refused merely because a suit is unread.
    public class Control : HandConstraint, IDescribeConstraint
    {
        readonly Suit _suit;
        readonly bool _firstRoundOnly;

        public Control(Suit suit, bool firstRoundOnly = false)
        {
            _suit = suit;
            _firstRoundOnly = firstRoundOnly;
        }

        public override bool Conforms(Call call, PositionState ps, HandSummary hs)
        {
            var suit = hs.Suits[_suit];
            if (suit.FirstRoundControl == null && suit.SecondRoundControl == null) return true;
            if (_firstRoundOnly) return suit.FirstRoundControl == true;
            return suit.FirstRoundControl == true || suit.SecondRoundControl == true;
        }

        public string Describe(Call call, PositionState ps)
            => _firstRoundOnly ? $"first-round {_suit} control" : $"{_suit} control";
    }
}
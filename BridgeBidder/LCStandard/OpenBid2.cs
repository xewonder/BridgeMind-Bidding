using System;
using System.Collections.Generic;
using System.Data.SqlTypes;
using System.Linq;

namespace BridgeBidding
{
    public class OpenBid2: Open
	{

        public static PositionCalls ResponderChangedSuits(PositionState ps)
		{
			var choices = new PositionCalls(ps);
			choices.AddRules(
				PartnerBids(RespondBid2.SecondBid),

				// Responder bid a major suits and we have a fit.  Support at appropriate level.
				// RaisePartner() requires a known 8+ card fit.  If the selected, the rule shows trump
				Shows(Bid._2H, RaisePartner(), DummyMinimum),
				Shows(Bid._2S, RaisePartner(), DummyMinimum),
				Shows(Bid._3H, RaisePartner(jump: 1), DummyMedium),
				Shows(Bid._3S, RaisePartner(jump: 1), DummyMedium),
                Shows(Bid._4H, RaisePartner(jump: 2), DummyMaximum),
				Shows(Bid._4S, RaisePartner(jump: 2), DummyMaximum),

				// TODO: There is the possibility that slam will push us beyond
				// "maximum" - need to handle in Blackwood...

				// We can't raise partner's suit.  
				// TODO: Here is where welsh bidding would happen...  1NT or 2NT
				Shows(Bid._1H, Shape(4, 6)),
				Shows(Bid._1S, Shape(4, 6)),

				// TODO: These need to be lower priority...
				Shows(Bid._2D, RaisePartner(), Minimum),
				Shows(Bid._3D, RaisePartner(jump: 1), Medium),

				// If we have a 19 point balanced hand then better to show this with a rebid of 2NT
				// than a forcing jump shift or reverse.
				Shows(Bid._2NT, Balanced, Points(Rebid2NT)),

				// With a big hand we need to make a forcing bid.  Reverse if possible.
				Properties(new Bid[] { Bid._2D, Bid._2H, Bid._2S }, forcing1Round: true, onlyIf: IsReverseBid),
				Shows(Bid._2D, IsReverseBid, ReverseShape, MediumOrBetter),
				Shows(Bid._2H, IsReverseBid, ReverseShape, MediumOrBetter),
				Shows(Bid._2S, IsReverseBid, ReverseShape, MediumOrBetter),


				// TODO: What about minors.  This is bad. Think we want to fall through to 3NT...
                //Shows(4, Strain.Clubs, DefaultPriority + 10, Fit8Plus, ShowsTrump, Points(MediumOpener)),
                //Shows(4, Strain.Diamonds, DefaultPriority + 10, Fit8Plus, ShowsTrump, Points(MediumOpener)),

				// Show a new suit at an appropriate level...
	//			Shows(Bid._2C, Balanced(false), Points(MinimumOpener), LongestUnbidSuit()),
    //            Shows(Bid._2C, Balanced(false), Points(MinimumOpener), LongestUnbidSuit()),
                Shows(Bid._2H, IsNewSuit, IsNotReverse, NotBalanced, Minimum, Shape(4, 6)),
                Shows(Bid._2C, IsNewSuit, NotBalanced, CantJumpShift, Shape(4, 6)),
                Shows(Bid._2D, IsNewSuit, IsNotReverse, NotBalanced, CantJumpShift, Shape(4, 6)),
        
				// Rebid a 6 card suit
				Shows(Bid._2C, IsRebid, Shape(6, 11), Minimum),
				Shows(Bid._2D, IsRebid, Shape(6, 11), Minimum),
				Shows(Bid._2H, IsRebid, Shape(6, 11), Minimum),
				Shows(Bid._2S, IsRebid, Shape(6, 11), Minimum),

				Shows(Bid._3C, IsRebid, Shape(6, 11), Medium),
				Shows(Bid._3D, IsRebid, Shape(6, 11), Medium),
				Shows(Bid._3H, IsRebid, Shape(6, 11), Medium),
				Shows(Bid._3S, IsRebid, Shape(6, 11), Medium),

				Shows(Bid._2H, IsLastBid(Bid._1S), Shape(4, 6), Points(LessThanJumpShift)),
				Shows(Bid._3H, IsLastBid(Bid._1S), Shape(4, 5), Points(JumpShift)),

				Properties(new Bid[] { Bid._2H, Bid._2S, Bid._3C, Bid._3D, Bid._3H, Bid._3S }, forcingToGame: true, onlyIf: IsJumpShift),
				// TODO: Need to jump-shift only if this is the 2nd longest suit.  Perhaps this is good enough.  
				Shows(Bid._2H, IsJumpShift, Shape(4, 6), Points(JumpShift)),
				Shows(Bid._2S, IsJumpShift, Shape(4, 6), Points(JumpShift)),
				Shows(Bid._3C, IsJumpShift, Shape(4, 6), Points(JumpShift)),
				Shows(Bid._3D, IsJumpShift, Shape(4, 6), Points(JumpShift)),
				Shows(Bid._3H, IsJumpShift, Shape(4, 6), Points(JumpShift)),
				Shows(Bid._3S, IsJumpShift, Shape(4, 6), Points(JumpShift)),

				// We have tried every possible way to show a strong hand by reversing or jump shifting.  If we get here
				// and have not found a bid but we are very strong then we just need to bid 3 or 4 of our suit.
				Shows(Bid._4H, IsRebid, ExcellentPlusSuit, Shape(7, 11), Points(20, 21)),
				Shows(Bid._3H, IsRebid, Shape(6, 11), Points(17, 19)),
				Shows(Bid._4S, IsRebid, ExcellentPlusSuit, Shape(7, 11), Points(20, 21)),
				Shows(Bid._3S, IsRebid, Shape(6, 11), Points(17, 19)),

				// Above the 17-19 ceiling the hand still owes an answer, so it needs a band to keep
				// speaking instead of falling out of the ladder: a seven-card suit goes to game, a
				// six-card suit rebids at the jump level, and a long minor gets the backup the TODO
				// below asked for.  These are declared after the rungs above, so a hand already inside
				// 17-18, 17-19 or the excellent-suit 20-21 game band keeps its established bid.
				Shows(Bid._4H, IsRebid, Shape(7, 11), Maximum),
				Shows(Bid._4S, IsRebid, Shape(7, 11), Maximum),
				Shows(Bid._3H, IsRebid, Shape(6, 11), Maximum),
				Shows(Bid._3S, IsRebid, Shape(6, 11), Maximum),
				Shows(Bid._3C, IsRebid, Shape(6, 11), Maximum),
				Shows(Bid._3D, IsRebid, Shape(6, 11), Maximum),
				// TODO: Need to implement minors here too.  Long, strong minors need a backup if no reverse available.
				// 

				// TODO: Need to implement 3NT bid if long running minor.  Suits stopped????

				// Lowest priority if nothing else fits is bid NT
				Shows(Bid._1NT, Balanced, Points(Rebid1NT)),

				// Last of all: an answer is owed to a forcing call, and a Pass here would pass out a
				// contract partner insisted we keep bidding.  See AnswerIsOwed.
				AnswerIsOwed(ps)
            );
		// REMOVED THIS CRUTCH ---	choices.AddRules(Compete.CompBids(ps));
			return choices;
		}

		// An answer is owed to a call the convention marks forcing and none of the descriptive rungs
		// above describes this hand.  Bid the most natural continuation at the cheapest legal level, in
		// this order: support partner's suit with three-card tolerance, rebid the suit we named
		// ourselves, then the cheapest bid in a suit nobody has named.  The group is declared after
		// every other rung in the ladder, so it can never displace a descriptive bid or a no-trump
		// rebid, and it contains no Pass: a hand that owes an answer bids it.  A hand that nothing here
		// describes stays an explicit failure rather than an invented contract.
		private static CallFeatureGroup AnswerIsOwed(PositionState ps)
		{
			var group = new CallFeatureGroup();
			if (!ps.ForcedToBid) return group;

			Suit? partnerSuit = (ps.Partner.GetBidHistory(0) as Bid)?.Suit;
			Suit? ownSuit = (ps.GetBidHistory(0) as Bid)?.Suit;

			if (partnerSuit is Suit support)
			{
				var cheap = ps.BiddingState.Contract.NextAvailableBid(support);
				if (cheap != null) group.Features.Add(Shows(cheap, HasMinShape(support, 3), IsNotCueBid));
			}
			if (ownSuit is Suit rebid && (!partnerSuit.HasValue || rebid != partnerSuit.Value))
			{
				var cheap = ps.BiddingState.Contract.NextAvailableBid(rebid);
				if (cheap != null) group.Features.Add(Shows(cheap, HasMinShape(rebid, 5), IsNotCueBid));
			}

			// Cheapest legal level first, and among equal levels the highest-ranking suit.  Only suits
			// nobody has named, so this never bids an opponent's strain.
			var unbid = new List<Bid>();
			foreach (Suit s in Card.Suits)
			{
				if (ps.BiddingState.Contract.FirstToNameStrain.ContainsKey(s.ToStrain())) continue;
				var bid = ps.BiddingState.Contract.NextAvailableBid(s);
				if (bid != null) unbid.Add(bid);
			}
			foreach (var bid in unbid.OrderBy(b => b.Level).ThenByDescending(b => (int)b.Strain))
				group.Features.Add(Shows(bid, HasMinShape((Suit)bid.Suit, 3)));

			return group;
		}

		public static PositionCalls TwoOverOne(PositionState ps)
		{
			var choices = new PositionCalls(ps);
			var partnerSuit = ps.Partner.Bid.Suit.Value;
			choices.AddRules(
				PartnerBids(RespondBid2.SecondBid2Over1),

				// These show a trump suit.  Responder must play in this.
				// TODO: Should the idea of a "forced" trump suit be remembered in the bidding system?
				// This would allow competative bids to use this information to place the contract...
				// TODO: What is the length requirements and quality requirements for these bids?
				Properties(Bid._3H, agreeTrump: true, onlyIf: IsRebid),
				Properties(Bid._3S, agreeTrump: true, onlyIf: IsRebid),
				Shows(Bid._3H, IsRebid, Shape(7), ExcellentPlusSuit),
				Shows(Bid._3H, IsRebid, Shape(8), GoodPlusSuit),
				Shows(Bid._3H, IsRebid, Shape(9, 11)),
				Shows(Bid._3S, IsRebid, Shape(7), ExcellentPlusSuit),
				Shows(Bid._3S, IsRebid, Shape(8), GoodPlusSuit),
				Shows(Bid._3S, IsRebid, Shape(9, 11)),

				// If partner has shown hearts after we bid spades then agree on that suit.
				Properties(new[] {Bid._3H, Bid._4H }, agreeTrump: true, onlyIf: IsPartnersSuit),
				Shows(Bid._3H, IsPartnersSuit, Shape(3, 7), Points(14, 40)),
				Shows(Bid._4H, IsPartnersSuit, Shape(3, 7), Points(12, 13)),

				// Need to show any 4+ card major that is a new suit.  Reverses don't exist
				Shows(Bid._2H, IsNewSuit, Shape(4, 6)),
				Shows(Bid._2S, IsNewSuit, Shape(4, 6)),

				// TODO: If partner shows a minor then do we want to raise?  Or bid NT?  Or bid a new major if
				// we have one?  One D/2C/ Now shouldn't we show majors?  Or bid NT?
				// TODO:  If it was 1S/2H and we have 3+H then raise to 3 or 4 hearts...  Only special case.
				Shows(new Bid(3, partnerSuit), Fit8Plus),

				Shows(Bid._2NT, Balanced),

				Shows(Bid._2D, IsRebid, Shape(6, 11), LongestSuit),
				Shows(Bid._2H, IsRebid, Shape(6, 8), LongestSuit),
				Shows(Bid._2S, IsRebid, Shape(6, 8), LongestSuit),
				Shows(Bid._3C, IsRebid, Shape(6, 11), LongestSuit),

				Shows(Bid._2D, IsNewSuit, Shape(4, 6)),
				Shows(Bid._3C, IsNewSuit, Shape(4, 6)),
				Shows(Bid._3D, IsNewSuit, IsNonJump, Shape(4, 6))
			);
			return choices;
		}

		public static PositionCalls ResponderPassedInCompetition(PositionState ps)
		{
			var choices = new PositionCalls(ps);
			choices.AddRules(
				// TODO: This is way not finished.  Also I think that perhaps min-medium
				// would just rebid at the cheapest level??? Competition...
				// Rebid a 6 card suit
				Shows(Bid._2C, IsRebid, Shape(6, 11), Minimum),
				Shows(Bid._2D, IsRebid, Shape(6, 11), Minimum),
				Shows(Bid._2H, IsRebid, Shape(6, 11), Minimum),
				Shows(Bid._2S, IsRebid, Shape(6, 11), Minimum),

				Shows(Bid._3C, IsRebid, Shape(6, 11), MediumOrBetter),
				Shows(Bid._3D, IsRebid, Shape(6, 11), MediumOrBetter),
				Shows(Bid._3H, IsRebid, Shape(6, 11), MediumOrBetter),
				Shows(Bid._3S, IsRebid, Shape(6, 11), MediumOrBetter),

				Shows(Call.Pass)
			);
			return choices;
		}



		public static PositionCalls SemiForcingNT(PositionState ps)
		{
			// TODO: Check for interferrence...  Bid or X.
			var choices = new PositionCalls(ps);
			choices.AddRules(
				Shows(Call.Pass, Balanced, Points(12, 13)),

				Shows(Bid._2NT, Balanced, HighCardPoints(18, 19), Points(19, 20)),

				// GAME 640: with a minimum opener the six-card suit is the rebid, and it must outrank
				// showing a four-card second suit.  These rungs used to sit below the new-suit rungs, so
				// A5.KJT542.K.QJT3 (six hearts, four clubs) answered partner's 1NT with 2C instead of 2H.
				// Rebid first; a hand with no six-card suit still falls through to the new-suit rungs.
				Shows(Bid._2C, IsRebid, Shape(6, 11), Points(12, 16)),
				Shows(Bid._2D, IsRebid, Shape(6, 11), Points(12, 16)),
				Shows(Bid._2H, IsRebid, Shape(6, 11), Points(12, 16)),
				Shows(Bid._2S, IsRebid, Shape(6, 11), Points(12, 16)),

				Shows(Bid._2C, IsNewSuit, Shape(4, 6), Points(12, 16)),
				Shows(Bid._2D, IsNewSuit, Shape(4, 6), Points(12, 16)),
				Shows(Bid._2H, IsNewSuit, Shape(4, 6), Points(12, 16))

			);
			return choices;
		}
		public static PositionCalls OneNTOverMajorOpen(PositionState ps)
		{
			return ResponderChangedSuits(ps);
			// TODO: Do something more here
		}


		public static PositionCalls OneNTOverMinorOpen(PositionState ps)
		{
			return ResponderChangedSuits(ps);
		}

		public static PositionCalls TwoNTOverMinorOpen(PositionState ps)
		{
			return ResponderChangedSuits(ps);
		}

		public static PositionCalls ThreeNTOverClubOpen(PositionState ps)
		{
			return ResponderChangedSuits(ps);
		}

		public static PositionCalls ResponderBidNT(PositionState ps)
		{
			// GAME 640: after partner answers our opening with 1NT in competition, a minimum opener
			// with a six-card suit must rebid it (A5.KJT542.K.QJT3 rebids 2H, not Pass).  This used to
			// delegate straight to the generic competitive ladder, which has fit-raises and pair-point
			// NT bids but no natural "rebid my six-card suit" rung, so nothing matched and it passed.
			// Offer the six-card rebid ahead of that ladder.  The rebid is declared first so it wins
			// over a new four-card minor; a hand with no six-card suit matches none of these rungs and
			// falls through to the competitive ladder exactly as before.  Cappelletti cannot apply here
			// (it needs the OPPONENTS to have opened 1NT; this is our opening), so the ladder below is
			// the same one GetPositionCalls routes this position to.
			var choices = new PositionCalls(ps);
			choices.AddRules(
				Shows(Bid._2C, IsRebid, Shape(6, 11), Minimum),
				Shows(Bid._2D, IsRebid, Shape(6, 11), Minimum),
				Shows(Bid._2H, IsRebid, Shape(6, 11), Minimum),
				Shows(Bid._2S, IsRebid, Shape(6, 11), Minimum)
			);
			choices.AddRules(Compete.CompBids(ps));
			return choices;
		}

		public static PositionCalls ResponderRaisedMinor(PositionState ps)
		{
			// TODO: More to do here...
			var choices = new PositionCalls(ps);
			choices.AddRules(Compete.CompBids(ps));
			return choices;
		}

		public static PositionCalls ResponderRaisedMajor(PositionState ps)
		{
			var choices = new PositionCalls(ps);
			choices.AddRules(SaycSlam.BlackwoodFor);
			// Slam exploration opposite a LIMIT raise comes BEFORE the game signoff: a strong opening
			// (16+ starting points) with a fit and a side-suit control cuebids that control to invite slam
			// cooperation, instead of signing off at 4M. A minimum opening still falls through to game.
			// Shared by SAYC and 2/1 (both wire major raises here). See SlamTryAfterLimitRaiseTests.
			AddSlamTryOverLimitRaise(choices, ps);
			choices.AddRules(
				// TODO: These are not reall game invitations...
				PartnerBids(Bid._3H, RespondBid2.OpenerInvitedGame),
				PartnerBids(Bid._3S, RespondBid2.OpenerInvitedGame),

				// TODO: Game invitation shoudl always be help suit...  At least if that convention
				// is in use.  
				Shows(Bid._3H, Fit8Plus, PairPoints(PairGameInvite)),
				Shows(Bid._3S, Fit8Plus, PairPoints(PairGameInvite)),

                Shows(Bid._4H, Fit8Plus, PairPoints(PairGame)),
				Shows(Bid._4S, Fit8Plus, PairPoints(PairGame))
			);

			return choices;
		}

		// Partner's last call is a limit raise of the agreed major (3 of trump, showing ~10-12).
		static readonly StaticConstraint PartnerLimitRaised = new SimpleStaticConstraint(
			(call, ps) => ps.Partner.Bid is Bid b && b.Level == 3
				&& ps.PairState.TrumpSuit is Suit t && b.Suit == t,
			description: "partner's limit raise");

		static void AddSlamTryOverLimitRaise(PositionCalls choices, PositionState ps)
		{
			if (!(ps.PairState.TrumpSuit is Suit trump)) return;
			// Cuebid the cheapest side-suit control below game: 4C/4D always; 4H only when spades are trump
			// (4H would be game with hearts trump). Each is forcing and shows a control in that suit.
			var cuebids = new List<(Bid bid, Suit suit)> { (Bid._4C, Suit.Clubs), (Bid._4D, Suit.Diamonds) };
			if (trump == Suit.Spades) cuebids.Add((Bid._4H, Suit.Hearts));
			foreach (var (bid, suit) in cuebids)
			{
				if (suit == trump) continue;
				choices.AddRules(
					Properties(bid, SlamTryOverLimitRaise, forcing1Round: true, convention: UserText.SlamTryCuebid),
					Shows(bid, Fit(8, trump), Points(16, 40), PartnerLimitRaised, new Control(suit))
				);
			}
		}

		// Responder (the limit raiser) answers opener's slam-try cuebid: a minimum signs off at game;
		// a maximum asks for key cards so the partnership can place the slam.
		public static PositionCalls SlamTryOverLimitRaise(PositionState ps)
		{
			var choices = new PositionCalls(ps);
			if (ps.PairState.TrumpSuit is Suit trump)
			{
				choices.AddRules(
					Shows(new Bid(4, trump), Fit(8, trump), Points(11, 11)),
					Properties(Bid._4NT, Blackwood.RespondKeyCards, forcing1Round: true, convention: UserText.Blackwood),
					Shows(Bid._4NT, Fit(8, trump), Points(12, 12))
				);
			}
			choices.AddRules(Compete.CompBids(ps));
			return choices;
		}
	

	}
}

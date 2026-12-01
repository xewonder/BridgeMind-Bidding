using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using BridgeBidding.PBN;

namespace BridgeBidding
{
	public enum Scoring { MP, IMP };

   	public enum Vulnerable { None = 0, NS = 1, EW = 2, All = 3 }

    public enum Pair { NS, EW }


	public static class BridgeBidder
	{
		/// <summary>
		/// Suggests the next bid in the auction given a specified hand in a deal.  Where applicable, strings
		/// adhere to the Portable Bridge Notation (PBN) format.
		/// </summary>
		/// <param name="deal">Deal string in PBN format of D:h1 h2 h3 h4 where D: is the direction of the
		/// dealer, and h1-4 are full hands in PBN format or "-" to indicate unknown hands.  The hand for the next to act
		/// must be known.</param>
		/// <param name="vulnerable">One of "None", "All", "NS" or "EW"</param>
		/// <param name="auction">Can be null to or empty string to indicate no auction.  Otherwise contains
		/// a space separated string compatible with the PBN auction format.</param>
		/// <param name="bidSystemNS">Canonical system identifier for North/South (see
		/// <see cref="BiddingIdentifiers.SelectableSystems"/>).  Unknown identifiers throw.</param>
		/// <param name="bidSysttemEW">Canonical system identifier for East/West.</param>
		/// <param name="conventionsNS">Optional convention identifiers for North/South, comma
		/// separated (see <see cref="BiddingIdentifiers.Conventions"/>).  Null means no optional
		/// conventions, which is what every caller that predates this parameter gets.</param>
		/// <param name="conventionsEW">Optional convention identifiers for East/West.</param>
		/// <returns></returns>
		/// <exception cref="ArgumentException"></exception>
		/// <exception cref="ArgumentNullException"></exception>
		/// <exception cref="AuctionException"></exception>
		public static string SuggestBid(string deal, string vulnerable, string auction, string bidSystemNS = "TwoOverOneGameForce", string bidSystemEW = "TwoOverOneGameForce", string conventionsNS = null, string conventionsEW = null)
		{
			return SuggestCallDetails(deal, vulnerable, auction, bidSystemNS, bidSystemEW, conventionsNS, conventionsEW)
				.Call.ToString();
		}

		/// <summary>
		/// The same suggestion as <see cref="SuggestBid"/>, but returning the engine's own
		/// <see cref="CallDetails"/> for the call it chose instead of only the call text.  This is
		/// what makes capability reporting possible without a second copy of the bidding logic:
		/// the annotations, the forcing flags and the position that produced the call all travel
		/// with it, so a caller can say whether the call is part of a selected convention or a
		/// named gap rather than guessing from the bid string.
		///
		/// <see cref="SuggestBid"/> is now a one-line projection of this method, so the two can
		/// never disagree about which call is suggested.
		/// </summary>
		public static CallDetails SuggestCallDetails(string deal, string vulnerable, string auction, string bidSystemNS = "TwoOverOneGameForce", string bidSystemEW = "TwoOverOneGameForce", string conventionsNS = null, string conventionsEW = null)
		{
			// Validated against the registry and then actually plumbed into the Game, so the
			// configured system and conventions drive the rules.  Previously these two strings
			// were compared against a single hard-coded name and then discarded - the game was
			// always built with a null system, so a caller could not configure anything.
			// An unknown identifier throws rather than falling back: silently bidding the
			// default would let a caller believe it received an agreement it did not ask for.
			var systemNS = RequireCanonicalSystem(bidSystemNS, nameof(bidSystemNS));
			var systemEW = RequireCanonicalSystem(bidSystemEW, nameof(bidSystemEW));
			// Parsing validates the tokens and rejects a mutually incompatible pair before any
			// call is made, so the two Cappelletti variants can never both be active.
			var conventionsNs = ConventionSet.Parse(conventionsNS);
			var conventionsEw = ConventionSet.Parse(conventionsEW);

			var game = Game.Parse(deal, vulnerable);
			game.BidSystemNS = systemNS;
			game.BidSystemEW = systemEW;
			game.ConventionsNS = conventionsNs.ToSpecificationString();
			game.ConventionsEW = conventionsEw.ToSpecificationString();
			game.ParseAuction(auction);
			return SuggestCall(game);
		}

		private static string RequireCanonicalSystem(string bidSystem, string parameterName)
		{
			var canonical = BiddingIdentifiers.CanonicalSystem(bidSystem);
			if (canonical == null)
			{
				throw new ArgumentException(
					$"Unknown bidding system '{bidSystem}' for {parameterName}. Supported systems: " +
					$"{string.Join(", ", BiddingIdentifiers.SelectableSystems)}.",
					parameterName);
			}
			return canonical;
		}

		// TODO: Add bidding system parameters here.  
		public static CallDetails SuggestCall(Game game, bool throwExceptionIfNoBestCall = false)
		{
			var biddingState = new BiddingState(game);
			if (!biddingState.NextToAct.HasHand)
			{
				throw new AuctionException(null, biddingState.NextToAct.Direction, biddingState.Contract,
								"Can not suggest next bid when position has no defined hand.");
			}
			var choices = biddingState.GetCallChoices();
			if (choices.BestCall != null) return choices.BestCall;
			if (throwExceptionIfNoBestCall)
				throw new AuctionException(null, biddingState.NextToAct.Direction, biddingState.Contract,
						"No suggested call given by bidding system.");
			// Passing is a call with a meaning, not a neutral default.  A conforming Pass rule would
			// have been BestCall above, so reaching here means no rule endorsed anything.  If partner's
			// call still demands an answer, silently returning Pass converts that call - a takeout
			// double, most often - into penalties, so report the missing rung instead of bidding it.
			if (biddingState.NextToAct.ForcedToBid)
				throw new AuctionException(null, biddingState.NextToAct.Direction, biddingState.Contract,
						"No suggested bid for a position still forced to answer partner's call.");
			//
			// This is an error, so we will just pass.  If there is a rule for pass then select it,
			// otherwise create one.
			if (!choices.ContainsKey(Call.Pass)) choices.AddPassRule();
			return choices[Call.Pass];
		}

		// Not implemented.  The default system token is the registry's canonical default rather
		// than "SAYC": BiddingIdentifiers.CanonicalSystem refuses "SAYC", so advertising it as a
		// default here would name a token the library rejects the moment these are implemented.
		public static string[] ExplainHistory(string deal, string auction, string nsSystem = BiddingIdentifiers.TwoOverOneGameForce, string ewSystem = BiddingIdentifiers.TwoOverOneGameForce)
		{
			throw new NotImplementedException();
		}

		public static HandSummary[] SummarizeHistory(string deal, string auction, string nsSystem = BiddingIdentifiers.TwoOverOneGameForce, string ewSystem = BiddingIdentifiers.TwoOverOneGameForce)
		{
			throw new NotImplementedException();
		}







		// PBN defines deal import as D:(hand1) (hand2) (hand3) (hand4)
		// where "D" is be equal to the dealer.  
		

	}
}

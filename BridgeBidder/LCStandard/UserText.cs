using System.Collections.Generic;
using System.Diagnostics;


namespace BridgeBidding
{
    public static class UserText
    {
        // Conventions
        public static string Blackwood = "Blackwood";
        public static string Cappelletti = "Cappelletti";
        public static string ModifiedCappelletti = "Modified Cappelletti";
        // Suffixes for the Cappelletti explanations.  The variant name is prepended by the
        // convention itself, so an opponent is always told WHICH of the two agreements is in
        // use: the same denomination means different things under each, and alerting a
        // Modified Cappelletti 2C as plain "Cappelletti" would describe a different system
        // than the one being played.  Each suffix states only what the matching rule accepts.
        public static string CappellettiOneSuited = "one long suit (6+), any denomination";
        public static string CappellettiBothMajors = "5-5 or better in both majors";
        public static string CappellettiHeartsAndMinor = "5+ hearts and a 5+ minor";
        public static string CappellettiSpadesAndMinor = "5+ spades and a 5+ minor";
        public static string CappellettiBothMinors = "5-5 or better in both minors";
        public static string CappellettiPenalty = "penalty double of 1NT";
        public static string CappellettiRelay = "relay ask for partner's suit";
        public static string CappellettiMinorAsk = "ask for partner's minor";
        public static string CappellettiMajorInvite = "game invitation, partner chooses the major";
        // Marks a call the engine produced WITHOUT a Cappelletti agreement behind it, so the
        // position is reported as outside the convention instead of being described as part of
        // it.  Same device as PrecisionUnsupported below: the engine must always return a legal
        // call, but a caller that asks can always tell which of the two it got.
        public static string CappellettiUnsupported = "Unsupported Cappelletti position";
        public static string Gerber = "Gerber";
        public static string JacobyTransfer = "Jacoby Transfer";
        public static string Jacoby2NT = "Jacoby 2NT";
        public static string Jacoby2NTDescription = "4+ card support for opener's major with game-going values";
        public static string Michaels = "Michaels";
        public static string NegativeDouble = "Negative Double";
        // Precision Club explanations.  The 1C alert states what the bid does NOT promise,
        // because a reader who assumes it shows clubs will mis-defend every such auction.
        public static string PrecisionStrongClub = "Precision strong club";
        public static string PrecisionStrongClubAlert =
            "Precision: artificial, 16+ HCP, forcing one round; promises no clubs";
        public static string PrecisionNegative = "Precision negative response";
        public static string PrecisionNegativeDouble = "Precision negative double";
        public static string PrecisionNegativeAlert = "Precision: negative, 0-7 HCP";
        public static string PrecisionPositive = "Precision positive response";
        public static string PrecisionPositiveNotrumpAlert =
            "Precision: positive, 8+ HCP, no five-card suit";
        // Convention names for the limited-opening structure.  They deliberately say "limited":
        // a reader who sees "Precision response" alone could assume the strong-club meanings.
        public static string PrecisionResponse = "Precision response to a limited opening";
        public static string PrecisionRebid = "Precision opener rebid after a limited opening";
        // Distinct labels for the strong-club sequence: an opener rebid after the 1C negative is
        // a 16+ hand re-describing itself, a different agreement from a rebid after an 11-15
        // opening, and labelling both "limited" would misdescribe the auction to the user.
        public static string PrecisionStrongClubRebid = "Precision opener rebid after the 1C negative";
        public static string PrecisionNegativeFollowUp = "Precision responder second call after the 1C negative";
        // Marks a call the engine produced WITHOUT a Precision agreement behind it, so the
        // position is reported as unsupported instead of being described as part of the system.
        public static string PrecisionUnsupported = "Unsupported Precision continuation";
        public static string OneNoTrumpRange = "15 to 17";
        public static string TransferToHearts = $"Transfer to {Suit.Hearts.ToSymbol()}";
        public static string TransferToSpades = $"Transfer to {Suit.Spades.ToSymbol()}";
        public static string TransferToClubs = $"Transfer to {Suit.Clubs.ToSymbol()}";
        public static string ShowsVoidOrSingleton = "Shows void or singleton in bid suit";
        public static string Stayman = "Stayman";
        public static string Strong = "Strong";
        public static string TakeoutDouble = "Takeout Double";
        public static string SemiForcing = "semi-forcing";

    }
}
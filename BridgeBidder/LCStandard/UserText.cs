using System.Collections.Generic;
using System.Diagnostics;


namespace BridgeBidding
{
    public static class UserText
    {
        // Conventions
        public static string Blackwood = "Blackwood";
        public static string SlamTryCuebid = "Slam try (control cuebid)";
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
        //
        // Since the fundamentals were implemented this prefix marks a GAP, and the engine reports
        // only two of them (a non-1NT opening and the advanced continuations), neither of which it
        // ever stamps on a call.  It is kept because GapNameOf reads it and the wire contract
        // publishes it: a position that stops being modelled must come back through here, and
        // Cappelletti.StampedGaps is the array that says whether it did.
        public static string CappellettiUnsupported = "Unsupported Cappelletti position";
        // A SEPARATE agreement, not a hole in one: the pair that has not switched on
        // CappellettiAfterPass plays the natural/competitive ladder in the passed-hand seat, and
        // the engine says so on the call so a reader is never left to infer it.  Deliberately NOT
        // the unsupported prefix above, because the answer is the agreed one.
        public static string CappellettiAfterPassOff = "Cappelletti not agreed for a passed hand";
        public static string CappellettiAfterPassTakenout = "takeout double by a passed hand";
        public static string CappellettiInterferenceTakeout = "takeout of the unbid suits";
        public static string CappellettiInterferenceCueAsk = "cue-bid ask in the opponents' suit";
        public static string CappellettiInterferencePass = "no fit and nothing to describe now";
        public static string CappellettiInterferenceNotrump = "natural competitive invitation";
        public static string CappellettiStaysOn = "the convention stays on over a double";
        public static string CappellettiRedoubleValues = "redouble, 10+ values";
        public static string CappellettiRedoubleRunout = "natural run-out, 5+ cards, weak";
        public static string CappellettiRedoubleBothMinors = "both minors, run-out";
        public static string CappellettiRedoublePenalty = "values for penalty over their redouble";
        public static string CappellettiLeaveItIn = "leave the redoubled 1NT in for penalty";
        public static string CappellettiLightEscape = "light natural escape from the redoubled 1NT";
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
        // SAYC ("BridgeMind SAYC v1") explanations.  The system shares the standard openings,
        // 1NT/2NT structure and defensive bidding, but its responses and rebids carry their OWN
        // agreements, so they are labelled distinctly rather than reusing the 2/1 text.
        public static string SaycBlackwood = "Standard Blackwood";
        public static string SaycResponse = "SAYC response";
        public static string SaycRebid = "SAYC opener rebid";
        public static string SaycResponderRebid = "SAYC responder second call";
        // Marks a call the engine produced WITHOUT a SAYC agreement behind it, so the position is
        // reported as unsupported instead of being described as part of the system.  Same device
        // as PrecisionUnsupported: a legal call is still returned, but a caller that asks can tell
        // which of the two it got.
        public static string SaycUnsupported = "Unsupported SAYC continuation";
        // The two agreements that most distinguish SAYC from the 2/1 structure, announced on the
        // calls that carry them so a reader is never left to assume the 2/1 meaning.
        public static string SaycNonForcing1NT = "6 to 10, non-forcing";
        public static string SaycTwoLevelNewSuit = "10+ HCP, forcing one round (not game forcing)";
        public static string SaycStrongJumpShift = "strong jump shift, game forcing";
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
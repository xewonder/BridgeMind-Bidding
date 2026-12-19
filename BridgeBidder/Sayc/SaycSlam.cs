using System;
using System.Collections.Generic;

namespace BridgeBidding
{
    /// <summary>
    /// The system-aware slam-agreement gate shared by the ladders that BOTH the standard
    /// structure and SAYC reach (<see cref="Compete"/>, <see cref="NoTrump"/>,
    /// <see cref="Strong2Clubs"/>).
    ///
    /// WHY THIS EXISTS.  Those ladders used to add 1430 key-card Blackwood and Gerber
    /// unconditionally.  SAYC agrees neither: it plays STANDARD ace-asking Blackwood
    /// (<see cref="SaycBlackwood"/>) and does not agree Gerber at all.  Rather than fork every
    /// shared ladder into a second copy that could drift, the slam rungs are routed through
    /// here, which returns the standard agreements for every system EXCEPT SAYC.
    ///
    /// The gate is keyed on the acting partnership's own <see cref="Sayc"/> system instance, so
    /// a 2/1 or Precision partnership gets the byte-identical 1430 Blackwood + Gerber it always
    /// had: <see cref="BlackwoodFor"/> returns <c>Blackwood.InitiateConvention(ps)</c> and
    /// <see cref="GerberFor"/> returns <c>Gerber.InitiateConvention(ps)</c> for them.  Only a
    /// SAYC partnership sees the standard ask and the Gerber gate closed.
    /// </summary>
    internal static class SaycSlam
    {
        /// <summary>True only when the acting partnership selected the SAYC system.</summary>
        public static bool IsSayc(PositionState ps) => ps.PairState.BiddingSystem is Sayc;

        /// <summary>
        /// The Blackwood agreement for this partnership: standard ace-asking for SAYC, the
        /// 1430 key-card ask for every other system.  Usable both as a method group
        /// (<c>AddRules(SaycSlam.BlackwoodFor)</c>) and as a call (<c>AddRange(BlackwoodFor(ps))</c>).
        /// </summary>
        public static IEnumerable<CallFeature> BlackwoodFor(PositionState ps) =>
            IsSayc(ps) ? SaycBlackwood.InitiateConvention(ps) : Blackwood.InitiateConvention(ps);

        /// <summary>
        /// The Gerber agreement for this partnership: none for SAYC (it does not agree Gerber),
        /// the standard 4C ask for every other system.  An empty sequence adds no rung, so the
        /// natural meaning of 4C is left untouched for a SAYC pair.
        /// </summary>
        public static IEnumerable<CallFeature> GerberFor(PositionState ps) =>
            IsSayc(ps) ? Array.Empty<CallFeature>() : Gerber.InitiateConvention(ps);

        /// <summary>
        /// Whether Gerber is in force for this partnership AND this auction.  For SAYC it is
        /// always false (Gerber is not agreed), so a natural competitive 4C is never suppressed
        /// by a convention the pair does not play.  For every other system it is exactly
        /// <see cref="Gerber.Applies"/>, so the standard ladder is byte-identical.
        /// </summary>
        public static readonly StaticConstraint GerberApplies =
            new SimpleStaticConstraint((call, ps) => !IsSayc(ps) && Gerber.Applies.Conforms(call, ps),
                logDescription: "Gerber is agreed and partner's last bid was 1NT or 2NT");
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace BridgeBidding
{
    /// <summary>
    /// The canonical identifiers this library accepts for a bidding SYSTEM and for a
    /// CONVENTION, plus the rules about which of them may be combined.
    ///
    /// Two separate namespaces on purpose.  A system is a complete opening structure
    /// (Standard American / 2-over-1, or Precision Club); a convention is a single
    /// agreement that replaces the natural meaning of particular calls inside whatever
    /// system the pair plays.  A caller configures one system per partnership and any
    /// number of mutually compatible conventions.
    ///
    /// Every identifier here is matched case-insensitively and is the exact string a
    /// front end should offer the user.  Anything else is rejected with an
    /// <see cref="ArgumentException"/> naming the unknown token - the library never
    /// silently falls back to a different agreement than the one that was asked for.
    /// </summary>
    public static class BiddingIdentifiers
    {
        // ── Systems ────────────────────────────────────────────────────────────
        /// <summary>Standard American / 2-over-1 game force.  The library default.</summary>
        public const string TwoOverOneGameForce = "TwoOverOneGameForce";

        /// <summary>
        /// Legacy name for the standard structure, still accepted by PBN fixtures that carry
        /// a <c>BidSystemNS</c>/<c>BidSystemEW</c> tag.  Not offered as a selectable system.
        /// </summary>
        public const string LCBasic = "LC-Basic";

        /// <summary>Precision Club: strong artificial 1C, natural limited openings.</summary>
        public const string PrecisionClub = "PrecisionClub";

        /// <summary>Accepted alias for <see cref="PrecisionClub"/>.</summary>
        public const string Precision = "Precision";

        /// <summary>
        /// Flipped to true by the commit that implements the Precision opening structure.
        /// While it is false, "PrecisionClub" is rejected by <see cref="CanonicalSystem"/> and
        /// is not listed in <see cref="SelectableSystems"/>, so the identifier is never
        /// advertised as selectable before the engine can actually bid it.  A front end that
        /// offered a system the engine rejects would be promising a treatment it cannot keep.
        /// </summary>
        public static readonly bool PrecisionImplemented = true;

        /// <summary>
        /// The identifiers that denote a DISTINCT selectable system this build can bid.
        /// Aliases collapse onto their canonical name (see <see cref="CanonicalSystem"/>).
        /// </summary>
        public static readonly string[] SelectableSystems = PrecisionImplemented
            ? new[] { TwoOverOneGameForce, PrecisionClub }
            : new[] { TwoOverOneGameForce };

        /// <summary>
        /// Every accepted system token, including aliases, so a caller can validate against
        /// one array instead of duplicating the list.
        /// </summary>
        public static readonly string[] Systems = PrecisionImplemented
            ? new[] { TwoOverOneGameForce, PrecisionClub, Precision }
            : new[] { TwoOverOneGameForce };

        // ── Conventions ────────────────────────────────────────────────────────
        /// <summary>Standard Cappelletti (also called Hamilton) over an opponent's 1NT.</summary>
        public const string Cappelletti = "Cappelletti";

        /// <summary>Accepted alias for <see cref="Cappelletti"/>.</summary>
        public const string Hamilton = "Hamilton";

        /// <summary>
        /// The distinct Modified Cappelletti treatment.  NOT the same agreement as
        /// <see cref="Cappelletti"/>: the one-suited and both-majors hands swap
        /// denominations.  The two may never be configured together.
        /// </summary>
        public const string ModifiedCappelletti = "ModifiedCappelletti";

        /// <summary>The convention identifiers a caller may send.</summary>
        public static readonly string[] Conventions =
        {
            Cappelletti, Hamilton, ModifiedCappelletti
        };

        /// <summary>
        /// Pairs of conventions that describe the SAME calls with DIFFERENT meanings and
        /// therefore cannot both be active for one partnership.  Enforced by
        /// <see cref="ConventionSet.Parse"/>; exposed so a front end can grey out an
        /// incompatible checkbox instead of discovering the conflict at bid time.
        /// </summary>
        public static readonly (string A, string B)[] IncompatiblePairs =
        {
            (Cappelletti, ModifiedCappelletti)
        };

        /// <summary>
        /// Collapses an alias onto the canonical identifier.  Returns null when the token
        /// is not a system this build can bid.
        ///
        /// "SAYC" deliberately returns null rather than aliasing onto TwoOverOneGameForce:
        /// the library implements one standard structure, and treating SAYC as a synonym for
        /// it would let a front end offer agreements the engine does not actually bid.
        /// </summary>
        public static string CanonicalSystem(string systemId)
        {
            if (string.IsNullOrWhiteSpace(systemId)) return null;
            var trimmed = systemId.Trim();
            if (Matches(trimmed, TwoOverOneGameForce)) return TwoOverOneGameForce;
            if (PrecisionImplemented && Matches(trimmed, PrecisionClub)) return PrecisionClub;
            if (PrecisionImplemented && Matches(trimmed, Precision)) return PrecisionClub;
            return null;
        }

        /// <summary>
        /// Collapses an alias onto the canonical convention identifier.  Returns null when
        /// the token is not a known convention.
        /// </summary>
        public static string CanonicalConvention(string conventionId)
        {
            if (string.IsNullOrWhiteSpace(conventionId)) return null;
            var trimmed = conventionId.Trim();
            if (Matches(trimmed, Hamilton)) return Cappelletti;
            if (Matches(trimmed, Cappelletti)) return Cappelletti;
            if (Matches(trimmed, ModifiedCappelletti)) return ModifiedCappelletti;
            return null;
        }

        /// <summary>
        /// Tokens a caller is known to send that this build deliberately refuses, with the reason.
        /// Published by GET /bidding-options so a front end can grey one out with an explanation
        /// instead of discovering the 400 at bid time.  Every entry here really is refused by
        /// <see cref="CanonicalSystem"/>; BiddingOptionsApiTests posts each one and asserts the
        /// 400, so this list cannot advertise a refusal the engine does not make.
        /// </summary>
        public static readonly (string Token, string Reason)[] RejectedTokens =
        {
            ("SAYC",
             "This library implements one standard structure, TwoOverOneGameForce, and does not claim " +
             "that structure is SAYC. Send TwoOverOneGameForce."),
            (LCBasic,
             "A legacy PBN BidSystemNS/BidSystemEW tag value only. It is understood when a game is " +
             "parsed from PBN, but it is not a valid bidSystemNS/bidSystemEW request field. Send " +
             "TwoOverOneGameForce."),
        };

        /// <summary>How much of an agreement this build actually bids.</summary>
        public static BiddingSupport SupportForSystem(string canonicalSystemId) =>
            canonicalSystemId == PrecisionClub ? BiddingSupport.Partial : BiddingSupport.Full;

        /// <summary>
        /// Both Cappelletti variants are Partial: the overcall and its advances are implemented,
        /// and the positions named in <see cref="UnsupportedContinuationsForConvention"/> fall
        /// through to the generic competitive ladder.
        /// </summary>
        public static BiddingSupport SupportForConvention(string canonicalConventionId) =>
            BiddingSupport.Partial;

        /// <summary>Aliases that collapse onto a canonical system identifier.</summary>
        public static string[] AliasesForSystem(string canonicalSystemId)
        {
            if (canonicalSystemId == PrecisionClub) return new[] { Precision };
            return Array.Empty<string>();
        }

        /// <summary>Aliases that collapse onto a canonical convention identifier.</summary>
        public static string[] AliasesForConvention(string canonicalConventionId)
        {
            if (canonicalConventionId == Cappelletti) return new[] { Hamilton };
            return Array.Empty<string>();
        }

        /// <summary>
        /// The conventions that cannot be active at the same time as <paramref name="canonicalConventionId"/>,
        /// derived from <see cref="IncompatiblePairs"/> so this can never drift from the rule
        /// <see cref="ConventionSet.Parse"/> actually enforces.
        /// </summary>
        public static string[] IncompatibleWith(string canonicalConventionId) =>
            IncompatiblePairs
                .Where(p => Matches(p.A, canonicalConventionId))
                .Select(p => p.B)
                .Concat(IncompatiblePairs
                    .Where(p => Matches(p.B, canonicalConventionId))
                    .Select(p => p.A))
                .ToArray();

        /// <summary>
        /// The positions a partially supported SYSTEM does not bid, named as the implementing
        /// class names them.  Every entry is a real fall-through to
        /// <c>StrongClub.UnsupportedContinuation</c>: those positions still return a legal call,
        /// but the call is the generic competitive ladder and must not be described to a user as
        /// part of the agreement.  Kept here rather than only in the XML docs so that the coach
        /// UI reads the same list the engine is tested against.
        /// </summary>
        public static string[] UnsupportedContinuationsForSystem(string canonicalSystemId)
        {
            if (canonicalSystemId == PrecisionClub)
            {
                return new[]
                {
                    "slam exploration after the strong artificial 1C (no control bids, no key-card asks, no ask-bid structure)",
                    "the 2C/2D waiting or three-suited positive responses used by some Precision variants",
                    "any rebid by responder after opener's rebid over the 1D negative",
                    "opener's rebid at the three level other than 3NT (no jump shifts, no splinters)",
                    "responses to the limited openings (1D, 1H, 1S, 1NT, 2C, 2D) and to the weak openings",
                    "any auction after the opponents intervene over a limited opening",
                    "a redouble by responder, and any meaning for the opponents' double of 1C beyond the negative-double interference structure",
                };
            }
            return Array.Empty<string>();
        }

        /// <summary>
        /// The positions a partially supported CONVENTION does not bid.  Same rule as
        /// <see cref="UnsupportedContinuationsForSystem"/>: a legal call is still produced, but
        /// it is not part of the convention.
        /// </summary>
        public static string[] UnsupportedContinuationsForConvention(string canonicalConventionId)
        {
            if (canonicalConventionId == Cappelletti || canonicalConventionId == ModifiedCappelletti)
                return CappellettiGaps;
            return Array.Empty<string>();
        }

        // Shared by both variants because they differ only in which denomination carries which
        // hand type; the trigger position and the unsupported positions are the same for both.
        private static readonly string[] CappellettiGaps =
        {
            "a passed hand: the trigger requires the seat's first non-pass call, so a hand that opened with Pass falls through to the natural overcall ladder",
            "Cappelletti over an opponent's 1NT overcall, or over a 2NT or strong-club opening: only a 1NT opening bid is a trigger",
            "any opponent interference over our Cappelletti bid other than a Pass",
            "Lebensohl-style distinctions, a 3-level ask after the both-majors bid, slam exploration after a Cappelletti overcall, and a run-out by a strong advancer",
            "Cappelletti over a 1NT opening that has been doubled or redoubled",
        };

        private static bool Matches(string value, string identifier) =>
            string.Equals(value, identifier, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// How much of an agreement a build actually bids.  Published verbatim by GET
    /// /bidding-options so a front end cannot describe a treatment the engine does not
    /// implement.  <see cref="Partial"/> does NOT mean unselectable: a partially supported
    /// agreement still returns a legal call in every position, but the calls outside the
    /// supported set are the generic competitive ladder and must not be presented as part of
    /// the agreement.  See <c>BiddingIdentifiers.UnsupportedContinuationsFor*</c> for the
    /// named gaps.
    /// </summary>
    public enum BiddingSupport
    {
        /// <summary>Every position this agreement can appear in is bid by the agreement.</summary>
        Full,

        /// <summary>
        /// The core positions are bid by the agreement; the rest fall through to the generic
        /// competitive ladder and are listed by name.
        /// </summary>
        Partial
    }

    /// <summary>
    /// The set of conventions one partnership has agreed.  Immutable, and produced only
    /// through <see cref="Parse"/> so that an unknown or self-contradictory request can
    /// never reach the bidding rules half-applied.
    /// </summary>
    public sealed class ConventionSet
    {
        /// <summary>No optional conventions: every call keeps its natural meaning.</summary>
        public static readonly ConventionSet None = new ConventionSet(cappelletti: false, modifiedCappelletti: false);

        public ConventionSet(bool cappelletti, bool modifiedCappelletti)
        {
            if (cappelletti && modifiedCappelletti)
            {
                // Defensive: Parse() already rejects this, but the constructor is public.
                throw new ArgumentException(
                    $"{BiddingIdentifiers.Cappelletti} and {BiddingIdentifiers.ModifiedCappelletti} " +
                    "assign different meanings to the same calls and cannot both be active.");
            }
            Cappelletti = cappelletti;
            ModifiedCappelletti = modifiedCappelletti;
        }

        /// <summary>Standard Cappelletti / Hamilton over an opponent's 1NT opening.</summary>
        public bool Cappelletti { get; }

        /// <summary>The distinct Modified Cappelletti treatment over an opponent's 1NT opening.</summary>
        public bool ModifiedCappelletti { get; }

        /// <summary>
        /// True when either Cappelletti treatment is active.  The two variants share the
        /// trigger position (an opponent has opened 1NT) and the advance/rebid plumbing,
        /// and differ only in which denomination carries which hand type.
        /// </summary>
        public bool PlaysCappellettiFamily => Cappelletti || ModifiedCappelletti;

        /// <summary>
        /// Parses a specification string: convention identifiers separated by commas,
        /// semicolons or spaces.  Null or whitespace yields <see cref="None"/>, which keeps
        /// every existing caller's behaviour unchanged.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// A token is not a known convention, or two tokens are mutually incompatible.
        /// </exception>
        public static ConventionSet Parse(string specification)
        {
            if (string.IsNullOrWhiteSpace(specification)) return None;

            var canonical = new List<string>();
            foreach (var raw in specification.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var name = BiddingIdentifiers.CanonicalConvention(raw);
                if (name == null)
                {
                    throw new ArgumentException(
                        $"Unknown convention '{raw}'. Supported conventions: " +
                        $"{string.Join(", ", BiddingIdentifiers.Conventions)}.");
                }
                if (!canonical.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    canonical.Add(name);
                }
            }

            foreach (var pair in BiddingIdentifiers.IncompatiblePairs)
            {
                if (canonical.Contains(pair.A, StringComparer.OrdinalIgnoreCase) &&
                    canonical.Contains(pair.B, StringComparer.OrdinalIgnoreCase))
                {
                    throw new ArgumentException(
                        $"Conventions '{pair.A}' and '{pair.B}' are incompatible: both define the " +
                        "same calls over an opponent's 1NT with different meanings. Choose one.");
                }
            }

            return new ConventionSet(
                cappelletti: canonical.Contains(BiddingIdentifiers.Cappelletti, StringComparer.OrdinalIgnoreCase),
                modifiedCappelletti: canonical.Contains(BiddingIdentifiers.ModifiedCappelletti, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>Round-trips through <see cref="Parse"/>.</summary>
        public string ToSpecificationString() =>
            string.Join(",", CanonicalNames());

        public IEnumerable<string> CanonicalNames()
        {
            if (Cappelletti) yield return BiddingIdentifiers.Cappelletti;
            if (ModifiedCappelletti) yield return BiddingIdentifiers.ModifiedCappelletti;
        }

        public override string ToString() =>
            PlaysCappellettiFamily ? ToSpecificationString() : "(none)";
    }
}

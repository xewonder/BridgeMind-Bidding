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
        /// Standard American Yellow Card: five-card majors, 15-17 1NT, strong 2C, weak twos,
        /// 10+ non-game-forcing two-level responses, a non-forcing 1NT over a major, strong jump
        /// shifts, natural 2NT and standard ace-asking Blackwood.  A DISTINCT selectable system,
        /// not an alias for <see cref="TwoOverOneGameForce"/>.
        /// </summary>
        public const string SAYC = "SAYC";

        /// <summary>
        /// Flipped to true by the commit that implements the Precision opening structure.
        /// While it is false, "PrecisionClub" is rejected by <see cref="CanonicalSystem"/> and
        /// is not listed in <see cref="SelectableSystems"/>, so the identifier is never
        /// advertised as selectable before the engine can actually bid it.  A front end that
        /// offered a system the engine rejects would be promising a treatment it cannot keep.
        /// </summary>
        public static readonly bool PrecisionImplemented = true;

        /// <summary>
        /// The same honesty switch for SAYC.  While false, "SAYC" is rejected rather than aliased
        /// onto the standard structure, so the engine never promises agreements it does not bid.
        /// Flipped true by the commit that implements the SAYC response/rebid structure.
        /// </summary>
        public static readonly bool SaycImplemented = true;

        /// <summary>
        /// The identifiers that denote a DISTINCT selectable system this build can bid.
        /// Aliases collapse onto their canonical name (see <see cref="CanonicalSystem"/>).
        /// </summary>
        public static readonly string[] SelectableSystems = BuildSelectableSystems();

        private static string[] BuildSelectableSystems()
        {
            var systems = new List<string> { TwoOverOneGameForce };
            if (PrecisionImplemented) systems.Add(PrecisionClub);
            if (SaycImplemented) systems.Add(SAYC);
            return systems.ToArray();
        }

        /// <summary>
        /// Every accepted system token, including aliases, so a caller can validate against
        /// one array instead of duplicating the list.
        /// </summary>
        public static readonly string[] Systems = BuildSystems();

        private static string[] BuildSystems()
        {
            var systems = new List<string> { TwoOverOneGameForce };
            if (PrecisionImplemented) { systems.Add(PrecisionClub); systems.Add(Precision); }
            if (SaycImplemented) systems.Add(SAYC);
            return systems.ToArray();
        }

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

        /// <summary>
        /// The passed-hand SUB-AGREEMENT: whether the artificial Cappelletti rungs also apply to a
        /// seat that opened with Pass, defending an opponent's 1NT.  It is a SEPARATE partnership
        /// agreement, which is why it is a token of its own and not a default of the variants -
        /// pairs differ, and switching it on silently would redefine 2C/2D for the pairs that never
        /// agreed it.
        ///
        /// It MODIFIES a variant rather than selecting one, so it is legal only alongside exactly
        /// one of <see cref="Cappelletti"/> / <see cref="ModifiedCappelletti"/> and is rejected on
        /// its own by <see cref="ConventionSet.Parse"/>.  It stays OUT of <see cref="Conventions"/>
        /// on purpose: that array is the list of selectable agreements, and consumers enumerate it
        /// to build "may this be offered?" descriptors with their own support value.  A sub-agreement
        /// reported there would be advertised as a standalone convention and would read support
        /// <c>Full</c> - because no gap list is keyed on it - and so be offered by itself.
        /// Publish it from <see cref="CappellettiSubAgreements"/> instead, with
        /// <see cref="RequiresExactlyOneOf"/> and the positions it changes from
        /// <see cref="Cappelletti.SubAgreementPositions"/>.
        /// </summary>
        public const string CappellettiAfterPass = "CappellettiAfterPass";

        /// <summary>
        /// The convention identifiers a caller may send.  Selectable agreements only: no
        /// sub-agreement appears here, so a consumer that enumerates this array cannot offer one as
        /// though it were a convention.
        /// </summary>
        public static readonly string[] Conventions =
        {
            Cappelletti, Hamilton, ModifiedCappelletti
        };

        /// <summary>
        /// Cappelletti sub-agreements: tokens that change the SCOPE of an agreed variant rather than
        /// selecting one.  Parseable in the same comma-separated specification, never selectable on
        /// their own, and never listed in <see cref="Conventions"/>.
        /// </summary>
        public static readonly string[] CappellettiSubAgreements =
        {
            CappellettiAfterPass
        };

        /// <summary>
        /// A sub-agreement token and the identifiers exactly one of which must accompany it.
        /// Enforced by <see cref="ConventionSet.Parse"/> alongside <see cref="IncompatiblePairs"/>,
        /// and published through <see cref="RequiresExactlyOneOf"/> so a front end can show the rule
        /// instead of discovering the 400 at bid time.
        /// </summary>
        public static readonly (string SubAgreement, string[] RequiresExactlyOneOf)[] SubAgreementDependencies =
        {
            // Sending it with BOTH variants is impossible, not merely illegal: the pair below is
            // already rejected by IncompatiblePairs.  What this adds is that the toggle may not
            // stand on its own, because "passed-hand Cappelletti" is meaningless with no
            // Cappelletti rungs to extend.
            (CappellettiAfterPass, new[] { Cappelletti, ModifiedCappelletti }),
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
        /// "SAYC" resolves to its OWN canonical identifier (<see cref="SAYC"/>), never to
        /// TwoOverOneGameForce: the two structures bid different agreements (a non-forcing 1NT
        /// over a major, 10+ non-GF two-level responses, strong jump shifts, standard Blackwood),
        /// and aliasing one onto the other would let a front end offer agreements the engine does
        /// not bid under that name.  While <see cref="SaycImplemented"/> is false the token is
        /// refused rather than aliased.
        /// </summary>
        public static string CanonicalSystem(string systemId)
        {
            if (string.IsNullOrWhiteSpace(systemId)) return null;
            var trimmed = systemId.Trim();
            if (Matches(trimmed, TwoOverOneGameForce)) return TwoOverOneGameForce;
            if (PrecisionImplemented && Matches(trimmed, PrecisionClub)) return PrecisionClub;
            if (PrecisionImplemented && Matches(trimmed, Precision)) return PrecisionClub;
            if (SaycImplemented && Matches(trimmed, SAYC)) return SAYC;
            return null;
        }

        /// <summary>
        /// Collapses an alias onto the canonical convention identifier.  Returns null when
        /// the token is not a known convention.
        ///
        /// A modifier token resolves to itself: it is a recognised token a caller may send, so it
        /// must not be reported as "Unknown convention", and it is not a variant, so it must not
        /// collapse onto one.  <see cref="ConventionSet.Parse"/> is what turns it into a flag on
        /// the variant it was sent with.
        /// </summary>
        public static string CanonicalConvention(string conventionId)
        {
            if (string.IsNullOrWhiteSpace(conventionId)) return null;
            var trimmed = conventionId.Trim();
            if (Matches(trimmed, Hamilton)) return Cappelletti;
            if (Matches(trimmed, Cappelletti)) return Cappelletti;
            if (Matches(trimmed, ModifiedCappelletti)) return ModifiedCappelletti;
            if (Matches(trimmed, CappellettiAfterPass)) return CappellettiAfterPass;
            return null;
        }

        /// <summary>
        /// True for a token that modifies an agreement's scope instead of selecting one.
        /// </summary>
        public static bool IsCappellettiSubAgreement(string canonicalConventionId) =>
            canonicalConventionId != null &&
            CappellettiSubAgreements.Contains(canonicalConventionId, StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// The identifiers exactly one of which must accompany <paramref name="canonicalSubAgreementId"/>,
        /// derived from <see cref="SubAgreementDependencies"/> so this cannot drift from the rule
        /// <see cref="ConventionSet.Parse"/> enforces.  Empty for a token that has no dependency.
        /// </summary>
        public static string[] RequiresExactlyOneOf(string canonicalSubAgreementId) =>
            canonicalSubAgreementId == null
                ? Array.Empty<string>()
                : SubAgreementDependencies
                    .Where(d => Matches(d.SubAgreement, canonicalSubAgreementId))
                    .SelectMany(d => d.RequiresExactlyOneOf)
                    .ToArray();


        /// <summary>
        /// Tokens a caller is known to send that this build deliberately refuses, with the reason.
        /// Published by GET /bidding-options so a front end can grey one out with an explanation
        /// instead of discovering the 400 at bid time.  Every entry here really is refused by
        /// <see cref="CanonicalSystem"/>; BiddingOptionsApiTests posts each one and asserts the
        /// 400, so this list cannot advertise a refusal the engine does not make.
        /// </summary>
        public static readonly (string Token, string Reason)[] RejectedTokens =
        {
            (LCBasic,
             "A legacy PBN BidSystemNS/BidSystemEW tag value only. It is understood when a game is " +
             "parsed from PBN, but it is not a valid bidSystemNS/bidSystemEW request field. Send " +
             "TwoOverOneGameForce."),
        };

        /// <summary>
        /// How much of an agreement this build actually bids.
        ///
        /// DERIVED, NOT DECLARED.  Both this and <see cref="SupportForConvention"/> are computed
        /// from the gap list the implementing class publishes, so <c>support</c> is a function of
        /// what the engine really does: an agreement with no reported gaps is Full, and one that
        /// names any position it does not bid is Partial.  It used to be a constant per kind -
        /// Partial for every convention, Full for every system except Precision - which made it a
        /// label rather than a signal: a consumer could not distinguish a complete convention
        /// from an incomplete one, and closing a gap would not have changed the published value.
        /// A mutation plant proves the derivation can actually fail.
        /// </summary>
        public static BiddingSupport SupportForSystem(string canonicalSystemId) =>
            SupportFromReportedGaps(UnsupportedContinuationsForSystem(canonicalSystemId));

        /// <summary>
        /// Both Cappelletti variants report Partial because <see cref="Cappelletti.ReportedGaps"/>
        /// is non-empty: it names the two positions the pair legitimately never agreed - an
        /// opening that is not 1NT, and the advanced continuations.  The passed hand, the ordinary
        /// interference and the doubled/redoubled 1NT are no longer in that list because the
        /// engine now bids them; whether a variant is a FUNDAMENTAL-complete agreement is a
        /// separate fact, <see cref="Cappelletti.FundamentalsAreComplete"/>, and it is NOT the
        /// same question as this one.  Empty this array and <c>support</c> reports Full by itself.
        /// </summary>
        public static BiddingSupport SupportForConvention(string canonicalConventionId) =>
            SupportFromReportedGaps(UnsupportedContinuationsForConvention(canonicalConventionId));

        private static BiddingSupport SupportFromReportedGaps(string[] reportedGaps) =>
            reportedGaps == null || reportedGaps.Length == 0
                ? BiddingSupport.Full
                : BiddingSupport.Partial;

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
                // The engine's OWN list, not a hand-kept copy of it.
                // PrecisionClub.ReportedGaps is the set of names the fall-through can actually
                // attach to a call, so this descriptor cannot advertise a gap the engine never
                // reports, or hide one it does.  PrecisionRespondTests and BiddingOptionsApiTests
                // both assert the two agree.
                return global::BridgeBidding.PrecisionClub.ReportedGaps.ToArray();
            }
            if (canonicalSystemId == SAYC)
            {
                // Same rule: the engine's OWN list.  Sayc.ReportedGaps is the set of names the
                // SAYC fall-through can attach to a call, so the descriptor cannot drift from it.
                return global::BridgeBidding.Sayc.ReportedGaps.ToArray();
            }
            return Array.Empty<string>();
        }

        /// <summary>
        /// The positions a partially supported CONVENTION does not bid.  Same rule as
        /// <see cref="UnsupportedContinuationsForSystem"/>: a legal call is still produced, but
        /// it is not part of the convention - and it now says so, because the engine stamps the
        /// gap name onto the call (see <c>Cappelletti.GapNameOf</c>).
        /// </summary>
        public static string[] UnsupportedContinuationsForConvention(string canonicalConventionId)
        {
            if (canonicalConventionId == Cappelletti || canonicalConventionId == ModifiedCappelletti)
            {
                // The engine's OWN list, not a hand-kept copy of it.  Cappelletti.ReportedGaps is
                // the set of names the fall-through can actually attach to a call, so this
                // descriptor cannot advertise a gap the engine never reports, or hide one it
                // does.  Shared by both variants because they differ only in which denomination
                // carries which hand type; the trigger scope and the unsupported positions are
                // the same for both.
                return global::BridgeBidding.Cappelletti.ReportedGaps.ToArray();
            }
            return Array.Empty<string>();
        }

        /// <summary>
        /// The engine's per-position fundamentals claim for one convention, COMPUTED in a single
        /// pass over <c>Cappelletti.ReachablePositions</c> and never declared.  This is the member
        /// both service contracts project, so there is exactly one place the claim is made.
        ///
        /// It answers a different question from <see cref="SupportForConvention"/>.  <c>support</c>
        /// is a function of the gap list, and a convention that honestly declares legitimate SCOPE
        /// exclusions can never empty that list; <c>fundamentals.complete</c> says whether every
        /// position the family can actually reach is modelled.  Publishing only <c>support</c>
        /// therefore left a consumer unable to tell "two agreed positions are simply out of scope"
        /// from "the engine cannot bid this at all" - which is why a front end had to fall back on a
        /// pinned fixture.  Both facts are published side by side and neither is derived from the
        /// other.
        ///
        /// Returns null for an identifier the engine publishes no fundamentals claim for, so a
        /// consumer can distinguish "not claimed" from "claimed incomplete".  A system never
        /// produces a claim: <c>support</c> discriminates there on its own.
        /// </summary>
        public static ConventionFundamentals FundamentalsForConvention(string canonicalConventionId)
        {
            if (canonicalConventionId != Cappelletti && canonicalConventionId != ModifiedCappelletti)
            {
                return null;
            }
            var report = global::BridgeBidding.Cappelletti.FundamentalsReport(canonicalConventionId);
            return new ConventionFundamentals(
                report.complete,
                report.modelled,
                report.unmodelled,
                report.scopeExclusions,
                global::BridgeBidding.Cappelletti.ReachablePositions.Length,
                "BridgeBidding.Cappelletti.FundamentalsReport(" + canonicalConventionId + ") over " +
                "BridgeBidding.Cappelletti.ReachablePositions, replayed through EvaluateTrigger");
        }

        /// <summary>
        /// The trigger scope of a convention, as the engine states it: the conditions that make a
        /// call part of the agreement, the auctions that trigger it, and the auctions that do
        /// NOT.  Published so that scope is DEFINED rather than inferred from the absence of a
        /// rule - in particular so that a consumer cannot assume Cappelletti reaches a 1NT
        /// overcall, a 2NT opening or a strong-club opening, none of which this build supports.
        /// Returns null for an identifier that has no scope to publish.
        /// </summary>
        public static ConventionTriggerScope TriggerScopeForConvention(string canonicalConventionId)
        {
            if (canonicalConventionId != Cappelletti && canonicalConventionId != ModifiedCappelletti)
            {
                return null;
            }
            return new ConventionTriggerScope(
                global::BridgeBidding.Cappelletti.TriggerConditions.ToArray(),
                global::BridgeBidding.Cappelletti.TriggersOn.ToArray(),
                global::BridgeBidding.Cappelletti.DoesNotTriggerOn.ToArray(),
                evaluatedBy: "BridgeBidding.Cappelletti.EvaluateTrigger",
                reportedBy: "BridgeBidding.Cappelletti.OutsideTriggerGap / GapNameOf");
        }

        private static bool Matches(string value, string identifier) =>
            string.Equals(value, identifier, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The engine's measured per-position completeness claim for one convention.  Published verbatim
    /// by <c>GET /bidding-options</c> and projected by BridgeMind-Play's
    /// <c>GET /bidding-capabilities</c>, so a consumer never has to hold a second copy of it.
    /// Nothing here is declared: <see cref="Complete"/> is the result of replaying the reachable
    /// position table through the same gate the engine bids through.
    /// </summary>
    public sealed class ConventionFundamentals
    {
        public ConventionFundamentals(
            bool complete, string[] modelled, string[] unmodelled, string[] scopeExclusions,
            int reachablePositionCount, string measuredBy)
        {
            Complete = complete;
            Modelled = modelled;
            Unmodelled = unmodelled;
            ScopeExclusions = scopeExclusions;
            ReachablePositionCount = reachablePositionCount;
            MeasuredBy = measuredBy;
        }

        /// <summary>True only when every reachable position named a modelled position.</summary>
        public bool Complete { get; }

        /// <summary>Position names the replay actually produced, in table order.</summary>
        public string[] Modelled { get; }

        /// <summary>Rows the replay could not name.  Non-empty always forces <see cref="Complete"/> false.</summary>
        public string[] Unmodelled { get; }

        /// <summary>Positions the pair never agreed, which are scope exclusions and NOT gaps.</summary>
        public string[] ScopeExclusions { get; }

        /// <summary>Size of the reachable table the claim was measured over.</summary>
        public int ReachablePositionCount { get; }

        /// <summary>The engine member that computed the claim, so a reader can verify it rather than trust it.</summary>
        public string MeasuredBy { get; }
    }

    /// <summary>
    /// Which auctions a convention is the agreement for, and which it is not.  The engine is the
    /// source of every string here - see <see cref="BiddingIdentifiers.TriggerScopeForConvention"/> -
    /// so a consumer reading this cannot be told a scope the gate does not enforce.
    /// </summary>
    public sealed class ConventionTriggerScope
    {
        public ConventionTriggerScope(
            string[] conditions, string[] triggersOn, string[] doesNotTriggerOn,
            string evaluatedBy, string reportedBy)
        {
            Conditions = conditions;
            TriggersOn = triggersOn;
            DoesNotTriggerOn = doesNotTriggerOn;
            EvaluatedBy = evaluatedBy;
            ReportedBy = reportedBy;
        }

        /// <summary>The gate's conditions, in the order the gate evaluates them.</summary>
        public string[] Conditions { get; }

        /// <summary>Auctions that DO trigger the convention.</summary>
        public string[] TriggersOn { get; }

        /// <summary>Auctions that DO NOT.  Explicit, so scope is never left ambiguous.</summary>
        public string[] DoesNotTriggerOn { get; }

        /// <summary>The engine method that decides applicability for one position.</summary>
        public string EvaluatedBy { get; }

        /// <summary>The engine methods that report a position as outside the agreement.</summary>
        public string ReportedBy { get; }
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
        public static readonly ConventionSet None =
            new ConventionSet(cappelletti: false, modifiedCappelletti: false, cappellettiAfterPass: false);

        public ConventionSet(bool cappelletti, bool modifiedCappelletti, bool cappellettiAfterPass = false)
        {
            if (cappelletti && modifiedCappelletti)
            {
                // Defensive: Parse() already rejects this, but the constructor is public.
                throw new ArgumentException(
                    $"{BiddingIdentifiers.Cappelletti} and {BiddingIdentifiers.ModifiedCappelletti} " +
                    "assign different meanings to the same calls and cannot both be active.");
            }
            if (cappellettiAfterPass && !cappelletti && !modifiedCappelletti)
            {
                // Same defensive rule as Parse(): the toggle extends a variant's scope, and there
                // is nothing to extend when no variant is agreed.
                throw new ArgumentException(
                    $"{BiddingIdentifiers.CappellettiAfterPass} modifies one of " +
                    $"{BiddingIdentifiers.Cappelletti} / {BiddingIdentifiers.ModifiedCappelletti} " +
                    "and cannot be configured on its own.");
            }
            Cappelletti = cappelletti;
            ModifiedCappelletti = modifiedCappelletti;
            CappellettiAfterPass = cappellettiAfterPass;
        }

        /// <summary>Standard Cappelletti / Hamilton over an opponent's 1NT opening.</summary>
        public bool Cappelletti { get; }

        /// <summary>The distinct Modified Cappelletti treatment over an opponent's 1NT opening.</summary>
        public bool ModifiedCappelletti { get; }

        /// <summary>
        /// Whether the artificial rungs also apply to a seat that opened with Pass.  Default
        /// FALSE, so a request that never mentions the token - which is every request a bid-only
        /// client has ever sent - gets the byte-identical answer it got before.
        /// </summary>
        public bool CappellettiAfterPass { get; }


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
        /// A token is not a known convention, two tokens are mutually incompatible, or a
        /// modifier token was sent without exactly one of the agreements it modifies.
        /// </exception>
        public static ConventionSet Parse(string specification)
        {
            if (string.IsNullOrWhiteSpace(specification)) return None;

            var canonical = new List<string>();
            var modifiers = new List<string>();
            foreach (var raw in specification.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var name = BiddingIdentifiers.CanonicalConvention(raw);
                if (name == null)
                {
                    throw new ArgumentException(
                        $"Unknown convention '{raw}'. Supported conventions: " +
                        $"{string.Join(", ", BiddingIdentifiers.Conventions)}" +
                        (BiddingIdentifiers.CappellettiSubAgreements.Length > 0
                            ? $"; scope modifiers: {string.Join(", ", BiddingIdentifiers.CappellettiSubAgreements)}"
                            : string.Empty) + ".");
                }
                var target = BiddingIdentifiers.IsCappellettiSubAgreement(name) ? modifiers : canonical;
                if (!target.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    target.Add(name);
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

            foreach (var dependency in BiddingIdentifiers.SubAgreementDependencies)
            {
                if (!modifiers.Contains(dependency.SubAgreement, StringComparer.OrdinalIgnoreCase)) continue;
                var companions = dependency.RequiresExactlyOneOf
                    .Count(id => canonical.Contains(id, StringComparer.OrdinalIgnoreCase));
                if (companions != 1)
                {
                    throw new ArgumentException(
                        $"Convention '{dependency.SubAgreement}' is not an agreement of its own: it extends " +
                        $"the scope of exactly one of {string.Join(" or ", dependency.RequiresExactlyOneOf)}, " +
                        $"and {companions} of them were configured.");
                }
            }

            return new ConventionSet(
                cappelletti: canonical.Contains(BiddingIdentifiers.Cappelletti, StringComparer.OrdinalIgnoreCase),
                modifiedCappelletti: canonical.Contains(BiddingIdentifiers.ModifiedCappelletti, StringComparer.OrdinalIgnoreCase),
                cappellettiAfterPass: modifiers.Contains(BiddingIdentifiers.CappellettiAfterPass, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>Round-trips through <see cref="Parse"/>.</summary>
        public string ToSpecificationString() =>
            string.Join(",", CanonicalNames());

        public IEnumerable<string> CanonicalNames()
        {
            if (Cappelletti) yield return BiddingIdentifiers.Cappelletti;
            if (ModifiedCappelletti) yield return BiddingIdentifiers.ModifiedCappelletti;
            // Only when set: a false toggle is the absence of an agreement, not an agreement to
            // send, so a pair that never opted in produces the same specification string as before
            // the token existed.
            if (CappellettiAfterPass) yield return BiddingIdentifiers.CappellettiAfterPass;
        }

        public override string ToString() =>
            PlaysCappellettiFamily ? ToSpecificationString() : "(none)";
    }
}

// Mutation-planting harness for the bidding system and convention work.
//
// WHAT IT DOES
//   For each plant below it rewrites a TRACKED SOURCE FILE IN PLACE with a deliberate defect,
//   runs the tests that are supposed to catch that defect, records whether they went red, and
//   then restores the original bytes.
//
// WHY IT EXISTS
//   A green test suite proves nothing on its own: an arm whose expected value is also produced
//   by a sibling rung, a default path, or a redundant second guard will stay green no matter
//   what you break. The only way to know an arm can fail is to make the code wrong and watch.
//   Every plant here has a named test it is expected to redden. A plant that comes back GREEN
//   is a finding about the TEST, not about the code, and must be triaged - either the arm is
//   made falsifiable or it is deleted and the gap reported in prose.
//
// ⚠️ SAFETY - READ BEFORE RUNNING
//   This script deliberately corrupts tracked source files. It MUST NOT be run against a tree
//   with uncommitted work: it refuses to start unless `git status --porcelain` is empty, and it
//   verifies SHA-256 byte-identity after every restore. Do not edit any file listed in PLANTS
//   while it is running. If it is interrupted, run `git checkout -- .` to restore.
//
// USAGE
//   node tools/mutation-plants.mjs            # run every plant
//   node tools/mutation-plants.mjs --keep-log # also write tools/plant-report.txt
//
// Exit code is non-zero if any expected-RED plant came back green, or if any restore failed.

import { readFileSync, writeFileSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { dirname, resolve } from 'node:path';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const KEEP_LOG = process.argv.includes('--keep-log');
const sha = (b) => createHash('sha256').update(b).digest('hex');

// ── Plant table ──────────────────────────────────────────────────────────────
// `find` must occur exactly once in the file (or set `all: true` to replace every occurrence).
// Anchors are matched after normalising CRLF to LF, so they work on files in either ending.
const PLANTS = [
  {
    name: 'Cappelletti / Modified Cappelletti mutual exclusion disabled',
    guards: 'Config_RejectsBothCappellettiVariantsAtOnce',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    find: 'if (canonical.Contains(pair.A, StringComparer.OrdinalIgnoreCase) &&',
    repl: 'if (false && canonical.Contains(pair.A, StringComparer.OrdinalIgnoreCase) &&',
    filter: 'FullyQualifiedName~Config_RejectsBothCappellettiVariants',
  },
  {
    name: 'Cappelletti gate ignores the configured convention flag',
    guards: 'Gate_DoesNotFireWhenTheConventionIsOff, Capability_NoConventionSelectedMeansNothingIsClaimedAndNothingIsCaveated',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    find: 'if (!ps.PairState.Conventions.PlaysCappellettiFamily)\n            {\n                return TriggerEvaluation.Outside("the partnership has not configured a Cappelletti variant");\n            }',
    repl: 'if (false)\n            {\n                return TriggerEvaluation.Outside("the partnership has not configured a Cappelletti variant");\n            }',
    filter: 'FullyQualifiedName~Gate_DoesNotFireWhenTheConventionIsOff|FullyQualifiedName~Capability_NoConventionSelectedMeansNothingIsClaimed|FullyQualifiedName~Interference_NoConventionConfiguredMeansNothingIsClaimed',
  },
  {
    name: 'Cappelletti registered AFTER the natural overcall ladder',
    guards: 'the whole Cappelletti suite (rule order is what displaces the natural meanings)',
    file: 'BridgeBidder/LCStandard/Overcall.cs',
    find: 'choices.AddRules(Cappelletti.InitiateConvention(ps));\n            choices.AddRules(SuitOvercall);',
    repl: 'choices.AddRules(SuitOvercall);\n            choices.AddRules(Cappelletti.InitiateConvention(ps));',
    filter: 'FullyQualifiedName~CappellettiTests',
  },
  {
    name: 'Modified Cappelletti majors bid collapses onto the standard one',
    guards: 'ModifiedVariant_SwapsOnlyTheTwoAmbiguousDenominations',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    find: 'var majorsBid = modified ? Bid._2C : Bid._2D;',
    repl: 'var majorsBid = Bid._2D;',
    filter: 'FullyQualifiedName~ModifiedVariant_|FullyQualifiedName~Document_EncodesTheModifiedTwoClubAsShowingBothMajors|FullyQualifiedName~Document_RoleVersusDenominationMatrix',
  },
  {
    name: 'Modified Cappelletti relay collapses onto the standard one',
    guards: 'ModifiedVariant_RelayIsPassedWithHearts',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    find: 'ps.PairState.Conventions.ModifiedCappelletti ? Bid._2H : Bid._2D;',
    repl: 'Bid._2D;',
    filter: 'FullyQualifiedName~ModifiedVariant_RelayIsPassedWithHearts|FullyQualifiedName~Document_EncodesTheModifiedRelayPassAsShowingHearts',
  },
  {
    name: 'the seat-round condition is removed from the Cappelletti gate',
    guards: 'Gate_DoesNotFireForAPassedHand and the PassedHand_* scope arms',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // Removing it makes a passed hand an unpassed trigger position, which is the byte-identical
    // regression the default exists to prevent.
    find: '                if (ps.RoleRound == 1)\n                {\n                    return TriggerEvaluation.Fire(DirectSeat(ps)',
    repl: '                if (true)\n                {\n                    return TriggerEvaluation.Fire(DirectSeat(ps)',
    filter: 'FullyQualifiedName~Gate_DoesNotFireForAPassedHand|FullyQualifiedName~PassedHand_AgreementOff|FullyQualifiedName~Redouble_|FullyQualifiedName~DoubledOneNotrump_',
  },
  {
    name: 'bid-suit registration floor lowered 2 -> 0 (artificial reads as natural)',
    guards: 'Interpretation_* arms in both suites',
    file: 'BridgeBidder/PairState.cs',
    find: 'int minRequired = (call is Bid bid && bid.Suit == suit) ? 2 : 4;',
    repl: 'int minRequired = (call is Bid bid && bid.Suit == suit) ? 0 : 4;',
    all: true,
    filter: 'FullyQualifiedName~Interpretation_',
  },
  {
    name: 'Precision strong club floor lowered 16 -> 12',
    guards: 'Opening_StrengthBoundaryBetweenLimitedAndStrongIsSixteen',
    file: 'BridgeBidder/Precision/PrecisionOpen.cs',
    find: 'StrongClubRange = (16, 40);',
    repl: 'StrongClubRange = (12, 40);',
    filter: 'FullyQualifiedName~Opening_StrengthBoundary|FullyQualifiedName~Opening_DiffersFromStandard',
  },
  {
    name: 'Precision 1NT rung removed from the limited openings',
    guards: 'Opening_NotrumpTakesPrecedenceOverOneDiamondOnABalancedHand',
    file: 'BridgeBidder/Precision/PrecisionOpen.cs',
    find: 'Shows(Bid._1NT, HighCardPoints(Notrump), Balanced, NoFiveCardMajor, OppsStopped),',
    repl: '// planted: 1NT rung removed',
    filter: 'FullyQualifiedName~Opening_NotrumpTakesPrecedenceOverOneDiamond',
  },
  {
    name: 'positive 16+ notrump band made unreachable',
    guards: 'Interference_AStrongBalancedHandReachesTheTopNotrumpBand',
    file: 'BridgeBidder/Precision/StrongClub.cs',
    // The band is declared once as a tuple and used by both Response and InterferenceResponse,
    // so replacing it in both is the honest mutation of "the 16+ band is gone".
    find: '(Bid._3NT, PositiveNotrump3)',
    repl: '(Bid._3NT, (100, 120))',
    all: true,
    filter: 'FullyQualifiedName~Interference_AStrongBalancedHandReachesTheTopNotrumpBand',
  },
  {
    name: 'positive notrump responses lose their continuation factory',
    guards: 'Rebid_AfterAGameLevelPositivePassesRatherThanBumping (asserts the factory is attached)',
    file: 'BridgeBidder/Precision/StrongClub.cs',
    // This is the defect commit aa23c73 fixed: without the factory the opener's rebid after a
    // 2NT or 3NT positive silently falls through to the generic competitive ladder, so the
    // code path stops being a Precision agreement at all.
    find: 'features.Add(Properties(bid, PositiveFollowUp, forcingToGame: true,\n                                        convention: UserText.PrecisionPositive,\n                                        alert: UserText.PrecisionPositiveNotrumpAlert));',
    repl: '// planted: continuation factory removed from the notrump positives',
    all: true,
    filter: 'FullyQualifiedName~Rebid_AfterAGameLevelPositivePassesRatherThanBumping',
  },
  {
    name: 'competing rung added at game level after a positive response',
    guards: 'Rebid_AfterAGameLevelPositivePassesRatherThanBumping',
    file: 'BridgeBidder/Precision/StrongClub.cs',
    find: '                features.Add(Shows(Bid._3NT));\n            }',
    repl: '                features.Add(Shows(Bid._3NT));\n            }\n            features.Add(Shows(Bid._4C));',
    filter: 'FullyQualifiedName~Rebid_AfterAGameLevelPositivePassesRatherThanBumping',
  },
  {
    name: '1C explanation promises a slam ask that is not implemented',
    guards: 'Explanation_StrongClubAlertStatesThatItPromisesNoClubs and Explanation_NoAnnotationPromisesSlamExplorationThatIsNotImplemented',
    file: 'BridgeBidder/LCStandard/UserText.cs',
    find: '"Precision: artificial, 16+ HCP, forcing one round; promises no clubs";',
    repl: '"Precision: artificial, 16+ HCP, forcing one round; slam ask";',
    filter: 'FullyQualifiedName~Explanation_StrongClubAlert|FullyQualifiedName~Explanation_NoAnnotationPromisesSlam',
  },
  {
    name: 'PrecisionClub identifier resolves to the standard system',
    guards: 'System_ResolvesToThePrecisionBiddingSystemForOnePartnershipOnly',
    file: 'BridgeBidder/BiddingState.cs',
    find: 'case BiddingIdentifiers.PrecisionClub:\n                    return new PrecisionClub();',
    repl: 'case BiddingIdentifiers.PrecisionClub:\n                    return new LCStandard();',
    filter: 'FullyQualifiedName~System_ResolvesToThePrecision|FullyQualifiedName~PrecisionIsSelectableAsABiddingSystem',
  },
  {
    name: 'SAYC silently accepted as an alias for the standard system',
    guards: 'Config_SystemRegistryRejectsSystemsThisBuildCannotBid, the API Unsupported-bidding-system case, and the published rejected-token list',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    find: 'if (Matches(trimmed, TwoOverOneGameForce)) return TwoOverOneGameForce;',
    repl: 'if (Matches(trimmed, TwoOverOneGameForce) || Matches(trimmed, "SAYC")) return TwoOverOneGameForce;',
    filter: 'FullyQualifiedName~Config_SystemRegistryRejects|FullyQualifiedName~InvalidInput_ReturnsBadRequest|FullyQualifiedName~EveryRejectedTokenIsActuallyRejectedAsBadRequest',
  },
  // ── GET /bidding-options: the descriptor must not be able to drift from the engine ──────
  // These four plant the two failures the endpoint exists to prevent: advertising an identifier
  // the engine refuses (a promise it cannot keep) and hiding a gap the engine really has.
  {
    name: 'Precision Club advertised as fully supported',
    guards: 'PrecisionIsAdvertisedAsPartialWithItsGapsNamed and Capability_SupportIsAFunctionOfTheReportedGaps',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    // `support` is DERIVED from the gap list the engine reports, so this plant breaks the
    // derivation rather than a hard-coded value: with it, an agreement that names eleven
    // positions it does not bid is still published as complete.
    find: '            reportedGaps == null || reportedGaps.Length == 0\n                ? BiddingSupport.Full\n                : BiddingSupport.Partial;',
    repl: '            reportedGaps == null\n                ? BiddingSupport.Full\n                : BiddingSupport.Full;',
    filter: 'FullyQualifiedName~PrecisionIsAdvertisedAsPartialWithItsGapsNamed|FullyQualifiedName~Capability_SupportIsAFunctionOfTheReportedGaps',
  },
  {
    name: 'descriptor publishes a system alias the engine rejects',
    guards: 'EveryAdvertisedSystemIdentifierAndAliasIsAcceptedBySuggestBid',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    find: 'if (canonicalSystemId == PrecisionClub) return new[] { Precision };',
    repl: 'if (canonicalSystemId == PrecisionClub) return new[] { "PrecisionClubbing" };',
    filter: 'FullyQualifiedName~EveryAdvertisedSystemIdentifierAndAliasIsAcceptedBySuggestBid',
  },
  {
    name: 'convention incompatibility published asymmetrically',
    guards: 'CappellettiVariantsAdvertiseMutualIncompatibilityAndTheHamiltonAlias',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    find: '.Where(p => Matches(p.A, canonicalConventionId))',
    repl: '.Where(p => false && Matches(p.A, canonicalConventionId))',
    filter: 'FullyQualifiedName~CappellettiVariantsAdvertiseMutualIncompatibilityAndTheHamiltonAlias',
  },
  {
    name: 'descriptor publishes SAYC as a selectable system',
    guards: 'SaycIsAdvertisedAsRejectedAndIsNeverSelectable and EveryAdvertisedSystemIdentifierAndAliasIsAcceptedBySuggestBid',
    file: 'BridgeMindBidding.Api/Models.cs',
    find: 'BiddingIdentifiers.SelectableSystems\n            .Select(id => new SystemDescriptor(',
    repl: 'BiddingIdentifiers.SelectableSystems.Concat(new[] { "SAYC" })\n            .Select(id => new SystemDescriptor(',
    filter: 'FullyQualifiedName~SaycIsAdvertisedAsRejectedAndIsNeverSelectable|FullyQualifiedName~EveryAdvertisedSystemIdentifierAndAliasIsAcceptedBySuggestBid',
  },

  // ── Precision responses to the limited openings, and the opener's rebid after them ──────
  // These are the arms for the half of Precision that used to fall through to the generic
  // competitive ladder.  Each one breaks a DIFFERENT decision: the wiring, the two named gaps,
  // the strength thresholds, the fit requirement, and the guarantee that a force is answered.
  {
    name: 'Precision limited openings lose their response structure',
    guards: 'Response_OverOneDiamond and the rest of the response tables',
    file: 'BridgeBidder/Precision/PrecisionOpen.cs',
    find: 'PartnerBids(PrecisionRespond.Response),',
    // UnsupportedContinuation has an optional second parameter, so it is not convertible to
    // PositionCallsFactory as a bare method group - the defect has to be spelled as a cast
    // lambda or the plant breaks the build instead of reddening a guard.  Found by running it:
    // the first attempt reported BUILD-BROKE, which the harness correctly refuses to count as a
    // clean red.
    repl: 'PartnerBids((PositionCallsFactory)(p => StrongClub.UnsupportedContinuation(p))),',
    all: true,
    filter: 'FullyQualifiedName~Response_OverOneDiamond|FullyQualifiedName~Response_OverALimitedMajor',
  },
  {
    name: 'interference over a limited opening silently uses the uncontested rungs',
    guards: 'Gap_UnsupportedPositionsAreReportedByNameNotSilentlyAnswered',
    file: 'BridgeBidder/Precision/PrecisionRespond.cs',
    find: 'if (Interfered(ps)) return StrongClub.UnsupportedContinuation(ps, GapInterference);',
    repl: '// planted: interference guard removed',
    filter: 'FullyQualifiedName~Gap_UnsupportedPositionsAreReportedByName',
  },
  {
    name: 'the narrow 1NT opening is answered by a structure it does not have',
    guards: 'Gap_UnsupportedPositionsAreReportedByNameNotSilentlyAnswered',
    file: 'BridgeBidder/Precision/PrecisionRespond.cs',
    find: 'if (opening.Strain == Strain.NoTrump)',
    repl: 'if (false)',
    filter: 'FullyQualifiedName~Gap_UnsupportedPositionsAreReportedByName',
  },
  {
    name: 'the game-forcing diamond raise loses its game force',
    guards: 'Rebid_AForcingResponseIsNeverPassed',
    file: 'BridgeBidder/Precision/PrecisionRespond.cs',
    find: 'Properties(Bid._3D, PrecisionRebid.AfterForcingResponse, forcingToGame: true,',
    repl: 'Properties(Bid._3D, PrecisionRebid.AfterForcingResponse,',
    filter: 'FullyQualifiedName~Rebid_AForcingResponseIsNeverPassed',
  },
  {
    name: 'Precision invitations use the standard 13-15 threshold instead of 11-12',
    guards: 'Response_OverALimitedMajor',
    file: 'BridgeBidder/Precision/PrecisionRespond.cs',
    find: 'internal static readonly (int Min, int Max) Invite = (11, 12);',
    repl: 'internal static readonly (int Min, int Max) Invite = (13, 15);',
    filter: 'FullyQualifiedName~Response_OverALimitedMajor|FullyQualifiedName~Response_RaiseBandsAreContiguous',
  },
  {
    name: 'the 3NT response to the Precision 2C re-acquires a shape requirement',
    guards: 'Response_OverTheLimitedTwoLevelOpenings',
    file: 'BridgeBidder/Precision/PrecisionRespond.cs',
    find: 'Shows(Bid._3NT, OppsStopped, HighCardPoints(ClubNotrumpGame)),',
    repl: 'Shows(Bid._3NT, NoFiveCardSuit, OppsStopped, HighCardPoints(ClubNotrumpGame)),',
    filter: 'FullyQualifiedName~Response_OverTheLimitedTwoLevelOpenings',
  },
  {
    name: 'a weak two re-describes its suit on six cards instead of seven',
    guards: 'Rebid_AWeakOpenerAnswersAForcingBidBelowItsOwnPreempt',
    file: 'BridgeBidder/Precision/PrecisionRebid.cs',
    find: 'var required = maximum == WeakMaximum ? 7 : 6;',
    repl: 'var required = 6;',
    filter: 'FullyQualifiedName~Rebid_AWeakOpenerAnswersAForcingBidBelowItsOwnPreempt',
  },
  {
    name: 'a minimum raises partner\'s minor on three small cards',
    guards: 'Rebid_AfterAForcingResponse (three small cards is not a minor-suit raise)',
    file: 'BridgeBidder/Precision/PrecisionRebid.cs',
    find: 'var fit = agreed.IsMajor() ? 8 : 9;',
    repl: 'var fit = 8;',
    filter: 'FullyQualifiedName~Rebid_AfterAForcingResponse',
  },
  {
    name: 'the unconditional notrump rung is removed, so a force can be passed',
    guards: 'Rebid_AForcingResponseIsNeverPassed and Rebid_AfterAForcingResponse',
    file: 'BridgeBidder/Precision/PrecisionRebid.cs',
    find: 'features.Add(Shows(notrump, Balanced, OppsStopped));\n                features.Add(Shows(notrump));',
    repl: 'features.Add(Shows(notrump, Balanced, OppsStopped));',
    filter: 'FullyQualifiedName~Rebid_AForcingResponseIsNeverPassed|FullyQualifiedName~Rebid_AfterAForcingResponse',
  },
  {
    name: 'a maximum no longer accepts partner\'s invitation',
    guards: 'Rebid_AfterANonForcingResponse and Rebid_AcceptingAnInvitationIsAMaximumDecisionNotAMinimumOne',
    file: 'BridgeBidder/Precision/PrecisionRebid.cs',
    find: 'if (partnerBid.Level >= 3)',
    repl: 'if (false)',
    filter: 'FullyQualifiedName~Rebid_AfterANonForcingResponse|FullyQualifiedName~Rebid_AcceptingAnInvitation',
  },
  {
    name: 'the gap annotation is dropped, so a fall-through looks like an agreement',
    guards: 'Gap_UnsupportedPositionsAreReportedByNameNotSilentlyAnswered',
    file: 'BridgeBidder/Precision/StrongClub.cs',
    find: 'var name = gapName ?? UserText.PrecisionUnsupported;\n            features.Add(Convention($"{UserText.PrecisionUnsupported}: {name}"));',
    repl: '// planted: the gap is no longer named on the call',
    filter: 'FullyQualifiedName~Gap_UnsupportedPositionsAreReportedByName',
  },
  {
    name: 'the published Precision gap list is decoupled from the engine',
    guards: 'Gap_EveryPublishedGapNameIsActuallyProducedBySomePosition and PrecisionGapsPublishedAreExactlyTheGapsTheEngineReports',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    find: 'return global::BridgeBidding.PrecisionClub.ReportedGaps.ToArray();',
    repl: 'return new[] { global::BridgeBidding.PrecisionClub.GapSlamAfterStrongClub };',
    filter: 'FullyQualifiedName~Gap_EveryPublishedGapName|FullyQualifiedName~PrecisionGapsPublishedAreExactlyTheGapsTheEngineReports',
  },

  // ── Cappelletti: partner-suit identification and the relay force ────────────────────────
  {
    name: 'the advancer passing the both-majors bid promises the wrong denomination',
    guards: 'Advance_PassingTheBothMajorsBidPublishesTheDenominationActuallyBid and AdvanceAfterBothMajorsBid',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    find: 'var denomination = majors.Suit.Value;',
    repl: 'var denomination = Suit.Hearts;',
    filter: 'FullyQualifiedName~Advance_PassingTheBothMajorsBidPublishes|FullyQualifiedName~AdvanceAfterBothMajorsBid',
  },
  {
    name: 'the Cappelletti relay is no longer declared forcing',
    guards: 'Advance_RelayIsDeclaredForcingForOneRoundUnderBothVariants',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    find: 'features.Add(Properties(ask, NameOneSuitedSuit, forcing1Round: true,',
    repl: 'features.Add(Properties(ask, NameOneSuitedSuit,',
    filter: 'FullyQualifiedName~Advance_RelayIsDeclaredForcingForOneRoundUnderBothVariants',
  },

  // ── Precision: responder's second call after the 1C negative ────────────────────────────
  {
    name: 'the negative rebid loses its continuation factory',
    guards: 'NegativeRebid_RespondersSecondCall and NegativeRebid_TheSecondCallIsAPrecisionAgreement',
    file: 'BridgeBidder/Precision/StrongClub.cs',
    find: 'AfterNegativeRebid, convention: UserText.PrecisionStrongClubRebid)',
    repl: 'convention: UserText.PrecisionStrongClubRebid)',
    all: true,
    filter: 'FullyQualifiedName~NegativeRebid_',
  },
  {
    name: 'the negative rebid raises on a bust as well as on the top of the negative',
    guards: 'NegativeRebid_TheRaiseIsATopOfNegativeDecisionNotAnInvitation',
    file: 'BridgeBidder/Precision/StrongClub.cs',
    find: 'HighCardPoints(TopOfNegative)',
    repl: 'HighCardPoints(Negative)',
    filter: 'FullyQualifiedName~NegativeRebid_',
  },
  {
    name: 'the minor raise after the negative demands a nine-card fit',
    guards: 'NegativeRebid_RespondersSecondCall (the 2C and 2D raise rows)',
    file: 'BridgeBidder/Precision/StrongClub.cs',
    find: 'var fit = 8;',
    repl: 'var fit = opened.IsMajor() ? 8 : 9;',
    filter: 'FullyQualifiedName~NegativeRebid_',
  },
  {
    name: 'interference over opener\'s negative rebid is answered as if uncontested',
    guards: 'NegativeRebid_InterferenceOverTheRebidIsANamedGap',
    file: 'BridgeBidder/Precision/StrongClub.cs',
    find: 'if (InterferedOverPartnersLastCall(ps))',
    repl: 'if (false)',
    filter: 'FullyQualifiedName~NegativeRebid_InterferenceOverTheRebidIsANamedGap',
  },

  // ── The authoritative Cappelletti definitions export ─────────────────────────────────────
  // A generated document has a failure mode a hand-written one does not: it can stop reading
  // the engine and start repeating itself.  These plants break the DERIVATION, one step at a
  // time, and each is guarded by an arm that re-measures the engine independently of the
  // document - so a plant that reddens proves the arm compares the two rather than trusting one.
  {
    name: 'definitions export: the penalty double is dropped from the family',
    guards: 'Document_EveryFamilyCallIsDescribedForBothVariants',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    find: '        ("Double", Call.Double),\n',
    repl: '',
    filter: 'FullyQualifiedName~Document_EveryFamilyCallIsDescribedForBothVariants',
  },
  {
    name: 'definitions export: naturalness is asserted natural instead of computed',
    guards: 'Document_EncodesTheModifiedTwoDiamondIsArtificialWithNoSuitShown and Document_EncodesTheStandardTwoDiamondAsArtificialShowingBothMajors',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    // This is the exact misreading the export exists to prevent: a Modified 2D described as a
    // natural diamond overcall.  If the arm cannot see this plant, it is reading the document
    // back to itself instead of comparing it with the engine.
    find: 'if (!promisesBidSuit) return "artificial";',
    repl: 'if (!promisesBidSuit) return "natural";',
    filter: 'FullyQualifiedName~Document_EncodesTheModifiedTwoDiamondIsArtificial|FullyQualifiedName~Document_EncodesTheStandardTwoDiamondAsArtificial',
  },
  {
    name: 'definitions export: TrimShape bounds are read as suit promises',
    guards: 'Document_EncodesTheStandardTwoDiamondAsArtificialShowingBothMajors and Document_EncodesTheModifiedTwoClubAsShowingBothMajors',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    // ShowHand() publishes two kinds of entry: a promise (5+ hearts) and a bound derived by
    // HandSummary.TrimShape() (at most 3 clubs).  Conflating them makes every call look like it
    // shows every suit, which is the difference between an artificial bid and a natural one.
    find: 'internal const int PromisedLengthFloor = 3;',
    repl: 'internal const int PromisedLengthFloor = 0;',
    filter: 'FullyQualifiedName~Document_EncodesTheStandardTwoDiamondAsArtificial|FullyQualifiedName~Document_EncodesTheModifiedTwoClubAsShowingBothMajors',
  },
  {
    name: 'definitions export: the Modified relay pass stops being recognised as showing hearts',
    guards: 'Document_EncodesTheModifiedRelayPassAsShowingHearts',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    find: 'var passShowsHearts = byHand.Any(b => b.HandType == "oneLongSuit:hearts" && b.Call == "Pass");',
    repl: 'var passShowsHearts = false;',
    filter: 'FullyQualifiedName~Document_EncodesTheModifiedRelayPassAsShowingHearts',
  },
  {
    name: 'definitions export: every call collapses onto one role',
    guards: 'Document_EncodesTheModifiedTwoDiamondIsArtificialWithNoSuitShown and Document_EncodesTheStandardTwoDiamondAsArtificialShowingBothMajors',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    find: 'if (roles.Count == 1) return roles[0];',
    repl: 'if (roles.Count == 1) return RoleUnassigned;',
    filter: 'FullyQualifiedName~Document_EncodesTheModifiedTwoDiamondIsArtificial|FullyQualifiedName~Document_EncodesTheStandardTwoDiamondAsArtificial',
  },
  {
    name: 'definitions export: Greek copy claims to be engine-sourced',
    guards: 'Document_ExplanationsCarryBothLanguagesWithHonestProvenance',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    // The engine carries no Greek at all.  A document that says otherwise would let a front end
    // present un-reviewed copy as if the engine had produced it.
    find: 'json.WriteBoolean("engineSourced", false);',
    repl: 'json.WriteBoolean("engineSourced", true);',
    all: true,
    filter: 'FullyQualifiedName~Document_ExplanationsCarryBothLanguagesWithHonestProvenance',
  },
  {
    name: 'definitions export: Greek keyed by denomination instead of by measured role',
    guards: 'Document_ExplanationsCarryBothLanguagesWithHonestProvenance',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    find: 'json.WriteString("keyedByRole", role);',
    repl: 'json.WriteString("keyedByRole", call);',
    filter: 'FullyQualifiedName~Document_ExplanationsCarryBothLanguagesWithHonestProvenance',
  },
  {
    name: 'definitions export: the registry gap list is emptied instead of copied verbatim',
    guards: 'Document_RegistryValuesAreVerbatimFromTheEngine',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    find: 'foreach (var gap in BiddingIdentifiers.UnsupportedContinuationsForConvention(id)) json.WriteStringValue(gap);',
    repl: 'foreach (var gap in Array.Empty<string>()) json.WriteStringValue(gap);',
    filter: 'FullyQualifiedName~Document_RegistryValuesAreVerbatimFromTheEngine',
  },
  {
    name: 'definitions export: the Precision gap list is truncated',
    guards: 'Document_PrecisionReportedGapsAreVerbatimFromTheEngine',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    find: 'foreach (var gap in PrecisionClub.ReportedGaps) json.WriteStringValue(gap);',
    repl: 'foreach (var gap in PrecisionClub.ReportedGaps.Take(3)) json.WriteStringValue(gap);',
    filter: 'FullyQualifiedName~Document_PrecisionReportedGapsAreVerbatimFromTheEngine',
  },
  {
    name: 'definitions export: the variant discriminator becomes optional',
    guards: 'Document_VariantDiscriminatorForbidsApplyingSemanticsWithoutIt',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    find: 'json.WriteBoolean("requiredBeforeApplyingSemantics", true);',
    repl: 'json.WriteBoolean("requiredBeforeApplyingSemantics", false);',
    filter: 'FullyQualifiedName~Document_VariantDiscriminatorForbidsApplyingSemanticsWithoutIt',
  },
  {
    name: 'definitions export: the mutual-exclusion pair is not published',
    guards: 'Document_MutualExclusionNamesTheIncompatiblePair',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    find: 'foreach (var pair in BiddingIdentifiers.IncompatiblePairs)',
    repl: 'foreach (var pair in BiddingIdentifiers.IncompatiblePairs.Take(0))',
    filter: 'FullyQualifiedName~Document_MutualExclusionNamesTheIncompatiblePair',
  },
  {
    name: 'definitions export: every probed position is reported as a trigger',
    guards: 'Document_TriggerProbesRecordBothFiringAndNonFiringPositions',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    // The export has to be self-describing about where the convention does NOT fire.  A probe
    // that answers true everywhere would advertise a passed hand as a Cappelletti position.
    find: '                    evaluation.Applies, evaluation.Reason, evaluation.Gap, evaluation.Position));',
    repl: '                    true, evaluation.Reason, evaluation.Gap, evaluation.Position));',
    filter: 'FullyQualifiedName~Document_TriggerProbesRecordBothFiringAndNonFiringPositions',
  },
  {
    name: 'definitions export: auctions are sent to the engine with readable names it cannot parse',
    guards: 'Document_EveryOvercallCarriesResponsesAndTheRelayAndMinorAskAreNamed',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    // Call.Parse accepts only "X" for a double and throws on "Double".  Dropping the token
    // boundary makes the advancer-after-double auction unparseable, so the whole continuation
    // set for the penalty double disappears.
    find: 'displayName == "Double" ? "X" : displayName == "Redouble" ? "XX" : displayName;',
    repl: 'displayName;',
    filter: 'FullyQualifiedName~Document_EveryOvercallCarriesResponsesAndTheRelayAndMinorAskAreNamed',
  },
  {
    name: 'definitions export: the document identifier changes, so the golden copy no longer matches',
    guards: 'Export_RegeneratedFromTheEngine_MatchesTheCheckedInGoldenCopy and Export_IsValidJsonAndCarriesTheSchemaVersion',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    // Proves the byte pin can actually fail: a generator that emits something different from
    // the checked-in golden copy must redden, otherwise the pin is decorative.
    find: 'json.WriteString("document", "bridgemind.cappelletti-definitions");',
    repl: 'json.WriteString("document", "bridgemind.cappelletti-definitions-DRIFTED");',
    filter: 'FullyQualifiedName~Export_RegeneratedFromTheEngine|FullyQualifiedName~Export_IsValidJsonAndCarriesTheSchemaVersion',
  },

  // ── Cappelletti trigger scope, and the three fundamental positions outside it ────────────────
  // The property under test is HONESTY, not the bid: a partnership that configured the convention
  // must be able to tell from the call whether it received the agreement or a fall-through.  Each
  // plant below breaks one step of that reporting chain, and each is guarded by an arm that reads
  // the gap back off the call the engine actually produced.
  {
    name: 'the doubled-1NT routing reads the neighbours last call instead of the contract Risk',
    guards: 'Redouble_*, DoubledOneNotrump_* and Capability_ARedoubledOneNotrumpIsTheDefensiveAgreementNotAGap',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // This is the inert guard the fundamentals work replaced.  Only our own side may double the
    // opponents' contract, so RHO can never be the doubler at this point in the auction: restoring
    // it makes the redoubled 1NT fall out of the defensive branch and be answered as if undoubled.
    find: '            var doubled = contract.Bid != null && contract.Bid.Equals(Bid._1NT) &&\n                          contract.Risk != Risk.Undoubled;',
    repl: '            var doubled = contract.Bid != null && contract.Bid.Equals(Bid._1NT) &&\n                          ps.RightHandOpponent.Doubled;',
    filter: 'FullyQualifiedName~Redouble_|FullyQualifiedName~DoubledOneNotrump_|FullyQualifiedName~Capability_ARedoubledOneNotrump',
  },
  {
    name: 'a passed hand without the agreement is reported as a gap again instead of a modelled answer',
    guards: 'PassedHand_AgreementOffIsModelledAndAnnotatedAsASeparateAgreement and the agreement-off arms',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // The position is a SEPARATE agreement. Turning it back into a NearMiss re-inflates the gap
    // list, re-raises wire caveats for an answer the pair did agree, and makes StampedGaps a lie.
    find: '                    : TriggerEvaluation.Outside(\n                        "a passed hand: the CappellettiAfterPass agreement is off, so the natural overcall ladder governs",\n                        PositionPassedHandAgreementOff);',
    repl: '                    : TriggerEvaluation.NearMiss(GapAdvancedContinuations);',
    filter: 'FullyQualifiedName~PassedHand_AgreementOff|FullyQualifiedName~Gaps_NoGapIsStamped|FullyQualifiedName~Capability_APassedHandWithoutTheAgreement|FullyQualifiedName~Scope_EveryPublishedGapIsClassified',
  },
  {
    name: 'the published stamped-gap list is hand-kept rather than describing the stamping path',
    guards: 'Scope_EveryPublishedGapIsClassifiedExactlyOnce and Gaps_NoGapIsStampedOnAnyCallAnywhere',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // StampedGaps is the set GapNameOf can return. Advertising one the engine never applies is the
    // exact drift the split between the three gap classifications exists to catch.
    find: '        public static readonly string[] StampedGaps = Array.Empty<string>();',
    repl: '        public static readonly string[] StampedGaps = ReportedGaps;',
    filter: 'FullyQualifiedName~Gaps_NoGapIsStamped|FullyQualifiedName~Scope_EveryPublishedGapIsClassified|FullyQualifiedName~Document_SupportIsPublishedAsDerivedFromTheEngineGapList',
  },
  {
    name: 'the fundamentals completeness fact is declared instead of computed',
    guards: 'Fundamentals_CompleteIsComputedFromTheModelledSetNotDeclared and Document_FundamentalsArePublishedAndComputedNotDeclared',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // This is the architectural defect the capability contract must not reintroduce: a literal that
    // stays true when a position stops being modelled.
    find: '            return (complete, produced.ToArray(), unmodelled.ToArray(), ReportedGaps.ToArray());',
    repl: '            return (true, produced.ToArray(), unmodelled.ToArray(), ReportedGaps.ToArray());',
    filter: 'FullyQualifiedName~Fundamentals_CompleteIsComputed|FullyQualifiedName~Fundamentals_CompletenessRespondsToAnUnmodelledPosition|FullyQualifiedName~Fundamentals_ModelledPositionsAreDistinctAndEveryOneIsProducedByTheTable|FullyQualifiedName~Document_FundamentalsArePublishedAndComputedNotDeclared',
  },
  {
    name: 'the reachability table is emptied, so completeness is proved over nothing',
    guards: 'Fundamentals_CompleteIsComputedFromTheModelledSetNotDeclared, Document_FundamentalsArePublishedAndComputedNotDeclared',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // A complete flag derived from an empty table is vacuous. This plant turns the table into one
    // row; every coverage assertion must then notice that the modelled set is no longer reached.
    find: '            ("1NT", "1NT", 2, "KQJ98.AQ987.5.43", ""),\n',
    repl: '',
    filter: 'FullyQualifiedName~Fundamentals_|FullyQualifiedName~Document_Fundamentals|FullyQualifiedName~Gaps_NoGapIsStamped',
  },
  {
    name: 'the modified variant reuses the standard table auctions instead of its own',
    guards: 'Fundamentals_ModelledPositionsAreDistinctAndEveryOneIsProducedByTheTable, Document_FundamentalsArePublishedAndComputedNotDeclared',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // The two variants swap the one-suited and both-majors denominations. Measuring the modified
    // variant with the standard auctions would make its fundamentals claim copied, not measured.
    find: '            variantId == BiddingIdentifiers.ModifiedCappelletti ? row.Modified : row.Auction;',
    repl: '            row.Auction;',
    filter: 'FullyQualifiedName~Fundamentals_|FullyQualifiedName~Document_Fundamentals',
  },
  {
    name: 'every non-1NT opening is treated as a near miss, so every overcall gets a Cappelletti caveat',
    guards: 'Scope_ANonOneNotrumpOpeningIsReportedAsOutsideTheAgreement, Scope_AOneNotrumpOvercallByAnOpponentIsNotATrigger and Capability_ANonCappellettiAuctionRaisesNoConventionCaveat',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // Crying wolf is the failure this guards.  A trigger-scope statement must stay a REASON, not a
    // stamp: promoting it means a Cappelletti caveat on every suit overcall in the game, which is
    // noise that hides the passed-hand and redoubled-1NT caveats that actually matter.
    find: '                return TriggerEvaluation.Outside(GapNonOneNotrumpOpening);',
    repl: '                return TriggerEvaluation.NearMiss(GapNonOneNotrumpOpening);',
    filter: 'FullyQualifiedName~Scope_ANonOneNotrumpOpening|FullyQualifiedName~Scope_AOneNotrumpOvercallByAnOpponent|FullyQualifiedName~Capability_ANonCappellettiAuctionRaisesNoConventionCaveat|FullyQualifiedName~Document_TriggerProbesCarryTheEnginesReasonAndNearMissGap',
  },
  {
    name: 'the trigger ignores whether the 1NT has been doubled or redoubled',
    guards: 'DoubledOneNotrump_TheRungsNeverReFireOverADoubledContract, Redouble_* and DoubledOneNotrump_* in both suites',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // The Risk condition is what keeps the artificial rungs off a doubled 1NT.  Dropping it makes
    // the trigger fire on 1NT-X and 1NT-X-XX auctions, which is the over-claim the fundamentals
    // work must not introduce while it is removing the under-claim.
    find: '            if (oneNotrumpLive && ps.IsOpponentsContract && contract.Risk == Risk.Undoubled)',
    repl: '            if (oneNotrumpLive && ps.IsOpponentsContract && contract.Risk == Risk.Doubled)',
    filter: 'FullyQualifiedName~DoubledOneNotrump_|FullyQualifiedName~Redouble_|FullyQualifiedName~Capability_ARedoubledOneNotrump',
  },
  {
    name: 'a redoubled 1NT is answered by the interference ladder instead of the defensive agreement',
    guards: 'Redouble_AdvancerRunsOutNaturallyOrPlaysIt, Redouble_NotrumpOverTheirRedoubleIsBothMinorsRunout, Capability_ARedoubledOneNotrumpIsTheDefensiveAgreementNotAGap',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // The two contested agreements are different: over their redouble the rungs are OFF and a new
    // suit is a natural run-out; over interference on one of our calls the rungs stay on.  Routing
    // both to the ladder publishes an interference meaning on a redoubled 1NT.
    find: '            return oneNotrumpItselfContested ? AdvanceOverTheirRedouble(ps) : InterferenceLadder(ps);',
    repl: '            return InterferenceLadder(ps);',
    filter: 'FullyQualifiedName~Redouble_|FullyQualifiedName~Interference_|FullyQualifiedName~Capability_ARedoubledOneNotrump|FullyQualifiedName~Document_FundamentalsPositionsAreActuallyBidByTheEngine',
  },
  {
    name: 'the contested guard is removed from every Cappelletti advance and rebid',
    guards: 'the whole Interference_* group, Gaps_TheCorrectionAfterPartnerPasses and Document_FundamentalsPositionsAreActuallyBidByTheEngine',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // Eight positions: the five advances and the three overcaller rebids.  Without the guard the
    // uncontested descriptive rungs answer a contested auction as if nothing had happened - which
    // is the silent substitution the fundamentals work exists to remove.
    find: '            if (!Uncontested(ps)) return ContestedPosition(ps);\n',
    repl: '',
    all: true,
    filter: 'FullyQualifiedName~Interference_|FullyQualifiedName~Gaps_TheCorrectionAfterPartnerPasses|FullyQualifiedName~Document_TriggerProbesRecordBothFiringAndNonFiringPositions',
  },
  {
    name: "the interference double reads the opponents' suit from LastShownSuit instead of the contract",
    guards: 'Interference_DoubleIsTakeoutOfTheUnbidSuits, Interference_CueBidOfTheirSuitIsTheAskTheyAgreedUncontested',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // PairState.LastShownSuit also moves when a notrump bid publishes its longest suit, so a cue-bid
    // derived from it lands in the wrong denomination - or in none.  The contract is the only record
    // of which suit the opponents actually named.
    find: '            if (contract.Bid is Bid bid && bid.Suit is Suit suit && ps.IsOpponentsContract)\n            {\n                return suit;\n            }\n            return null;',
    repl: '            return ps.OppsPairState.LastShownSuit;',
    filter: 'FullyQualifiedName~Interference_CueBid|FullyQualifiedName~Interference_DoubleIsTakeout|FullyQualifiedName~Interference_CueBidAboveTheThreeLevel',
  },
  {
    name: 'the cue-bid ask is offered at any level, including a four-level slam move',
    guards: 'Interference_CueBidAboveTheThreeLevelIsNotOfferedAsAnAsk',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // Slam exploration stays a published exclusion. A four-level cue-bid is not a relay, so offering
    // it as one would bid an agreement the pair never made while the gap list says it is excluded.
    find: '            if (cue.Level > 3) return null;',
    repl: '            // planted: the level cap on the cue-bid ask removed',
    filter: 'FullyQualifiedName~Interference_CueBidAboveTheThreeLevel',
  },
  {
    name: "the overcaller's contested answer is capped like a natural overcall, so a force cannot be answered",
    guards: 'Interference_OvercallersRebidOverTheirInterferenceResolvesTheAsk',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // Over the overcaller these suit rungs ANSWER partner's ask, so they must not carry the 0-10
    // competitive cap: a 13-count would have no way to name its suit and the force would be passed.
    find: '                    ? Shows(bid, Shape(suit, minLength, 13))\n                    : Shows(bid, Shape(suit, 5, 13)));',
    repl: '                    ? Shows(bid, Shape(suit, minLength, 13), Points(NonForcingSuitRange))\n                    : Shows(bid, Shape(suit, 5, 13)));',
    filter: 'FullyQualifiedName~Interference_OvercallersRebid',
  },
  {
    name: 'the system dispatcher stops annotating the passed-hand agreement-off note',
    guards: 'PassedHand_AgreementOffIsModelledAndAnnotatedAsASeparateAgreement, PassedHand_PrecisionPairGetsTheSameToggleAndNoGap, Capability_APassedHandWithoutTheAgreement',
    file: 'BridgeBidder/LCStandard/LCStandard.cs',
    // This position never reaches InitiateConvention, so the dispatcher is the only thing that can
    // tell the pair which agreement governed the natural call they were just handed.
    find: '            Cappelletti.MarkOutsideTriggerScope(calls, ps);\n            return calls;',
    repl: '            return calls;',
    filter: 'FullyQualifiedName~PassedHand_AgreementOffIsModelledAndAnnotated|FullyQualifiedName~PassedHand_PrecisionPairGetsTheSameToggle|FullyQualifiedName~Capability_APassedHandWithoutTheAgreement',
  },
  {
    name: 'a Precision pair loses the Cappelletti passed-hand and fundamentals routing',
    guards: 'PassedHand_PrecisionPairGetsTheSameToggleAndNoGap',
    file: 'BridgeBidder/Precision/PrecisionClub.cs',
    find: '            Cappelletti.MarkOutsideTriggerScope(calls, ps);\n            return calls;',
    repl: '            return calls;',
    filter: 'FullyQualifiedName~PassedHand_PrecisionPairGetsTheSameToggle',
  },
  {
    name: 'the passed hand is routed to the overcall ladder whatever the agreement says',
    guards: 'PassedHand_AgreementOffAnswersExactlyAsIfNoConventionWereConfigured, Config_AbsentToggleLeavesEveryExistingAnswerUnchanged',
    file: 'BridgeBidder/LCStandard/LCStandard.cs',
    // The dispatcher half of default-false. Ignoring the gate here sends EVERY passed overcaller -
    // including a pair that never selected the sub-agreement - onto the ladder where the artificial
    // 2-level rungs are registered first, so an existing request stops being byte-identical.
    find: '                     (ps.RoleRound == 1 || Cappelletti.AppliesAt(ps)))',
    repl: '                     (ps.RoleRound == 1 || true))',
    filter: 'FullyQualifiedName~PassedHand_AgreementOff|FullyQualifiedName~Config_AbsentToggleLeavesEveryExistingAnswerUnchanged|FullyQualifiedName~Capability_APassedHandWithoutTheAgreement',
  },
  {
    name: 'the passed-hand routing ignores the agreement, so the sub-agreement has no effect',
    guards: 'PassedHand_AgreementOnAppliesTheRungsOfItsOwnVariant, Capability_APassedHandWithTheAgreementIsApplicableAndSupported',
    file: 'BridgeBidder/LCStandard/LCStandard.cs',
    // The other direction of the same condition: drop the second half and the agreed
    // sub-agreement stops reaching the convention ladder at all.
    find: '                     (ps.RoleRound == 1 || Cappelletti.AppliesAt(ps)))',
    repl: '                     ps.RoleRound == 1)',
    filter: 'FullyQualifiedName~PassedHand_AgreementOn|FullyQualifiedName~Capability_APassedHandWithTheAgreement|FullyQualifiedName~Document_PublishesTheAfterPassSubAgreement',
  },
  {
    name: 'the parsed sub-agreement token never reaches the convention set',
    guards: 'Config_CappellettiAfterPassIsParseableAlongsideExactlyOneVariant, Config_DefaultLeavesTheSpecificationByteIdentical',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    // The token has to arrive on the set: if Parse drops it, every agreement-on position silently
    // reverts to the default and the published sub-agreement is a decoration.
    find: '                cappellettiAfterPass: modifiers.Contains(BiddingIdentifiers.CappellettiAfterPass, StringComparer.OrdinalIgnoreCase));',
    repl: '                cappellettiAfterPass: false);',
    filter: 'FullyQualifiedName~Config_CappellettiAfterPassIsParseable|FullyQualifiedName~PassedHand_AgreementOn|FullyQualifiedName~Capability_APassedHandWithTheAgreement',
  },
  {
    name: 'the ConventionSet constructor stops refusing the sub-agreement on its own',
    guards: 'Config_CappellettiAfterPassAloneIsRejected',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    // Two independent guards refuse the lone token. This is the one a caller who builds a set
    // directly depends on; the Parse rule is a separate line of defence.
    find: '            if (cappellettiAfterPass && !cappelletti && !modifiedCappelletti)',
    repl: '            if (false)',
    filter: 'FullyQualifiedName~Config_CappellettiAfterPassAloneIsRejected|FullyQualifiedName~Document_PublishesTheAfterPassSubAgreement',
  },
  {
    name: 'the passed hand is offered the penalty double instead of the takeout',
    guards: 'PassedHand_AgreementOnDoubleIsTakeoutAndNeverAValuesDouble, PassedHand_AgreementOnAppliesTheRungsOfItsOwnVariant',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // The one principled difference for a passed hand. Inverting the branch gives a hand that has
    // already denied opening values a values double, which is the lie the agreement exists to avoid.
    find: '            if (ps.IsPassedHand)\n            {\n                // The pass already denied opening values',
    repl: '            if (false)\n            {\n                // The pass already denied opening values',
    filter: 'FullyQualifiedName~PassedHand_AgreementOnDoubleIsTakeout|FullyQualifiedName~PassedHand_AgreementOnAppliesTheRungs',
  },
  {
    name: 'the CappellettiAfterPass toggle does not reach the gate',
    guards: 'PassedHand_AgreementOnAppliesTheRungsOfItsOwnVariant, Config_CappellettiAfterPassIsParseableAlongsideExactlyOneVariant',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    find: '                return ps.PairState.Conventions.CappellettiAfterPass\n                    ? TriggerEvaluation.Fire(PositionPassedHand)',
    repl: '                return ps.PairState.Conventions.ModifiedCappelletti && false\n                    ? TriggerEvaluation.Fire(PositionPassedHand)',
    filter: 'FullyQualifiedName~PassedHand_AgreementOn|FullyQualifiedName~Config_CappellettiAfterPass|FullyQualifiedName~Capability_APassedHandWithTheAgreement',
  },
  {
    name: 'the sub-agreement dependency rule rejects the variants instead of the lone token',
    guards: 'Config_CappellettiAfterPassIsParseableAlongsideExactlyOneVariant, Config_DefaultLeavesTheSpecificationByteIdentical',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    // The lone-token refusal is doubly guarded (Parse and the constructor), so deleting either one
    // alone is unobservable; inverting the rule is visible, and the constructor has its own plant.
    find: '                if (companions != 1)',
    repl: '                if (companions >= 1)',
    filter: 'FullyQualifiedName~Config_CappellettiAfterPassIsParseable|FullyQualifiedName~Config_DefaultLeavesTheSpecificationByteIdentical|FullyQualifiedName~Document_PublishesTheAfterPassSubAgreement',
  },
  {
    name: 'the gap reader is decoupled from the stamp the engine writes',
    guards: 'Gaps_GapNameOfIsNullForACallInsideTheAgreement, Gaps_NoGapIsStampedOnAnyCallAnywhere',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // Both directions fail at once: a call inside the agreement starts matching, and the stamped
    // notes stop matching, because the reader is looking for the wrong prefix.
    find: '                if (!annotation.Text.StartsWith(UserText.CappellettiUnsupported, StringComparison.Ordinal)) continue;',
    repl: '                if (!annotation.Text.StartsWith(UserText.Cappelletti, StringComparison.Ordinal)) continue;',
    filter: 'FullyQualifiedName~Gaps_GapNameOfIsNullForACallInsideTheAgreement|FullyQualifiedName~Gaps_NoGapIsStampedOnAnyCallAnywhere|FullyQualifiedName~PassedHand_AgreementOffIsModelledAndAnnotated',
  },
  {
    name: 'the published Cappelletti gap list is decoupled from the engine',
    guards: 'Scope_TheRegistryPublishesTheEngineGapListVerbatim and BiddingOptions_SupportIsDerivedFromTheEnginesGapLists',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    find: '                return global::BridgeBidding.Cappelletti.ReportedGaps.ToArray();',
    repl: '                return new[] { global::BridgeBidding.Cappelletti.GapAdvancedContinuations };',
    filter: 'FullyQualifiedName~Scope_TheRegistryPublishesTheEngineGapListVerbatim|FullyQualifiedName~Capability_TheSystemAndConventionGapListsComeFromTheEngine|FullyQualifiedName~BiddingOptions_SupportIsDerivedFromTheEnginesGapLists|FullyQualifiedName~Capability_SupportIsAFunctionOfTheReportedGaps',
  },
  {
    name: 'convention support goes back to being a constant',
    guards: 'Capability_SupportIsAFunctionOfTheReportedGaps',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    // The architectural defect this work replaced.  Caught by the arm that requires an identifier
    // with no reported gaps to come back Full - a constant cannot satisfy both ends of the scale.
    find: '        public static BiddingSupport SupportForConvention(string canonicalConventionId) =>\n            SupportFromReportedGaps(UnsupportedContinuationsForConvention(canonicalConventionId));',
    repl: '        public static BiddingSupport SupportForConvention(string canonicalConventionId) =>\n            BiddingSupport.Partial;',
    filter: 'FullyQualifiedName~Capability_SupportIsAFunctionOfTheReportedGaps',
  },

  // ── The explain opt-in on POST /suggest-bid ─────────────────────────────────────────────────
  {
    name: 'the explain opt-in is ignored and every response is expanded',
    guards: 'the Legacy_* byte-identity arms',
    file: 'BridgeMindBidding.Api/Program.cs',
    find: '        if (!payload.ExplainRequested)',
    repl: '        if (false)',
    filter: 'FullyQualifiedName~Legacy_',
  },
  {
    name: 'a non-boolean explain is coerced instead of refused',
    guards: 'Explain_NonBooleanValueIsRejectedAs400AndNamesTheField',
    file: 'BridgeMindBidding.Api/Models.cs',
    find: '        Explain is { } e && e.ValueKind is not (JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null);',
    repl: '        false;',
    filter: 'FullyQualifiedName~Explain_NonBooleanValueIsRejectedAs400AndNamesTheField',
  },
  {
    name: 'any present explain value counts as an opt-in, including false and null',
    guards: 'Legacy_OmittedFalseAndNullAllProduceTheIdenticalBody',
    file: 'BridgeMindBidding.Api/Models.cs',
    find: '    public bool ExplainRequested => Explain is { ValueKind: JsonValueKind.True };',
    repl: '    public bool ExplainRequested => Explain != null;',
    filter: 'FullyQualifiedName~Legacy_OmittedFalseAndNullAllProduceTheIdenticalBody|FullyQualifiedName~Legacy_BodyIsIdenticalToTheLibraryAnswer',
  },
  {
    name: 'the expanded response renames a documented field',
    guards: 'Explain_ResponseCarriesExactlyThePublishedClosedFieldSet and the Capability_* arms that read it',
    file: 'BridgeMindBidding.Api/Models.cs',
    find: '    [property: JsonPropertyName("outsideSelectedConvention")] bool OutsideSelectedConvention,',
    repl: '    [property: JsonPropertyName("outsideAgreement")] bool OutsideSelectedConvention,',
    filter: 'FullyQualifiedName~Explain_ResponseCarriesExactlyThePublishedClosedFieldSet|FullyQualifiedName~Explain_ThePublishedFieldSetMatchesTheResponseInBothDirections|FullyQualifiedName~Capability_',
  },
  {
    name: 'the field set published by GET /bidding-options drifts from the response records',
    guards: 'BiddingOptions_ExplainOptInIsPublishedWithItsWholeContract and Explain_ThePublishedFieldSetMatchesTheResponseInBothDirections',
    file: 'BridgeMindBidding.Api/Models.cs',
    find: '                ResponseShape: BidExplanation.ClosedFieldSet,',
    repl: '                ResponseShape: BidExplanation.RootFields,',
    filter: 'FullyQualifiedName~BiddingOptions_ExplainOptInIsPublishedWithItsWholeContract|FullyQualifiedName~Explain_ThePublishedFieldSetMatchesTheResponseInBothDirections',
  },
  {
    name: 'artificial versus natural is asserted instead of computed from the published shape',
    guards: 'Explain_IdentifiesAnArtificialBidAndNamesNoSuitForIt and the both-majors and natural-overcall arms',
    file: 'BridgeMindBidding.Api/SuggestBidExplanation.cs',
    find: '        var artificial = hasAlert || hasMeaningConvention ||\n                         (callType == "suitBid" && !promisesBidSuit);',
    repl: '        var artificial = callType == "double";',
    filter: 'FullyQualifiedName~Explain_Identifies',
  },
  {
    name: 'the explain path reads TrimShape bounds as suit promises',
    guards: 'Explain_IdentifiesTheStandardBothMajorsBidAndNamesBothMajors',
    file: 'BridgeMindBidding.Api/SuggestBidExplanation.cs',
    // Same conflation the definitions export has its own plant for, on the wire side.  With the
    // floor at zero the trim bounds a balanced or two-suited hand publishes ("at most 3 clubs")
    // read as promises, so the both-majors bid is described as showing four suits and no longer
    // as artificial.  The ambiguous Modified 2D is NOT reddened by this plant and cannot be:
    // ShowHand() publishes no shape entry at all for it, so there is no bound to misread - which is
    // exactly why that call needs the floor to be right in the other direction.
    find: '            if (shape.Value.Min >= CappellettiDefinitions.PromisedLengthFloor)',
    repl: '            if (shape.Value.Min >= 0)',
    filter: 'FullyQualifiedName~Explain_Identifies',
  },
  {
    name: 'the per-auction supported flag stops reading the gate, so any selected convention claims support',
    guards: 'Capability_ANonCappellettiAuctionRaisesNoConventionCaveat, Capability_NoConventionSelectedMeansNothingIsClaimedAndNothingIsCaveated',
    file: 'BridgeMindBidding.Api/SuggestBidExplanation.cs',
    find: '            Supported: evaluation.Applies && gap == null,',
    repl: '            Supported: true,',
    filter: 'FullyQualifiedName~Capability_ANonCappellettiAuctionRaisesNoConventionCaveat|FullyQualifiedName~Capability_NoConventionSelectedMeansNothingIsClaimed|FullyQualifiedName~Capability_InsideTheTriggerScope',
  },
  {
    name: 'the agreement-off note is suppressed, so a natural passed-hand call looks unexplained',
    guards: 'PassedHand_AgreementOffIsModelledAndAnnotatedAsASeparateAgreement, Capability_APassedHandWithoutTheAgreementIsModelledAndSaysSoWithoutACaveat',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    // The position is modelled, but the pair is still entitled to be told WHICH agreement answered
    // it. Removing the note leaves a natural-looking overcall with no statement against it.
    find: '            if (PositionOf(ps) == PositionPassedHandAgreementOff)',
    repl: '            if (false && PositionOf(ps) == PositionPassedHandAgreementOff)',
    filter: 'FullyQualifiedName~PassedHand_AgreementOffIsModelledAndAnnotated|FullyQualifiedName~PassedHand_PrecisionPairGetsTheSameToggle|FullyQualifiedName~Capability_APassedHandWithoutTheAgreement',
  },

  // ── The definitions export: scope and probe evidence ────────────────────────────────────────
  {
    name: 'definitions export: the trigger conditions become a hand-written list',
    guards: 'Document_TriggerScopeIsVerbatimFromTheEngine and the byte pin',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    // The exact failure the export exists to prevent: a document describing a gate the engine does
    // not enforce.  The stale hand-written list this replaces named ps.RoleRound == 1 and
    // !ps.RightHandOpponent.Doubled, neither of which is the condition the gate reads now.
    find: '        foreach (var condition in Cappelletti.TriggerConditions) json.WriteStringValue(condition);',
    repl: '        foreach (var condition in new[] { "ps.RoleRound == 1", "!ps.RightHandOpponent.Doubled" }) json.WriteStringValue(condition);',
    filter: 'FullyQualifiedName~Document_TriggerScopeIsVerbatimFromTheEngine|FullyQualifiedName~Export_RegeneratedFromTheEngine',
  },
  {
    name: 'definitions export: the probed positions stop recording the near-miss gap',
    guards: 'Document_TriggerProbesCarryTheEnginesReasonAndNearMissGap and the byte pin',
    file: 'BridgeMindBidding.Api/CappellettiDefinitions.cs',
    find: '                    evaluation.Applies, evaluation.Reason, evaluation.Gap, evaluation.Position));',
    repl: '                    evaluation.Applies, evaluation.Reason, null, null));',
    filter: 'FullyQualifiedName~Document_TriggerProbesCarryTheEnginesReasonAndNearMissGap|FullyQualifiedName~Export_RegeneratedFromTheEngine',
  },
];

// ── Refuse to run against a dirty tree ───────────────────────────────────────
// Tracked files only (-uno): every plant target is tracked, and an untracked new file is not
// something this script can overwrite or `git checkout -- .` would destroy.  A modified tracked
// file is exactly the case that must block the run.
//
// Placed here, below the plant table and above the anchor check, so that --check-only can be
// run against an uncommitted target file: validating a new plant's anchor is a read-only
// operation and must not be blocked by the guard that exists to protect the in-place rewrites.
const status = spawnSync('git', ['status', '--porcelain', '-uno'], { cwd: ROOT, encoding: 'utf8' });
if (status.status !== 0) {
  console.error('could not run git status; aborting');
  process.exit(2);
}
if (!process.argv.includes('--check-only') && status.stdout.trim().length > 0) {
  console.error('REFUSING TO RUN: the working tree has uncommitted changes and this script');
  console.error('rewrites tracked sources in place. Commit or stash first.');
  console.error(status.stdout);
  process.exit(2);
}

// ── Anchor check only (--check-only) ─────────────────────────────────────────
// Reports whether every plant's `find` string resolves in its target file, WITHOUT touching
// anything and without running a single test.  Placed after the dirty-tree guard but before the
// run loop, so a plant can be validated against an uncommitted target file: adding a plant is
// exactly the moment an anchor is most likely to be wrong, and a wrong anchor only shows up as
// ANCHOR-PROBLEM after a full test run has already been paid for.
if (process.argv.includes('--check-only')) {
  let problems = 0;
  for (const plant of PLANTS) {
    const raw = readFileSync(resolve(ROOT, plant.file), 'utf8').replace(/\r\n/g, '\n');
    const n = raw.split(plant.find).length - 1;
    const ok = plant.all ? n >= 1 : n === 1;
    if (!ok) problems++;
    console.log(`${ok ? 'ok  ' : 'BAD '} ${String(n).padStart(2)}x  ${plant.file}  ${plant.name}`);
  }
  console.log(problems === 0
    ? `all ${PLANTS.length} plant anchors resolve`
    : `${problems} of ${PLANTS.length} plant anchors DO NOT resolve`);
  process.exit(problems === 0 ? 0 : 1);
}

// ── Run ──────────────────────────────────────────────────────────────────────
const results = [];
for (const plant of PLANTS) {
  const path = resolve(ROOT, plant.file);
  const original = readFileSync(path);
  const before = sha(original);
  const raw = original.toString('utf8');
  const hadCRLF = raw.includes('\r\n');
  const normalised = raw.replace(/\r\n/g, '\n');
  const occurrences = normalised.split(plant.find).length - 1;

  if (occurrences === 0 || (occurrences > 1 && !plant.all)) {
    // Reported, never thrown past: a stale anchor is a finding about the harness, and losing
    // the other plants' results would hide it.  Every field the reporter reads is present.
    results.push({ ...plant, verdict: `ANCHOR-PROBLEM (found ${occurrences}x)`, ok: false,
                   restored: true, before: before.slice(0, 16), after: before.slice(0, 16),
                   failedNames: [], summary: [] });
    continue;
  }

  const mutated = plant.all
    ? normalised.split(plant.find).join(plant.repl)
    : normalised.replace(plant.find, plant.repl);
  writeFileSync(path, hadCRLF ? mutated.replace(/\n/g, '\r\n') : mutated, 'utf8');

  let red = false, buildBroke = false, failedNames = [], summary = [];
  try {
    const run = spawnSync('dotnet', ['test', 'Bridgit.sln', '--nologo', '--filter', plant.filter],
      { cwd: ROOT, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024, timeout: 600000 });
    const out = `${run.stdout || ''}\n${run.stderr || ''}`;
    failedNames = [...out.matchAll(/^ {2}Failed (.+?) \[/gm)].map((m) => m[1].trim());
    buildBroke = /error CS\d+/.test(out);
    red = failedNames.length > 0 || /^Failed!/m.test(out);
    summary = out.match(/^(Passed!|Failed!)\s+-\s+Failed:\s+\d+,\s+Passed:\s+\d+.*$/gm) || [];
  } finally {
    writeFileSync(path, original);
  }
  const after = sha(readFileSync(path));

  results.push({
    ...plant,
    verdict: buildBroke ? 'BUILD-BROKE (not a clean red)' : red ? 'RED - guard works' : 'GREEN - INERT ARM',
    ok: red && !buildBroke && before === after,
    restored: before === after, before: before.slice(0, 16), after: after.slice(0, 16),
    failedNames, summary,
  });
}

// ── Report ───────────────────────────────────────────────────────────────────
const lines = [];
lines.push(`Mutation planting: ${results.length} deliberate defects, tree was clean before and after.`);
for (const r of results) {
  lines.push('');
  lines.push(`### ${r.name}`);
  lines.push(`  file     : ${r.file}`);
  lines.push(`  guards   : ${r.guards}`);
  lines.push(`  filter   : ${r.filter}`);
  lines.push(`  verdict  : ${r.verdict}`);
  lines.push(`  reddened : ${r.failedNames.length} -> ${r.failedNames.slice(0, 5).join(' | ') || '(none)'}`);
  if (r.summary.length) lines.push(`  summary  : ${r.summary.join(' ;; ')}`);
  lines.push(`  restored : ${r.restored} (${r.before} -> ${r.after})`);
}
const bad = results.filter((r) => !r.ok);
lines.push('');
lines.push(`=== ${results.length - bad.length}/${results.length} plants reddened their guard and restored byte-identically ===`);
for (const r of bad) lines.push(`  !! ${r.name}: ${r.verdict}${r.restored ? '' : ' AND FAILED TO RESTORE'}`);

const report = lines.join('\n');
console.log(report);
if (KEEP_LOG) writeFileSync(resolve(ROOT, 'tools/plant-report.txt'), report, 'utf8');
process.exit(bad.length === 0 ? 0 : 1);

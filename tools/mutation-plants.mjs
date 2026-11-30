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

// ── Refuse to run against a dirty tree ───────────────────────────────────────
// Tracked files only (-uno): every plant target is tracked, and an untracked new file is not
// something this script can overwrite or `git checkout -- .` would destroy.  A modified tracked
// file is exactly the case that must block the run.
const status = spawnSync('git', ['status', '--porcelain', '-uno'], { cwd: ROOT, encoding: 'utf8' });
if (status.status !== 0) {
  console.error('could not run git status; aborting');
  process.exit(2);
}
if (status.stdout.trim().length > 0) {
  console.error('REFUSING TO RUN: the working tree has uncommitted changes and this script');
  console.error('rewrites tracked sources in place. Commit or stash first.');
  console.error(status.stdout);
  process.exit(2);
}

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
    guards: 'Gate_DoesNotFireWhenTheConventionIsOff',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    find: 'if (!conventions.PlaysCappellettiFamily) return false;',
    repl: 'if (false) return false;',
    filter: 'FullyQualifiedName~Gate_DoesNotFireWhenTheConventionIsOff',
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
    filter: 'FullyQualifiedName~ModifiedVariant_',
  },
  {
    name: 'Modified Cappelletti relay collapses onto the standard one',
    guards: 'ModifiedVariant_RelayIsPassedWithHearts',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    find: 'ps.PairState.Conventions.ModifiedCappelletti ? Bid._2H : Bid._2D;',
    repl: 'Bid._2D;',
    filter: 'FullyQualifiedName~ModifiedVariant_RelayIsPassedWithHearts',
  },
  {
    name: 'RoleRound guard removed from the Cappelletti gate (passed hand)',
    guards: 'Gate_DoesNotFireForAPassedHand',
    file: 'BridgeBidder/Conventions/Cappelletti.cs',
    find: 'if (ps.Role != PositionRole.Overcaller || ps.RoleRound != 1) return false;',
    repl: 'if (ps.Role != PositionRole.Overcaller && false) return false;',
    filter: 'FullyQualifiedName~Gate_DoesNotFireForAPassedHand',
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
    guards: 'PrecisionIsAdvertisedAsPartialWithItsGapsNamed',
    file: 'BridgeBidder/BiddingConfiguration.cs',
    find: 'canonicalSystemId == PrecisionClub ? BiddingSupport.Partial : BiddingSupport.Full;',
    repl: 'canonicalSystemId == PrecisionClub ? BiddingSupport.Full : BiddingSupport.Full;',
    filter: 'FullyQualifiedName~PrecisionIsAdvertisedAsPartialWithItsGapsNamed',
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
];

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

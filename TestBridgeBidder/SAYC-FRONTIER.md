# SAYC corpus frontier — classified gap register

Status date: 2026-12-20. Companion to the frontier comment in `BiddingTests.cs`.
This file is the expansion frontier for the SAYC system (`BridgeBidder/Sayc/*`). It is a
**register of named gaps, not a licence to force tests**: every position below is a real
call-level assertion the current Sayc v1 model does not yet reproduce. Do NOT flip an
unrelated condition to make one line pass (a prior `Cappelletti.cs` Risk hack was reverted
for exactly that). Model a position only when its SAYC agreement is clear, and keep 2/1 and
Precision byte-identical.

## How to reproduce

- Corpus: `TestBridgeBidder/SAYC/*.pbn`, loaded by `PBNTest.LoadTests("SAYC")` and asserted
  call-by-call in `BiddingTests.SAYCTests` (kept commented in the green baseline; one
  uncomment away). Only seats whose hand is known generate an assertion.
- Probe (dumps every failing position with deal + auction + expected + actual):
  `C:\Users\denis\AppData\Local\Temp\opencode\probe` → `dotnet run`. It mirrors
  `PBN.ImportTests` and tolerates a file that fails to parse.
- Baseline guard: `dotnet test --filter "FullyQualifiedName!~BiddingTests.SAYCTests"`
  must stay green. (A bare `!~SAYCTests` also sweeps `SaycTests` case-insensitively — use
  the qualified form.)

## Current numbers (after the 2026-12-20 fixture fix + D/E modelling)

- SAYC corpus: **901 call-level assertions, 857 match, 44 gaps.** All 44 are genuine bidding
  positions; there are **0 file-load failures**.
- Non-SAYC baseline: **1303 green** = the original 1296 (1187 TestBridgeBidder + 109 Api.Tests,
  incl. TwoOverOne + Precision) **+ 7 new SAYC pins** in `SaycTests.cs`. Shared `LCStandard/*`
  is byte-identical (2/1 + Precision unchanged).

## Modelled 2026-12-20 (SAYC-scoped, groups D + E — 8 positions)

- **Group E** (`dd0fbdf`): a limit raise of a major (3M, 11-12 dummy, 4+ trumps) takes priority
  over a 10+ two-level new suit (no Jacoby 2NT/Bergen to show the fit later); minor raises count
  dummy points. Fixed BB1 B26/B30, BB2 B16, BB3 B24.
- **Group D** (`9e0de0a`): over 1♦ the response priority is 4-card major first → diamond raise →
  notrump → residual forcing 2♣. Fixed BB1 B13/B18/B31 and B27.
- **Review-caught regression fixed** (`d7f7f81`): the residual 2♣ (no 4-card major) was stealing
  strong jump shifts over 1♦; `StrongJumpShift` now declared before it. Pinned.
- **7 pins** (`d8d4928` + `d7f7f81`) guard these agreements in `SaycTests.cs`.
- Verified: baseline 1303/0, probe 857/44, **0 corpus regressions** vs the 849-pass pre-modelling
  baseline. Mutation plants re-run pending (see constraints).

## Fixture fix applied 2026-12-20 (authoring, not engine)

Three files omitted the `[Dealer]` tag, so `Game.ParseDeal` (overrideDealer=false) defaulted
the dealer to N and rejected the `W:`/`E:` deal prefix, failing the whole file to load:
`Overcalls.pbn`, `Defensive Opening Leads.pbn`, `Defensive Play.pbn`. A `[Dealer]` matching
each `[Deal]` prefix was inserted immediately before it (57 tags total; content otherwise
byte-identical). This turned 3 file-load failures into real assertions (+25 passes, 3 new
position gaps). Of these three files, only `Overcalls.pbn` remains in the corpus; the two
card-play files were removed (owner approved; see the corpus-hygiene finding below).

**Corpus-hygiene finding: REMOVED 2026-12-20 (owner approved).** `Defensive Opening Leads.pbn`
and `Defensive Play.pbn` are **card-play** fixtures (leads / second- / third-hand play), not
bidding. Most of their games have no `[Auction]` and generate nothing; the few incidental
auctions are play-practice, and one is not a meaningful bidding expectation at all
(`Defensive Opening Leads B0 W bid2` expects **4D on a 1-HCP hand**). These two files were
removed from the bidding corpus (owner approved). `Overcalls.pbn` IS genuine bidding material and stays.
`Defensive Discards.pbn` is also a play file but is inert (no auctions, loads cleanly).

## The 44 remaining gaps, grouped

Notation: `file B# seat bidN: auction → expected (actual)`. "BB1/2/3" = Bridge Basics 1/2/3.
Groups **D and E are modelled** (see above); they are listed here for reference. The remaining
44 are **document-only under the current constraints**: they route through the **shared**
`LCStandard` ladder (2/1 + Precision must stay byte-identical), are genuine style/judgment
calls (never force), are Gerber fixture agreements (A), or are complex slam judgments (B).

### A. Gerber over 1NT — 10 — DOCUMENT-ONLY, do not force
Standard SAYC plays **4NT quantitative** over 1NT, not Gerber. These fixtures carry a
Gerber (4♣) agreement that is not standard SAYC; they are fixture-specific partnerships.
Record as gaps; do not add Gerber to SAYC to satisfy them.
- BB3 B13 S bid1: `1NT Pass` → 4C (6NT); N bid2: `1NT Pass 4C Pass` → 4S (Pass); S bid2: `…4S Pass` → 6NT (4NT)
- BB3 B16 S bid1: `Pass 1NT Pass` → 4C (Pass); N bid2: `…4C Pass` → 4S (Pass); S bid2: `…4S Pass` → 6D (4NT)
- BB3 B27 N bid1: `1NT Pass` → 4C (4NT); S bid2: `…4C Pass` → 4D (Pass); N bid2: `…4D Pass` → 4NT (5C); S bid3: `…4NT Pass` → Pass (5C)

### B. Slam / Blackwood continuation nuance — 2
- BB3 B12 W bid3: `2C Pass 2H Pass 2S Pass 3S Pass` → 4S (4NT) — strong hand, 3S invite: bid game, not premature Blackwood.
- BB3 B30 W bid3: `1D Pass 1S Pass 3S Pass 4NT Pass 5H Pass` → 5NT (6S) — 5NT grand-slam-force / pick-a-slam over the 5H response.

### C. Weak-hand / passed-hand discipline — 3
- BB1 B11 S bid1: ``(dealer S) → Pass (2S) — 6-card spade suit, ~5 HCP: pass, not a weak two.
- BB1 B16 E bid1: `Pass 1C` → Pass (1D) — weak hand, do not compete.
- BB1 B32 E bid1: `Pass 1C` → Pass (1D) — weak hand, do not compete.

### D. Responses to a 1♦ opening — MODELLED 3/3 (commit 9e0de0a)
- BB1 B13 S bid1: `1D Pass` → 1H (2C)
- BB1 B18 W bid1: `1D Pass` → 1H (2C)
- BB1 B31 N bid1: `1D Pass` → 2NT (2C)

### E. Jump / limit / preemptive raises of partner — MODELLED 5/6; 1 remaining (BB2 B22)
- BB1 B26 W bid1: `1S Pass` → 3S (2C) — MODELLED (dd0fbdf)
- BB1 B27 N bid1: `1D Pass` → 3D (2C) — MODELLED (9e0de0a)
- BB1 B30 W bid1: `1H Pass` → 3H (2C) — MODELLED (dd0fbdf)
- BB3 B24 S bid1: `Pass 1S Pass` → 3S (2C) — MODELLED (dd0fbdf)
- BB2 B16 S bid1: `Pass 1S Pass` → 3S (2D) — MODELLED (dd0fbdf)
- BB2 B22 W bid1: `1S 2D` → 3S (2S) — competitive raise; REMAINS. Routes through shared
  `Respond.OppsOvercalledSuit` (simple raise precedes weak jump raise); fixing it needs a
  shared-code reorder → out of scope under the byte-identity constraint.

### F. Third-seat opening — 1
- BB1 B4 S bid1: `Pass Pass Pass` → 1H (2H)

### G. Game acceptance / invitational / partscore judgment — 7
- BB1 B10 W bid2: `1H Pass 2H Pass 3H Pass` → 4H (Pass)
- BB1 B28 E bid2: `1S Pass 2C Pass 2S Pass` → 4S (3NT)
- BB1 B32 S bid2: `Pass 1C Pass 1S Pass 2S Pass` → 4S (3S)
- BB2 B2 W bid1: `3H Pass` → 4H (Pass)
- BB2 B25 S bid3: `…2H Pass 3H Pass` → 4H (Pass); N bid4: `…4H Pass` → Pass (4NT)
- BB2 B32 N bid3: `1C Pass 1S X 2C 2H Pass 3H Pass` → 4H (Pass)

### H. Overcalls / competitive overcalls — 5
- BB2 B6 W bid1: `1D 1H` → 3NT (Pass)
- BB2 B0 S bid1: `3H` → 3S (Pass); N bid1: `3H 3S Pass` → 4S (Pass)
- BB2 B13 N bid2: `Pass Pass 1D 1S` → 2D (Pass)
- BB2 B15 E bid1: `1H X 3H` → 3S (Pass)

### I. Doubles — takeout / penalty / balancing — 6
- BB1 B9 W bid1: `1S Pass 2S` → Pass (X) — balancing seat, pass not double.
- BB2 B1 E bid1: `3S` → Pass (X); W bid1: `3S Pass Pass` → Pass (X) — over a preempt, pass not double.
- BB2 B31 W bid1: `1D` → X (Pass) — takeout double.
- BB2 B16 E bid2: `Pass 1S Pass 3S Pass 4S` → X (Pass) — penalty double.
- BB2 B29 S bid1: `2S X` → Pass (3S) — pass partner's doubled weak two, do not pull.

### J. Redouble / competitive auctions — 5
- BB2 B24 N bid2: `Pass Pass 1S X XX` → Pass (2H); E bid2: `…XX Pass` → Pass (1NT); S bid2: `…XX Pass Pass` → 2H (Pass); W bid3: `…Pass Pass 2H` → X (2NT)
- BB2 B28 W bid2: `1C 3D 3S Pass` → 4S (4C)

### K. Competitive diamond auction (BB2 B31) — 3
- N bid1: `1D X` → 3D (2D); E bid1: `1D X 3D` → 4D (4S); W bid2: `1D X 3D 4D Pass` → 4S (Pass)

### L. Newly-loaded files — 1
- Overcalls B0 E bid2: `Pass 3D 3S Pass` → 4D (Pass) — genuine overcall-advancement gap (stays).

## Modelling constraints (carry into every expansion PR)

1. These positions fall through `Sayc.Route` → `UnsupportedContinuation` → the **shared**
   `Compete.CompBids` ladder that 2/1 and Precision also use. Model SAYC-specifically via
   SAYC-scoped routing/overrides, NOT by editing shared conditions.
2. Keep 2/1 + Precision byte-identical; do not regress the 1296 baseline. After any engine
   change run the full suite AND Bidding's own mutation plants: `node tools/mutation-plants.mjs`
   (in THIS repo — 87/87 plants reddened their guard and restored byte-identically at 4692137,
   per `tools/plant-report.txt`).
3. Gerber group (A) is document-only. The two defensive play files were removed from the
   corpus (owner approved), not modelling.
4. Never force a single test by flipping an unrelated condition.

## Suggested modelling order (status + what remains)

DONE: E (raises) and D (1♦ responses) — the clear SAYC-specific response/raise agreements,
modelled SAYC-scoped with pins (8 positions, frontier 849→857).

The remaining 44 are NOT safely modelable under the current hard constraints, and stay named
gaps:
- **C, F, G, H, I, J, K, L + BB2 B22** route through the **shared** `LCStandard` ladder
  (`Open`/`Overcall`/`Advance`/`Compete`/`Respond.OppsInterferred`/`OpenBid2`/`RespondBid2`)
  that 2/1 + Precision also use. Modelling them needs shared-code changes (breaks byte-identity)
  or SAYC forks of the deliberately-shared defence. Many are also genuine judgment calls
  (balancing/penalty doubles, weak-hand passing) that must never be forced.
- **A (Gerber)** is a fixture-specific agreement; standard SAYC plays 4NT quantitative. Document-only.
- **B (slam nuance)** is complex Blackwood-continuation judgment; high risk of regressing slam
  tests. Left as a named gap rather than forced.

To expand further, the owner would need to relax a constraint (allow a SAYC-specific competitive
structure, or accept a shared-ladder change with 2/1 + Precision re-verification). Re-run the
probe + baseline guard + mutation plants after any such change.
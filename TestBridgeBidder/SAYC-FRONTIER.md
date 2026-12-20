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

## Current numbers (after the 2026-12-20 fixture fix)

- SAYC corpus: **923 call-level assertions, 869 match, 54 gaps.** All 54 are genuine bidding
  positions; there are **0 file-load failures** now.
- Non-SAYC baseline: **1296 green** (1187 TestBridgeBidder + 109 Api.Tests). Unchanged by the
  fixture fix (SAYC fixtures are read only by the commented `SAYCTestData`).

## Fixture fix applied 2026-12-20 (authoring, not engine)

Three files omitted the `[Dealer]` tag, so `Game.ParseDeal` (overrideDealer=false) defaulted
the dealer to N and rejected the `W:`/`E:` deal prefix, failing the whole file to load:
`Overcalls.pbn`, `Defensive Opening Leads.pbn`, `Defensive Play.pbn`. A `[Dealer]` matching
each `[Deal]` prefix was inserted immediately before it (57 tags total; content otherwise
byte-identical). This turned 3 file-load failures into real assertions (+25 passes, 3 new
position gaps).

**Corpus-hygiene finding (pending owner decision):** `Defensive Opening Leads.pbn` and
`Defensive Play.pbn` are **card-play** fixtures (leads / second- / third-hand play), not
bidding. Most of their games have no `[Auction]` and generate nothing; the few incidental
auctions are play-practice, and one is not a meaningful bidding expectation at all
(`Defensive Opening Leads B0 W bid2` expects **4D on a 1-HCP hand**). Recommend removing these
two files from the bidding corpus. `Overcalls.pbn` IS genuine bidding material and stays.
`Defensive Discards.pbn` is also a play file but is inert (no auctions, loads cleanly).

## The 54 gaps, grouped

Notation: `file B# seat bidN: auction → expected (actual)`. "BB1/2/3" = Bridge Basics 1/2/3.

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

### D. Responses to a 1♦ opening — 3
- BB1 B13 S bid1: `1D Pass` → 1H (2C)
- BB1 B18 W bid1: `1D Pass` → 1H (2C)
- BB1 B31 N bid1: `1D Pass` → 2NT (2C)

### E. Jump / limit / preemptive raises of partner — 6
- BB1 B26 W bid1: `1S Pass` → 3S (2C)
- BB1 B27 N bid1: `1D Pass` → 3D (2C)
- BB1 B30 W bid1: `1H Pass` → 3H (2C)
- BB3 B24 S bid1: `Pass 1S Pass` → 3S (2C)
- BB2 B16 S bid1: `Pass 1S Pass` → 3S (2D)
- BB2 B22 W bid1: `1S 2D` → 3S (2S) — competitive raise.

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

### L. Newly-loaded files — 3
- Overcalls B0 E bid2: `Pass 3D 3S Pass` → 4D (Pass) — genuine overcall-advancement gap (stays).
- Defensive Play B0 E bid3: `Pass Pass 1C Pass 1S Pass 2C Pass` → 3C (Pass) — play file, incidental.
- Defensive Opening Leads B0 W bid2: `Pass 1H 2D 2S` → 4D (Pass) — play file, **1-HCP hand, not a meaningful bidding expectation**.

## Modelling constraints (carry into every expansion PR)

1. These positions fall through `Sayc.Route` → `UnsupportedContinuation` → the **shared**
   `Compete.CompBids` ladder that 2/1 and Precision also use. Model SAYC-specifically via
   SAYC-scoped routing/overrides, NOT by editing shared conditions.
2. Keep 2/1 + Precision byte-identical; do not regress the 1296 baseline. After any engine
   change run the full suite AND Bidding's own mutation plants: `node tools/mutation-plants.mjs`
   (in THIS repo — 87/87 plants reddened their guard and restored byte-identically at 4692137,
   per `tools/plant-report.txt`).
3. Gerber group (A) is document-only. The two defensive play files (L, minus Overcalls) are
   pending removal, not modelling.
4. Never force a single test by flipping an unrelated condition.

## Suggested modelling order (when expansion resumes)

E (raises) and C (weak-hand discipline) are the clearest, highest-frequency agreements; then
D (1♦ responses) and G (game acceptance); then I/H/J/K competitive doubles/overcalls; B slam
nuance last. Re-run the probe + baseline guard after each group.
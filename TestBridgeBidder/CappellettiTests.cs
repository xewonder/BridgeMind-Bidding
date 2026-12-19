using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBidding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TestBridgeBidder
{
    /// <summary>
    /// Cappelletti / Hamilton defence to an opponent's 1NT opening.
    ///
    /// Every expected call in this file is the value MEASURED from the engine, not a value
    /// inferred from the convention's textbook description, so a red here means the
    /// implementation changed rather than that the test was written from memory of it.
    ///
    /// Deal strings are PBN: "&lt;dealer&gt;:h1 h2 h3 h4", hands clockwise from the dealer, each
    /// hand S.H.D.C.  Position 2 is always the dealer's left-hand opponent, i.e. the direct
    /// overcaller, and position 4 is that overcaller's partner (the advancer).
    /// </summary>
    [TestClass]
    public class CappellettiTests
    {
        private const string Std = "Cappelletti";
        private const string Mod = "ModifiedCappelletti";
        private const string Sys = "TwoOverOneGameForce";

        // ── Overcaller hands (East, position 2, dealer North) ────────────────────
        private const string OneSuitedSpades = "AQJ987.62.54.432";     // 7 HCP, 6 spades
        private const string OneSuitedHearts = "632.AQJ987.54.43";     // 7 HCP, 6 hearts
        private const string OneSuitedDiamonds = "62.543.AKQJ987.3";   // 10 HCP, 6 diamonds
        private const string OneSuitedClubs = "62.543.3.AKQJ987";      // 10 HCP, 6 clubs
        private const string BothMajors = "KQJ98.AQ987.5.43";          // 12 HCP, 5-5 majors
        private const string BothMajorsMax = "AKQJ9.AKQ98.5.43";       // 19 HCP, 5-5 majors
        private const string HeartsAndClubs = "6.AQJ98.73.KQJ98";      // 13 HCP, 5 hearts 5 clubs
        private const string SpadesAndDiamonds = "AQJ98.62.KQJ98.4";   // 13 HCP, 5 spades 5 diamonds
        private const string BothMinors = "62.5.AQJ98.KQJ98";          // 13 HCP, 5-5 minors
        private const string Balanced16 = "KQJ9.AQT.KJ9.T87";          // 16 HCP, 4-3-3-3
        private const string Balanced13 = "KQJ9.AJT.Q98.T87";          // 13 HCP, 4-3-3-3
        private const string Bust = "8762.5432.54.432";                // 0 HCP
        private const string StrongClubs = "62.KQ5.54.AKQJ98";         // 15 HCP, 6 clubs, unbalanced

        // ── Advancer hands (West, position 4, dealer North) ──────────────────────
        private const string Adv6Clubs = "98.43.532.KQJ987";           // 6 HCP, 6 clubs
        private const string Adv6Diamonds = "43.52.A98762.987";        // 4 HCP, 6 diamonds
        private const string Adv5Hearts = "43.A9876.52.9873";          // 4 HCP, 5 hearts
        private const string Adv5SpadesBust = "98762.43.532.987";      // 0 HCP, 5 spades
        private const string Adv4S3H = "KJ98.987.5432.76";             // 4 HCP, 4 spades 3 hearts
        private const string Adv3S4H = "987.KJ98.5432.76";             // 4 HCP, 3 spades 4 hearts
        private const string AdvBalanced10 = "KQ9.AJT.9876.543";       // 10 HCP, 3 hearts 4 diamonds
        private const string AdvBust = "8762.5432.54.432";             // 0 HCP, 4 hearts
        private const string Adv4H2S = "76.KJ98.5432.K76";             // 7 HCP, 4 hearts 2 spades
        private const string Adv2H5D = "KJ9.43.AQ987.KJ9";             // 14 HCP, 2 hearts 5 diamonds

        private static string Deal(string dealer, int pos, string hand)
        {
            var slots = new[] { "-", "-", "-", "-" };
            slots[pos - 1] = hand;
            return $"{dealer}:{string.Join(" ", slots)}";
        }

        private static string Bid(string dealer, int pos, string hand, string auction,
                                  string conventions, string vulnerable = "None") =>
            BridgeBidder.SuggestBid(Deal(dealer, pos, hand), vulnerable, auction,
                Sys, Sys, conventions, conventions);

        /// <summary>Overcaller's suggestion: dealer North, East to act, position 2.</summary>
        private static string Overcall(string hand, string auction = "1NT", string conventions = Std,
                                       string vulnerable = "None") =>
            Bid("N", 2, hand, auction, conventions, vulnerable);

        /// <summary>Advancer's suggestion: dealer North, West to act, position 4.</summary>
        private static string Advance(string hand, string auction, string conventions = Std) =>
            Bid("N", 4, hand, auction, conventions);

        private static BiddingState State(string dealer, int pos, string hand, string auction, string conventions)
        {
            var game = Game.Parse(Deal(dealer, pos, hand), "None");
            game.ConventionsNS = conventions;
            game.ConventionsEW = conventions;
            game.ParseAuction(auction);
            return new BiddingState(game);
        }

        private static PositionState NextToAct(string dealer, int pos, string hand, string auction, string conventions) =>
            State(dealer, pos, hand, auction, conventions).NextToAct;

        // ══════════════════════════════════════════════════════════════════════
        // A. The trigger position
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("N", "1NT", DisplayName = "dealer N, East overcalls")]
        [DataRow("E", "1NT", DisplayName = "dealer E, South overcalls")]
        [DataRow("S", "1NT", DisplayName = "dealer S, West overcalls")]
        [DataRow("W", "1NT", DisplayName = "dealer W, North overcalls")]
        public void Gate_FiresInDirectSeatForEveryDealer(string dealer, string auction)
        {
            var ps = NextToAct(dealer, 2, BothMajors, auction, Std);
            Assert.IsTrue(Cappelletti.AppliesAt(ps),
                $"Cappelletti did not fire for {ps.Direction} after dealer {dealer} opened {auction}");
        }

        [TestMethod]
        public void Gate_FiresInBalancingSeat()
        {
            var ps = NextToAct("N", 4, BothMajors, "1NT Pass Pass", Std);
            Assert.IsTrue(Cappelletti.AppliesAt(ps), "Cappelletti did not fire in the balancing seat");
            Assert.AreEqual("2D", Bid("N", 4, BothMajors, "1NT Pass Pass", Std));
        }

        [TestMethod]
        public void Gate_DoesNotFireWhenTheConventionIsOff()
        {
            var ps = NextToAct("N", 2, BothMajors, "1NT", null);
            Assert.IsFalse(Cappelletti.AppliesAt(ps), "Cappelletti fired although no convention was configured");
            Assert.IsFalse(ps.PairState.Conventions.PlaysCappellettiFamily);
        }

        [TestMethod]
        public void Gate_DoesNotFireForAPassedHand()
        {
            // Dealer West passes, North opens 1NT, and it comes back round.  RoleRound is 2,
            // so the seat never reaches the overcall ladder at all - the documented limitation.
            //
            // This arm is falsifiable by exactly one mutation, and that was established by
            // planting defects rather than assumed.  The gate used to carry a second, redundant
            // IsPassedHand test; removing either guard alone left this arm green because the
            // other still excluded the hand.  The redundant guard has been deleted, and the
            // first-non-pass-call condition now lives in Cappelletti.EvaluateTrigger as the
            // single binding constraint, so removing it turns this arm red.  The AreEqual on
            // RoleRound is here so that if the engine ever starts reporting a different round
            // for a passed hand, the arm reports that the thing it was guarding has moved
            // instead of passing for an unrelated reason.
            //
            // CappellettiScopeTests.PassedHand_* pins the other half of this position: the call
            // it returns is now stamped with the named gap, so a pair that configured the
            // convention is told the natural answer is not part of it.
            var ps = NextToAct("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass", Std);
            Assert.AreEqual(2, ps.RoleRound, "the enforcing condition changed; this arm is now untested");
            Assert.IsTrue(ps.IsPassedHand);
            Assert.IsFalse(Cappelletti.AppliesAt(ps), "Cappelletti fired for a passed hand");
            Assert.AreEqual("Pass", Bid("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass", Std));
        }

        [TestMethod]
        [DataRow("1H", DisplayName = "opponent opened 1H, not 1NT")]
        [DataRow("1C", DisplayName = "opponent opened 1C, not 1NT")]
        public void Gate_DoesNotFireOverASuitOpening(string auction)
        {
            var ps = NextToAct("N", 2, OneSuitedSpades, auction, Std);
            Assert.AreEqual(PositionRole.Overcaller, ps.Role);
            Assert.IsFalse(Cappelletti.AppliesAt(ps), $"Cappelletti fired in the auction '{auction}'");
        }

        [TestMethod]
        public void Gate_DoesNotFireOnceTheContractHasMovedPastOneNotrump()
        {
            // 1NT-Pass-2NT: the opponents are on their way to game in notrump.  The 2-level
            // structure describes a defence to 1NT and no longer applies.
            var ps = NextToAct("N", 4, OneSuitedSpades, "1NT Pass 2NT", Std);
            Assert.AreEqual(PositionRole.Overcaller, ps.Role);
            Assert.IsFalse(Cappelletti.AppliesAt(ps), "Cappelletti fired over 2NT");
        }

        [TestMethod]
        public void Gate_DoesNotFireForTheNotrumpOpenersPartner()
        {
            // After 1NT-X the next seat is the opener's partner, a Responder defending its own
            // side's contract.  Cappelletti is an overcaller's convention and must stay silent.
            var ps = NextToAct("N", 3, OneSuitedSpades, "1NT X", Std);
            Assert.AreEqual(PositionRole.Responder, ps.Role);
            Assert.IsFalse(ps.IsOpponentsContract);
            Assert.IsFalse(Cappelletti.AppliesAt(ps));
        }

        [TestMethod]
        [DataRow("None")]
        [DataRow("NS")]
        [DataRow("EW")]
        [DataRow("All")]
        public void Gate_TreatmentDoesNotVaryWithVulnerability(string vulnerable)
        {
            // Standard Cappelletti states no vulnerability-dependent meaning, and the
            // implementation adds no vulnerability constraint.  Pinned so that a future
            // vul-sensitive rung is a deliberate, reviewed change rather than an accident.
            var baseline = Overcall(BothMajors, vulnerable: vulnerable);
            Assert.AreEqual("2D", baseline, $"vulnerability {vulnerable} changed the both-majors overcall");

            foreach (var other in new[] { "None", "NS", "EW", "All" })
            {
                Assert.AreEqual(baseline, Overcall(BothMajors, vulnerable: other),
                    $"the treatment differs between {vulnerable} and {other}");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // B. The six standard overcalls
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow(OneSuitedSpades, "2C", DisplayName = "6 spades -> 2C (one-suited)")]
        [DataRow(OneSuitedHearts, "2C", DisplayName = "6 hearts -> 2C (one-suited)")]
        [DataRow(OneSuitedDiamonds, "2C", DisplayName = "6 diamonds -> 2C (one-suited)")]
        [DataRow(OneSuitedClubs, "2C", DisplayName = "6 clubs -> 2C (one-suited)")]
        [DataRow(BothMajors, "2D", DisplayName = "5-5 majors -> 2D")]
        [DataRow(HeartsAndClubs, "2H", DisplayName = "hearts + a minor -> 2H")]
        [DataRow(SpadesAndDiamonds, "2S", DisplayName = "spades + a minor -> 2S")]
        [DataRow(BothMinors, "2NT", DisplayName = "5-5 minors -> 2NT")]
        [DataRow(Balanced16, "X", DisplayName = "balanced 16 HCP -> penalty double")]
        public void StandardOvercall_DescribesTheHand(string hand, string expected)
        {
            Assert.AreEqual(expected, Overcall(hand),
                $"standard Cappelletti over 1NT with {hand} bid something other than {expected}");
        }

        [TestMethod]
        public void StandardOvercall_OneSuitedBidIsTheSameWhateverTheSuit()
        {
            // The whole point of the artificial 2C: the denomination does not vary with the
            // suit held, so all four one-suited hands must produce the identical call.
            var calls = new[] { OneSuitedSpades, OneSuitedHearts, OneSuitedDiamonds, OneSuitedClubs }
                .Select(h => Overcall(h)).Distinct().ToList();
            Assert.AreEqual(1, calls.Count, $"the one-suited hands did not all bid the same: {string.Join(",", calls)}");
            Assert.AreEqual("2C", calls[0]);
        }

        // ══════════════════════════════════════════════════════════════════════
        // C. Strength boundaries and negative cases
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Boundary_BustPassesRatherThanOvercalling()
        {
            Assert.AreEqual("Pass", Overcall(Bust));
        }

        [TestMethod]
        public void Boundary_BalancedHandBelowThePenaltyFloorPasses()
        {
            // 13 HCP balanced is one point short of the double's floor and has no suit to
            // describe, so the honest action is Pass.
            Assert.AreEqual("Pass", Overcall(Balanced13));
        }

        [TestMethod]
        public void Boundary_BalancedHandAtThePenaltyFloorDoubles()
        {
            Assert.AreEqual("X", Overcall(Balanced16));
        }

        [TestMethod]
        public void Boundary_ShapedHandAboveTheOldCapStillOvercalls()
        {
            // Regression guard on the strength cap.  A 15-HCP hand with a six-card suit is not
            // balanced, so the penalty double does not apply; when the artificial bids were
            // capped at 15 starting points this hand had NO conforming rule and silently
            // passed a hand the natural structure had bid 2C.  The cap is gone on purpose.
            Assert.AreEqual("2C", Overcall(StrongClubs),
                "a strong unbalanced hand with a six-card suit passed instead of describing it");

            // And Cappelletti genuinely reaches hands the natural ladder cannot: a weak
            // six-card major has no natural 2-level overcall available over 1NT, so the
            // natural structure passes it and the convention bids it.
            Assert.AreEqual("Pass", Overcall(OneSuitedSpades, conventions: null),
                "the natural ladder bid this hand, so the arm below would prove nothing");
            Assert.AreEqual("2C", Overcall(OneSuitedSpades, conventions: Std));
        }

        [TestMethod]
        public void Boundary_TwoSuitedHandAboveTheOldCapStillOvercalls()
        {
            Assert.AreEqual("2D", Overcall(BothMajorsMax));
        }

        // ══════════════════════════════════════════════════════════════════════
        // D. Modified Cappelletti is a DISTINCT treatment
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow(OneSuitedSpades, "2C", "2D", DisplayName = "one-suited swaps 2C -> 2D")]
        [DataRow(BothMajors, "2D", "2C", DisplayName = "both majors swaps 2D -> 2C")]
        [DataRow(HeartsAndClubs, "2H", "2H", DisplayName = "hearts + minor is unchanged")]
        [DataRow(SpadesAndDiamonds, "2S", "2S", DisplayName = "spades + minor is unchanged")]
        [DataRow(BothMinors, "2NT", "2NT", DisplayName = "both minors is unchanged")]
        [DataRow(Balanced16, "X", "X", DisplayName = "penalty double is unchanged")]
        public void ModifiedVariant_SwapsOnlyTheTwoAmbiguousDenominations(string hand, string standard, string modified)
        {
            Assert.AreEqual(standard, Overcall(hand, conventions: Std), "standard treatment changed");
            Assert.AreEqual(modified, Overcall(hand, conventions: Mod), "modified treatment changed");
        }

        [TestMethod]
        public void ModifiedVariant_IsNotTheSameAgreementAsStandard()
        {
            // If the two ever collapse into one implementation this arm goes red: the swap of
            // the one-suited and both-majors denominations is the entire difference.
            Assert.AreNotEqual(Overcall(OneSuitedSpades, conventions: Std),
                               Overcall(OneSuitedSpades, conventions: Mod));
            Assert.AreNotEqual(Overcall(BothMajors, conventions: Std),
                               Overcall(BothMajors, conventions: Mod));
        }

        [TestMethod]
        public void ModifiedVariant_RelayIsPassedWithHearts()
        {
            // The defining continuation of the modified variant.  Its relay ask is 2H, which
            // is above hearts, so the overcaller PASSES the relay to name hearts; every other
            // suit is named at the cheapest available level.
            Assert.AreEqual("Pass", Bid("N", 2, OneSuitedHearts, "1NT 2D Pass 2H Pass", Mod),
                "the modified overcaller did not pass the 2H relay holding six hearts");
            Assert.AreEqual("2S", Bid("N", 2, OneSuitedSpades, "1NT 2D Pass 2H Pass", Mod));
            Assert.AreEqual("3C", Bid("N", 2, OneSuitedClubs, "1NT 2D Pass 2H Pass", Mod));
            Assert.AreEqual("3D", Bid("N", 2, OneSuitedDiamonds, "1NT 2D Pass 2H Pass", Mod));
        }

        [TestMethod]
        public void StandardVariant_RelayIsAlwaysAnsweredWithABid()
        {
            // Under the standard treatment the relay is 2D, below both majors, so hearts is
            // named with a bid and the overcaller never passes the force.
            Assert.AreEqual("2H", Bid("N", 2, OneSuitedHearts, "1NT 2C Pass 2D Pass", Std),
                "the standard overcaller passed the 2D relay, abandoning a one-round force");
            Assert.AreEqual("2S", Bid("N", 2, OneSuitedSpades, "1NT 2C Pass 2D Pass", Std));
            Assert.AreEqual("3C", Bid("N", 2, OneSuitedClubs, "1NT 2C Pass 2D Pass", Std));
            Assert.AreEqual("3D", Bid("N", 2, OneSuitedDiamonds, "1NT 2C Pass 2D Pass", Std));
        }

        [TestMethod]
        public void Hamilton_IsAcceptedAsAnAliasForCappelletti()
        {
            Assert.AreEqual(Overcall(BothMajors, conventions: Std),
                            Overcall(BothMajors, conventions: "Hamilton"));
            Assert.AreEqual(BiddingIdentifiers.Cappelletti, BiddingIdentifiers.CanonicalConvention("hamilton"));
            Assert.AreEqual(BiddingIdentifiers.Cappelletti, BiddingIdentifiers.CanonicalConvention("Cappelletti"));
        }

        // ══════════════════════════════════════════════════════════════════════
        // E. No incompatible conventions can be activated together
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Config_RejectsBothCappellettiVariantsAtOnce()
        {
            var ex = Assert.ThrowsException<ArgumentException>(() => ConventionSet.Parse("Cappelletti,ModifiedCappelletti"));
            StringAssert.Contains(ex.Message, "incompatible");
            StringAssert.Contains(ex.Message, "Cappelletti");
            StringAssert.Contains(ex.Message, "ModifiedCappelletti");
        }

        [TestMethod]
        public void Config_RejectsBothCappellettiVariantsThroughThePublicEntryPoint()
        {
            // The same rejection must reach a caller that configures through SuggestBid, and
            // must do so BEFORE any call is made rather than half-applying one variant.
            var ex = Assert.ThrowsException<ArgumentException>(() =>
                Overcall(BothMajors, conventions: "Cappelletti,ModifiedCappelletti"));
            StringAssert.Contains(ex.Message, "incompatible");
        }

        [TestMethod]
        public void Config_ConstructorAlsoRejectsTheImpossibleCombination()
        {
            Assert.ThrowsException<ArgumentException>(() => new ConventionSet(true, true));
        }

        [TestMethod]
        public void Config_IncompatiblePairTableActuallyNamesThePair()
        {
            // Guards the arm above against becoming untestable: if the table were emptied the
            // rejection test would fail, but a table that never contained this pair at all
            // would mean the exclusion was never a designed rule.
            Assert.IsTrue(BiddingIdentifiers.IncompatiblePairs
                .Any(p => p.A == BiddingIdentifiers.Cappelletti && p.B == BiddingIdentifiers.ModifiedCappelletti));
        }

        // ── The CappellettiAfterPass agreement token ───────────────────────────
        // A scope modifier, not a third variant: it is parseable in the same comma-separated
        // specification, legal only alongside exactly one variant, and DEFAULT FALSE so a caller
        // that never sends it gets the byte-identical answer it got before.

        private const string AfterPass = "CappellettiAfterPass";

        [TestMethod]
        public void Config_CappellettiAfterPassIsParseableAlongsideExactlyOneVariant()
        {
            foreach (var variant in new[] { "Cappelletti", "ModifiedCappelletti", "Hamilton" })
            {
                var set = ConventionSet.Parse(variant + "," + AfterPass);
                Assert.IsTrue(set.PlaysCappellettiFamily, variant + " + " + AfterPass + " lost the variant");
                Assert.IsTrue(set.CappellettiAfterPass, AfterPass + " was not parsed alongside " + variant);
            }

            // Case and separator insensitive, like every other token.
            Assert.IsTrue(ConventionSet.Parse("cappelletti ; CAPPELLETTIAFTERPASS").CappellettiAfterPass);
            Assert.IsTrue(ConventionSet.Parse("ModifiedCappelletti,CappellettiAfterPass").ModifiedCappelletti);

            // It is a MODIFIER, so it is not advertised as a selectable convention a caller may send
            // alone, and it never collapses onto a variant.
            CollectionAssert.DoesNotContain(BiddingIdentifiers.Conventions, AfterPass);
            CollectionAssert.Contains(BiddingIdentifiers.CappellettiSubAgreements, AfterPass);
            Assert.AreEqual(AfterPass, BiddingIdentifiers.CanonicalConvention(AfterPass));
            CollectionAssert.AreEquivalent(new[] { "Cappelletti", "ModifiedCappelletti" },
                BiddingIdentifiers.RequiresExactlyOneOf(AfterPass),
                "the published requirement is not the rule Parse enforces");
        }

        [TestMethod]
        public void Config_CappellettiAfterPassAloneIsRejected()
        {
            // "passed-hand Cappelletti" means nothing with no Cappelletti rungs to extend, so the
            // token alone is refused rather than silently ignored.
            var ex = Assert.ThrowsException<ArgumentException>(() => ConventionSet.Parse(AfterPass));
            StringAssert.Contains(ex.Message, AfterPass);
            StringAssert.Contains(ex.Message, "Cappelletti");
            Assert.ThrowsException<ArgumentException>(() =>
                BridgeBidder.SuggestBid(Deal("N", 2, BothMajors), "None", "1NT", Sys, Sys, AfterPass, AfterPass));
            Assert.ThrowsException<ArgumentException>(() =>
                new ConventionSet(false, false, cappellettiAfterPass: true));
        }

        [TestMethod]
        public void Config_CappellettiAfterPassDoesNotBreakVariantMutualExclusion()
        {
            // The two variants still may never be configured together, and sending the toggle with
            // both is rejected by the SAME mechanism rather than by a second rule.
            Assert.ThrowsException<ArgumentException>(() =>
                ConventionSet.Parse("Cappelletti,ModifiedCappelletti," + AfterPass));
            Assert.ThrowsException<ArgumentException>(() =>
                ConventionSet.Parse("Cappelletti,ModifiedCappelletti"));
            Assert.IsTrue(BiddingIdentifiers.IncompatiblePairs.Length == 1,
                "the incompatibility table grew; the toggle belongs in SubAgreementDependencies, not here");
        }

        [TestMethod]
        public void Config_DefaultLeavesTheSpecificationByteIdentical()
        {
            // THE regression that matters for every existing caller: not sending the token means the
            // canonical specification round-trips to exactly what it did before the token existed.
            foreach (var spec in new[] { "Cappelletti", "ModifiedCappelletti", "Hamilton", "Cappelletti,Hamilton" })
            {
                Assert.IsFalse(ConventionSet.Parse(spec).CappellettiAfterPass,
                    spec + " silently acquired the after-pass agreement");
                Assert.IsFalse(ConventionSet.Parse(spec).CanonicalNames().Contains(AfterPass),
                    spec + " published the modifier it was never sent");
            }
            Assert.AreEqual("", ConventionSet.None.ToSpecificationString());
            Assert.IsFalse(ConventionSet.None.CappellettiAfterPass);
            Assert.IsFalse(ConventionSet.Parse(null).CappellettiAfterPass);

            // And when it IS sent, the specification round-trips through Parse with it.
            var with = ConventionSet.Parse("ModifiedCappelletti," + AfterPass);
            Assert.AreEqual("ModifiedCappelletti," + AfterPass, with.ToSpecificationString());
            Assert.IsTrue(ConventionSet.Parse(with.ToSpecificationString()).CappellettiAfterPass);
        }

        [TestMethod]
        [DataRow("Cappelletti")]
        [DataRow("ModifiedCappelletti")]
        [DataRow(null)]
        public void Config_AbsentToggleLeavesEveryExistingAnswerUnchanged(string conventions)
        {
            // Bid-only payloads must stay byte-identical.  Across the trigger, the advances and the
            // non-trigger auctions, adding the token with value false - or not adding it at all -
            // produces the same call, and only the toggle ON changes anything.
            var auctions = new[]
            {
                ("N", 2, BothMajors, "1NT"), ("N", 4, BothMajors, "1NT Pass Pass"),
                ("N", 4, Adv4S3H, "1NT 2C Pass"), ("N", 2, OneSuitedSpades, "1NT 2C Pass 2D Pass"),
                ("N", 4, Adv5SpadesBust, "1NT X Pass"), ("N", 2, BothMajors, "1H"),
                ("N", 4, Adv4S3H, "1NT 2C 2D"), ("N", 4, Adv4S3H, "1NT X XX"),
            };
            foreach (var (dealer, seat, hand, auction) in auctions)
            {
                var baseline = Bid(dealer, seat, hand, auction, conventions);
                Assert.AreEqual(baseline, Bid(dealer, seat, hand, auction,
                    conventions == null ? null : conventions + "," + AfterPass),
                    $"the toggle changed the answer for {auction} with {conventions}");
            }
        }

        [TestMethod]
        [DataRow("Bogus", DisplayName = "unknown convention")]
        [DataRow("Stayman", DisplayName = "a real convention this library does not offer as an option")]
        public void Config_RejectsUnknownConventionIdentifiers(string token)
        {
            var ex = Assert.ThrowsException<ArgumentException>(() => ConventionSet.Parse(token));
            StringAssert.Contains(ex.Message, "Unknown convention");
            StringAssert.Contains(ex.Message, token);
        }

        [TestMethod]
        public void Config_NullAndEmptyMeanNoOptionalConventions()
        {
            Assert.IsFalse(ConventionSet.Parse(null).PlaysCappellettiFamily);
            Assert.IsFalse(ConventionSet.Parse("   ").PlaysCappellettiFamily);
            Assert.IsFalse(ConventionSet.None.PlaysCappellettiFamily);
            Assert.AreEqual("", ConventionSet.None.ToSpecificationString());
        }

        [TestMethod]
        public void Config_SpecificationRoundTrips()
        {
            foreach (var token in new[] { "Cappelletti", "ModifiedCappelletti" })
            {
                var parsed = ConventionSet.Parse(token);
                Assert.AreEqual(token, parsed.ToSpecificationString());
                Assert.AreEqual(parsed.PlaysCappellettiFamily, ConventionSet.Parse(parsed.ToSpecificationString()).PlaysCappellettiFamily);
            }
        }

        [TestMethod]
        public void Config_DuplicateAliasesCollapseInsteadOfConflicting()
        {
            var set = ConventionSet.Parse("Cappelletti, Hamilton ,cappelletti");
            Assert.IsTrue(set.Cappelletti);
            Assert.IsFalse(set.ModifiedCappelletti);
            Assert.AreEqual("Cappelletti", set.ToSpecificationString());
        }

        [TestMethod]
        public void Config_SystemRegistryRejectsSystemsThisBuildCannotBid()
        {
            // An unknown token is still refused rather than silently defaulted.  "SAYC" is no
            // longer such a token: it is implemented as its OWN system (see
            // Config_SaycIsNotAdvertisedBeforeItIsImplemented), so it is accepted here and routed
            // to Sayc, never aliased onto the standard structure.
            Assert.IsNull(BiddingIdentifiers.CanonicalSystem("Bogus"));
            Assert.AreEqual(BiddingIdentifiers.TwoOverOneGameForce,
                            BiddingIdentifiers.CanonicalSystem("twooveronegameforce"));

            Assert.ThrowsException<ArgumentException>(() =>
                BridgeBidder.SuggestBid(Deal("N", 2, BothMajors), "None", "1NT", "Bogus", "Bogus"));
        }

        [TestMethod]
        public void Config_SaycIsNotAdvertisedBeforeItIsImplemented()
        {
            // The same honesty switch as Precision: while the SAYC structure is absent the
            // identifier must be rejected rather than offered (or aliased onto 2/1).  This arm
            // goes green->red deliberately when SAYC lands, and BiddingIdentifiers.SaycImplemented
            // is the single switch that flips both.
            if (!BiddingIdentifiers.SaycImplemented)
            {
                CollectionAssert.DoesNotContain(BiddingIdentifiers.SelectableSystems, BiddingIdentifiers.SAYC);
                Assert.IsNull(BiddingIdentifiers.CanonicalSystem("SAYC"));
                Assert.ThrowsException<ArgumentException>(() =>
                    BridgeBidder.SuggestBid(Deal("N", 2, BothMajors), "None", "1NT", "SAYC", "SAYC"));
            }
            else
            {
                CollectionAssert.Contains(BiddingIdentifiers.SelectableSystems, BiddingIdentifiers.SAYC);
                Assert.AreEqual(BiddingIdentifiers.SAYC, BiddingIdentifiers.CanonicalSystem("SAYC"));
                Assert.AreEqual(BiddingIdentifiers.SAYC, BiddingIdentifiers.CanonicalSystem("sayc"));
                // SAYC is its OWN system, not an alias for the standard structure.
                Assert.AreNotEqual(BiddingIdentifiers.TwoOverOneGameForce,
                                   BiddingIdentifiers.CanonicalSystem("SAYC"));
            }
        }

        [TestMethod]
        public void Config_SaycResolvesToTheSaycBiddingSystemForOnePartnershipOnly()
        {
            var game = Game.Parse(Deal("N", 1, "KQJ9.AQT.KJ9.T87"), "None");
            game.BidSystemNS = BiddingIdentifiers.SAYC;
            var state = new BiddingState(game);
            Assert.IsInstanceOfType(state.Positions[Direction.N].PairState.BiddingSystem, typeof(Sayc));
            Assert.IsInstanceOfType(state.Positions[Direction.S].PairState.BiddingSystem, typeof(Sayc));
            // East/West were not configured, so they keep the library default.
            Assert.IsInstanceOfType(state.Positions[Direction.E].PairState.BiddingSystem, typeof(LCStandard));
            Assert.IsInstanceOfType(state.Positions[Direction.W].PairState.BiddingSystem, typeof(LCStandard));
        }

        [TestMethod]
        public void Config_PrecisionIsNotAdvertisedBeforeItIsImplemented()
        {
            // While the Precision opening structure is absent the identifier must be rejected
            // rather than offered.  This arm goes green->red deliberately when Precision lands,
            // and BiddingIdentifiers.PrecisionImplemented is the single switch that flips both.
            if (!BiddingIdentifiers.PrecisionImplemented)
            {
                CollectionAssert.DoesNotContain(BiddingIdentifiers.SelectableSystems, BiddingIdentifiers.PrecisionClub);
                Assert.IsNull(BiddingIdentifiers.CanonicalSystem("PrecisionClub"));
                Assert.ThrowsException<ArgumentException>(() =>
                    BridgeBidder.SuggestBid(Deal("N", 2, BothMajors), "None", "1NT", "PrecisionClub", "PrecisionClub"));
            }
            else
            {
                CollectionAssert.Contains(BiddingIdentifiers.SelectableSystems, BiddingIdentifiers.PrecisionClub);
                Assert.AreEqual(BiddingIdentifiers.PrecisionClub, BiddingIdentifiers.CanonicalSystem("Precision"));
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // F. Artificial calls are NOT read as natural suit promises
        // ══════════════════════════════════════════════════════════════════════

        private static SuitsShown ReadShown(string hand, string auction, string conventions)
        {
            var state = State("N", 2, hand, auction, conventions);
            var east = state.Positions[Direction.E];
            return new SuitsShown(
                Card.Suits.Where(s => east.PairState.HaveShownSuit(s)).ToHashSet(),
                Card.Suits.ToDictionary(s => s, s => east.PublicHandSummary.Suits[s].GetShape()));
        }

        private sealed class SuitsShown
        {
            public HashSet<Suit> Shown { get; }
            public Dictionary<Suit, (int Min, int Max)> Shape { get; }
            public SuitsShown(HashSet<Suit> shown, Dictionary<Suit, (int, int)> shape)
            {
                Shown = shown;
                Shape = shape.ToDictionary(kv => kv.Key, kv => kv.Value);
            }
        }

        [TestMethod]
        public void Interpretation_BothMajorsBidDoesNotPromiseTheSuitBid()
        {
            // 2D shows both majors.  Diamonds - the denomination actually bid - must NOT be
            // registered as a suit this partnership holds, and its published maximum must be
            // capped below the five cards a natural 2D overcall would promise.  This is the
            // invariant a card-playing engine depends on when it reads the auction.
            var shown = ReadShown(BothMajors, "1NT 2D", Std);
            CollectionAssert.Contains(shown.Shown.ToList(), Suit.Hearts);
            CollectionAssert.Contains(shown.Shown.ToList(), Suit.Spades);
            CollectionAssert.DoesNotContain(shown.Shown.ToList(), Suit.Diamonds,
                "the artificial 2D was read as a natural diamond suit");
            Assert.IsTrue(shown.Shape[Suit.Diamonds].Max <= 3,
                $"2D published up to {shown.Shape[Suit.Diamonds].Max} diamonds");
            Assert.AreEqual(5, shown.Shape[Suit.Hearts].Min);
            Assert.AreEqual(5, shown.Shape[Suit.Spades].Min);
        }

        [TestMethod]
        public void Interpretation_BothMinorsBidDoesNotPromiseNotrumpValues()
        {
            var shown = ReadShown(BothMinors, "1NT 2NT", Std);
            CollectionAssert.Contains(shown.Shown.ToList(), Suit.Clubs);
            CollectionAssert.Contains(shown.Shown.ToList(), Suit.Diamonds);
            Assert.AreEqual(5, shown.Shape[Suit.Clubs].Min);
            Assert.AreEqual(5, shown.Shape[Suit.Diamonds].Min);
        }

        [TestMethod]
        public void Interpretation_MajorAndMinorBidPublishesTheMajorOnly()
        {
            // Partner is entitled to act on hearts immediately; which minor is held stays
            // unknown until the 2NT ask is made.
            var shown = ReadShown(HeartsAndClubs, "1NT 2H", Std);
            CollectionAssert.Contains(shown.Shown.ToList(), Suit.Hearts);
            CollectionAssert.DoesNotContain(shown.Shown.ToList(), Suit.Clubs);
            CollectionAssert.DoesNotContain(shown.Shown.ToList(), Suit.Diamonds);
            Assert.AreEqual(5, shown.Shape[Suit.Hearts].Min);
        }

        [TestMethod]
        public void Interpretation_OneSuitedBidPublishesNoSuitAtAll()
        {
            // Four rules, one per possible suit, intersect to nothing.  Publishing a guess
            // would be worse than publishing "unknown": the relay ask exists precisely to
            // resolve it, and a defender reading 2C as clubs would mis-defend the hand.
            var shown = ReadShown(OneSuitedSpades, "1NT 2C", Std);
            Assert.AreEqual(0, shown.Shown.Count,
                $"the ambiguous one-suited 2C published: {string.Join(",", shown.Shown)}");
            foreach (var suit in Card.Suits)
            {
                Assert.AreEqual(0, shown.Shape[suit].Min, $"{suit} gained a minimum length from an ambiguous 2C");
            }
        }

        [TestMethod]
        public void Interpretation_ModifiedBothMajorsBidIsClubsAndDoesNotPromiseClubs()
        {
            // The strongest form of the artificial-vs-natural distinction: under the modified
            // treatment the BOTH-MAJORS hand is bid with 2C, the one denomination a natural
            // reader would be most certain about.
            var shown = ReadShown(BothMajors, "1NT 2C", Mod);
            CollectionAssert.Contains(shown.Shown.ToList(), Suit.Hearts);
            CollectionAssert.Contains(shown.Shown.ToList(), Suit.Spades);
            CollectionAssert.DoesNotContain(shown.Shown.ToList(), Suit.Clubs,
                "the modified 2C (both majors) was read as a natural club suit");
        }

        [TestMethod]
        public void Interpretation_PenaltyDoublePublishesNoSuit()
        {
            var shown = ReadShown(Balanced16, "1NT X", Std);
            Assert.AreEqual(0, shown.Shown.Count, $"the penalty double published suits: {string.Join(",", shown.Shown)}");
        }

        // ══════════════════════════════════════════════════════════════════════
        // G. Advances
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow(Adv6Clubs, "Pass", DisplayName = "6 clubs passes partner's 2C")]
        [DataRow(Adv6Diamonds, "2D", DisplayName = "6 diamonds has no signoff, so it asks")]
        [DataRow(Adv5Hearts, "2H", DisplayName = "5 hearts bids its own major")]
        [DataRow(Adv5SpadesBust, "2S", DisplayName = "5 spades bids its own major")]
        [DataRow(Adv4S3H, "2D", DisplayName = "no long suit, not balanced: ask")]
        [DataRow(AdvBust, "2D", DisplayName = "bust asks rather than passing blind")]
        public void AdvanceAfterOneSuitedBid(string hand, string expected)
        {
            Assert.AreEqual(expected, Advance(hand, "1NT 2C Pass"));
        }

        [TestMethod]
        [DataRow(Adv6Diamonds, "Pass", DisplayName = "6 diamonds passes partner's 2D")]
        [DataRow(Adv4S3H, "2S", DisplayName = "longer major is preferred")]
        [DataRow(Adv3S4H, "2H", DisplayName = "longer major is preferred")]
        [DataRow(Adv6Clubs, "2H", DisplayName = "no major length still picks a major, not a pass")]
        [DataRow(AdvBalanced10, "2H", DisplayName = "invite strength without a balanced 11-12 picks a major")]
        public void AdvanceAfterBothMajorsBid(string hand, string expected)
        {
            Assert.AreEqual(expected, Advance(hand, "1NT 2D Pass"));
        }

        [TestMethod]
        public void AdvanceAfterBothMajorsBid_LongerMajorWinsThePreference()
        {
            // The two hands differ only in which major is longer, so this pins that the
            // preference is driven by length and not by suit rank.
            Assert.AreEqual("2S", Advance(Adv4S3H, "1NT 2D Pass"));
            Assert.AreEqual("2H", Advance(Adv3S4H, "1NT 2D Pass"));
            Assert.AreNotEqual(Advance(Adv4S3H, "1NT 2D Pass"), Advance(Adv3S4H, "1NT 2D Pass"));
        }

        [TestMethod]
        public void Advance_PassingTheBothMajorsBidPublishesTheDenominationActuallyBid()
        {
            // PARTNER-SUIT IDENTIFICATION, the case the consuming engine most needs to get
            // right.  The both-majors overcall describes HEARTS AND SPADES, but the
            // denomination it is bid in is diamonds under the standard treatment and clubs
            // under the modified one.  Passing it means "play here", so the pass promises six
            // cards in the denomination actually bid - a suit the overcall itself says nothing
            // about.  Asserting only that the call is "Pass" would not catch a pass that
            // promised hearts, which is the misreading that sends an opening lead into a suit
            // the partnership does not hold.
            var standard = ChosenAdvance(Adv6Diamonds, "1NT 2D Pass", Std);
            Assert.AreEqual("Pass", standard.Call.ToString());
            AssertPublished(standard, Suit.Diamonds, 6);
            AssertPublishesNoLength(standard, Suit.Hearts);
            AssertPublishesNoLength(standard, Suit.Spades);

            var modified = ChosenAdvance(Adv6Clubs, "1NT 2C Pass", Mod);
            Assert.AreEqual("Pass", modified.Call.ToString());
            AssertPublished(modified, Suit.Clubs, 6);
            AssertPublishesNoLength(modified, Suit.Hearts);
            AssertPublishesNoLength(modified, Suit.Spades);
        }

        private static CallDetails ChosenAdvance(string hand, string auction, string conventions)
        {
            var ps = NextToAct("N", 4, hand, auction, conventions);
            var choices = ps.GetPositionCalls();
            Assert.IsNotNull(choices.BestCall, $"no rule endorsed any call for {hand} in '{auction}'");
            return choices.BestCall;
        }

        private static void AssertPublished(CallDetails details, Suit suit, int min)
        {
            var shape = details.ShowHand().Suits[suit].Shape;
            Assert.IsTrue(shape.HasValue, $"the call {details.Call} published no length in {suit}");
            Assert.AreEqual(min, shape.Value.Min, $"the call {details.Call} published the wrong floor in {suit}");
        }

        // HandSummary.TrimShape fills in every unclaimed suit as (0, n) so the four maxima add
        // up to thirteen, so "published nothing" is a floor of zero rather than a null shape.
        private static void AssertPublishesNoLength(CallDetails details, Suit suit)
        {
            var shape = details.ShowHand().Suits[suit].Shape;
            var min = shape.HasValue ? shape.Value.Min : 0;
            Assert.AreEqual(0, min,
                $"the call {details.Call} promised {min}+ cards in {suit}, which it does not describe");
        }


        [TestMethod]
        [DataRow(Adv5Hearts, "Pass", DisplayName = "3+ hearts passes")]
        [DataRow(Adv4S3H, "Pass", DisplayName = "3 hearts passes")]
        [DataRow(Adv4H2S, "Pass", DisplayName = "4 hearts passes")]
        [DataRow(Adv6Diamonds, "3D", DisplayName = "own six-card minor to play")]
        [DataRow(Adv2H5D, "2NT", DisplayName = "only two hearts and no six-carder: ask for the minor")]
        [DataRow(Adv5SpadesBust, "2S", DisplayName = "own five-card major, non-forcing")]
        public void AdvanceAfterHeartAndMinorBid(string hand, string expected)
        {
            Assert.AreEqual(expected, Advance(hand, "1NT 2H Pass"));
        }

        [TestMethod]
        [DataRow(Adv4S3H, "Pass", DisplayName = "4 spades passes")]
        [DataRow(Adv6Diamonds, "3D", DisplayName = "own six-card minor to play")]
        [DataRow(Adv5Hearts, "3H", DisplayName = "own five-card major at the cheapest level")]
        [DataRow(Adv4H2S, "2NT", DisplayName = "only two spades: ask for the minor")]
        public void AdvanceAfterSpadeAndMinorBid(string hand, string expected)
        {
            Assert.AreEqual(expected, Advance(hand, "1NT 2S Pass"));
        }

        [TestMethod]
        public void Advance_TheMinorAskIsReachedOnlyWhenTheMajorFitIsAbsent()
        {
            // Same suit length elsewhere, two hearts instead of four: the pass turns into the
            // ask, which is what makes the 2NT rung reachable rather than decorative.
            Assert.AreEqual("Pass", Advance(Adv4H2S, "1NT 2H Pass"));
            Assert.AreEqual("2NT", Advance(Adv2H5D, "1NT 2H Pass"));
        }

        [TestMethod]
        [DataRow(Adv6Diamonds, "3D", DisplayName = "longer minor preferred")]
        [DataRow(Adv6Clubs, "3C", DisplayName = "longer minor preferred")]
        [DataRow(AdvBust, "3C", DisplayName = "bust still picks the longer minor")]
        [DataRow(AdvBalanced10, "3D", DisplayName = "4 diamonds beats 3 clubs")]
        public void AdvanceAfterBothMinorsBid(string hand, string expected)
        {
            Assert.AreEqual(expected, Advance(hand, "1NT 2NT Pass"));
        }

        [TestMethod]
        public void AdvanceAfterBothMinorsBid_DoesNotJumpToGameOnThreeCardSupport()
        {
            // 10 HCP with three clubs and four diamonds is a preference, not a game bid.
            Assert.AreNotEqual("4C", Advance(AdvBalanced10, "1NT 2NT Pass"));
            Assert.AreNotEqual("4D", Advance(AdvBalanced10, "1NT 2NT Pass"));
        }

        [TestMethod]
        [DataRow(Adv5SpadesBust, "2S", DisplayName = "0 HCP with 5 spades runs out")]
        [DataRow(Adv4S3H, "Pass", DisplayName = "4 HCP defends")]
        [DataRow(AdvBust, "Pass", DisplayName = "bust without a five-card suit defends")]
        [DataRow(AdvBalanced10, "Pass", DisplayName = "10 HCP defends")]
        public void AdvanceAfterPenaltyDouble(string hand, string expected)
        {
            Assert.AreEqual(expected, Advance(hand, "1NT X Pass"));
        }

        [TestMethod]
        public void AdvanceAfterPenaltyDouble_RunoutRequiresAFiveCardSuit()
        {
            // The run-out is defined by shape, not only by weakness: the same 0-point hand
            // defends when its longest suit is only four cards.
            Assert.AreEqual("2S", Advance(Adv5SpadesBust, "1NT X Pass"));
            Assert.AreEqual("Pass", Advance(AdvBust, "1NT X Pass"));
        }

        [TestMethod]
        public void Advance_ModifiedRelayDiffersFromStandardRelay()
        {
            // Same advancer hand, same hand type held by partner, different relay because the
            // one-suited bid moved.
            Assert.AreEqual("2D", Advance(Adv4S3H, "1NT 2C Pass", Std), "standard relay is 2D");
            Assert.AreEqual("2H", Advance(Adv4S3H, "1NT 2D Pass", Mod), "modified relay is 2H");
        }

        [TestMethod]
        public void Advance_RelayIsDeclaredForcingForOneRoundUnderBothVariants()
        {
            // The relay must be declared forcing: without it the partnership could stop in an
            // artificial bid that describes nothing at all.  Asserted on the call's own
            // Properties, which is where the engine records the force.
            foreach (var (conventions, auction, relay) in new[]
                     {
                         (Std, "1NT 2C Pass 2D", "2D"),
                         (Mod, "1NT 2D Pass 2H", "2H")
                     })
            {
                // Four calls have been made, so the seat to act is North and the advancer
                // that made the relay is North's right-hand opponent.
                var state = State("N", 4, Adv4S3H, auction, conventions);
                var advancer = state.NextToAct.RightHandOpponent;
                var details = advancer.GetCallDetails(advancer.CallCount - 1);
                Assert.AreEqual(relay, details.Call.ToString(), $"{conventions}: unexpected relay call");
                Assert.IsNotNull(details.Properties, $"{conventions}: the relay carries no properties at all");
                Assert.IsTrue(details.Properties.Forcing1Round,
                    $"{conventions}: the relay '{relay}' is not declared forcing for one round");
            }
        }

        [TestMethod]
        public void Advance_MinorAskIsDeclaredForcingForOneRound()
        {
            var state = State("N", 4, Adv2H5D, "1NT 2H Pass 2NT", Std);
            var advancer = state.NextToAct.RightHandOpponent;
            var details = advancer.GetCallDetails(advancer.CallCount - 1);
            Assert.AreEqual("2NT", details.Call.ToString());
            Assert.IsTrue(details.Properties?.Forcing1Round == true,
                "the 2NT ask for partner's minor is not forcing, so the overcaller could pass it");
        }

        // ══════════════════════════════════════════════════════════════════════
        // H. Overcaller's rebids
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow(BothMajors, "3H", DisplayName = "minimum 5-5 declines in the longer major")]
        [DataRow(BothMajorsMax, "4H", DisplayName = "maximum 5-5 accepts in the longer major")]
        public void RebidAfterBothMajorsInvitation(string hand, string expected)
        {
            Assert.AreEqual(expected, Bid("N", 2, hand, "1NT 2D Pass 2NT Pass", Std));
        }

        [TestMethod]
        public void RebidAfterBothMajorsInvitation_SignsOffInTheCheaperMajorOnAMinimum()
        {
            // The both-majors overcall is unreachable with a six-card major, so the invitation
            // is always answered from an exact 5-5 and the cheaper major is the sign-off.
            // The arm below proves the six-card routing that makes this true.
            Assert.AreEqual("3H", Bid("N", 2, BothMajors, "1NT 2D Pass 2NT Pass", Std));
        }

        [TestMethod]
        [DataRow("AQJ987.KQ987.5.4", DisplayName = "6 spades 5 hearts")]
        [DataRow("KQ987.AQJ987.5.4", DisplayName = "5 spades 6 hearts")]
        public void RebidAfterBothMajorsInvitation_SixFiveMajorsRouteToOneSuitedBid(string hand)
        {
            // A six-card major is described by the one-suited bid, which is declared first and
            // therefore wins.  This is what keeps the invitation answer free of a dead
            // "longer major" choice.
            Assert.AreEqual("2C", Overcall(hand, conventions: Std),
                "a 6-5 major hand did not use the one-suited bid");
            Assert.AreEqual("2D", Overcall(hand, conventions: Mod));
        }

        [TestMethod]
        public void RebidNamesTheMinorAfterTheAsk()
        {
            Assert.AreEqual("3C", Bid("N", 2, HeartsAndClubs, "1NT 2H Pass 2NT Pass", Std));
            Assert.AreEqual("3D", Bid("N", 2, SpadesAndDiamonds, "1NT 2S Pass 2NT Pass", Std));
            Assert.AreNotEqual(Bid("N", 2, HeartsAndClubs, "1NT 2H Pass 2NT Pass", Std),
                               Bid("N", 2, SpadesAndDiamonds, "1NT 2S Pass 2NT Pass", Std),
                "both minor-ask answers were identical, so the arm cannot distinguish the minors");
        }

        [TestMethod]
        [DataRow("1NT 2C Pass Pass 2D", DisplayName = "opener reopens with 2D")]
        [DataRow("1NT 2C Pass Pass X", DisplayName = "opener reopens with a double")]
        public void RebidCorrectsAfterPartnerPassedTheOneSuitedBid(string auction)
        {
            // The overcaller only reaches this turn when the 1NT opener has reopened, which is
            // why this position is contested by nature.  Holding six hearts behind an
            // artificial 2C that partner passed for clubs, the correction is compulsory:
            // passing would play 2C on a singleton.
            Assert.AreEqual("2H", Bid("N", 2, OneSuitedHearts, auction, Std),
                $"the overcaller did not correct to its own suit in '{auction}'");
        }

        [TestMethod]
        public void RebidStandsPatWhenPartnerPassedTheActualSuit()
        {
            Assert.AreEqual("Pass", Bid("N", 2, OneSuitedClubs, "1NT 2C Pass Pass 2D", Std),
                "the overcaller ran from a club contract it actually held");
        }

        // ══════════════════════════════════════════════════════════════════════
        // I. Explanation strings match what the engine actually bids
        // ══════════════════════════════════════════════════════════════════════

        private static CallDetails ChosenDetails(string hand, string auction, string conventions)
        {
            var ps = NextToAct("N", 2, hand, auction, conventions);
            var choices = ps.GetPositionCalls();
            Assert.IsNotNull(choices.BestCall, $"no rule endorsed any call for {hand} in '{auction}'");
            return choices.BestCall;
        }

        private static string AnnotationsOf(string hand, string auction, string conventions) =>
            string.Join("; ", ChosenDetails(hand, auction, conventions).Annotations.Select(a => a.Text));

        private static string DescriptionsOf(string hand, string auction, string conventions) =>
            string.Join(" | ", ChosenDetails(hand, auction, conventions)
                .GetCallDescriptions().Select(d => string.Join(" & ", d)));

        [TestMethod]
        [DataRow(OneSuitedSpades, "2C", "one long suit (6+), any denomination")]
        [DataRow(BothMajors, "2D", "5-5 or better in both majors")]
        [DataRow(HeartsAndClubs, "2H", "5+ hearts and a 5+ minor")]
        [DataRow(SpadesAndDiamonds, "2S", "5+ spades and a 5+ minor")]
        [DataRow(BothMinors, "2NT", "5-5 or better in both minors")]
        [DataRow(Balanced16, "X", "penalty double of 1NT")]
        public void Explanation_EveryOvercallPublishesItsOwnImplementedMeaning(string hand, string expectedCall, string expectedMeaning)
        {
            var details = ChosenDetails(hand, "1NT", Std);
            Assert.AreEqual(expectedCall, details.Call.ToString());
            var text = string.Join("; ", details.Annotations.Select(a => a.Text));
            Assert.IsTrue(details.Annotations.Count > 0,
                $"{expectedCall} publishes no explanation at all, so the opponents are never told it is artificial");
            StringAssert.Contains(text, expectedMeaning,
                $"the explanation published for {expectedCall} does not state the implemented meaning: {text}");
            StringAssert.Contains(text, UserText.Cappelletti,
                $"the explanation for {expectedCall} does not name the convention: {text}");
        }

        [TestMethod]
        [DataRow(OneSuitedSpades, "2C")]
        [DataRow(BothMajors, "2D")]
        [DataRow(HeartsAndClubs, "2H")]
        [DataRow(SpadesAndDiamonds, "2S")]
        [DataRow(BothMinors, "2NT")]
        public void Explanation_EveryArtificialBidCarriesAnAlert(string hand, string expectedCall)
        {
            // The five 2-level calls are artificial and must be alerted.  The penalty double
            // is excluded: it names a suit-free meaning the opponents can read from the card,
            // and is published as a Convention annotation instead (asserted separately).
            var details = ChosenDetails(hand, "1NT", Std);
            Assert.AreEqual(expectedCall, details.Call.ToString());
            CollectionAssert.Contains(details.Annotations.Select(a => a.Type).ToList(),
                CallAnnotation.AnnotationType.Alert,
                $"{expectedCall} is artificial but carries no Alert annotation");
        }

        [TestMethod]
        public void Explanation_PenaltyDoubleIsPublishedAsAConventionNotASilentCall()
        {
            var details = ChosenDetails(Balanced16, "1NT", Std);
            Assert.AreEqual("X", details.Call.ToString());
            CollectionAssert.Contains(details.Annotations.Select(a => a.Type).ToList(),
                CallAnnotation.AnnotationType.Convention);
        }

        [TestMethod]
        public void Explanation_OneSuitedAlertDoesNotNameASuit()
        {
            // The alert must not promise clubs.  It states "any denomination", and the four
            // accepted rule descriptions must between them cover all four suits and no more.
            var text = AnnotationsOf(OneSuitedSpades, "1NT", Std);
            StringAssert.Contains(text, "any denomination");
            Assert.IsFalse(text.Contains("6+ clubs") || text.Contains("one long club suit"),
                $"the alert for the one-suited 2C names clubs: {text}");

            var descriptions = DescriptionsOf(OneSuitedSpades, "1NT", Std);
            foreach (var suit in Card.Suits)
            {
                StringAssert.Contains(descriptions, $"6+ {suit.ToSymbol()}",
                    $"no accepted rule describes a six-card {suit} hand, yet 2C is offered for one");
            }
        }

        [TestMethod]
        public void Explanation_BothMajorsDescriptionMatchesTheImplementedShape()
        {
            var descriptions = DescriptionsOf(BothMajors, "1NT", Std);
            StringAssert.Contains(descriptions, $"5+ {Suit.Hearts.ToSymbol()}");
            StringAssert.Contains(descriptions, $"5+ {Suit.Spades.ToSymbol()}");
            Assert.IsFalse(descriptions.Contains(Suit.Diamonds.ToSymbol()),
                $"the description still mentions the bid denomination: {descriptions}");
        }

        [TestMethod]
        public void Explanation_PenaltyDoubleStatesItsStrengthFloor()
        {
            var descriptions = DescriptionsOf(Balanced16, "1NT", Std);
            StringAssert.Contains(descriptions, "15+ HCP", $"the double does not publish its floor: {descriptions}");
            StringAssert.Contains(descriptions, "balanced");
        }

        [TestMethod]
        public void Explanation_NoAnnotationPromisesATreatmentThatIsNotImplemented()
        {
            // The UI must not promise what the engine cannot bid.  Every one of these is a
            // documented gap in the class summary of Cappelletti.
            var forbidden = new[] { "Lebensohl", "slam", "Slam", "transfer", "Transfer", "Rubensohl", "Brozel", "DONT", "Landy" };
            foreach (var hand in new[] { OneSuitedSpades, BothMajors, HeartsAndClubs, SpadesAndDiamonds, BothMinors, Balanced16, Bust })
            {
                var details = ChosenDetails(hand, "1NT", Std);
                var text = string.Join("; ", details.Annotations.Select(a => a.Text));
                foreach (var word in forbidden)
                {
                    Assert.IsFalse(text.Contains(word),
                        $"the explanation for {details.Call} promises '{word}', which is not implemented: {text}");
                }
            }
        }

        [TestMethod]
        public void Explanation_ModifiedVariantNamesItselfDistinctly()
        {
            var std = AnnotationsOf(BothMajors, "1NT", Std);
            var mod = AnnotationsOf(BothMajors, "1NT", Mod);
            StringAssert.Contains(std, UserText.Cappelletti);
            StringAssert.Contains(mod, UserText.ModifiedCappelletti);
            Assert.AreNotEqual(std, mod, "both variants publish the same convention name to the opponents");
        }

        // ══════════════════════════════════════════════════════════════════════
        // J. Regressions: nothing else changes
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("AQJ987.62.54.432")]
        [DataRow("KQJ98.AQ987.5.43")]
        [DataRow("62.KQ5.54.AKQJ98")]
        [DataRow("KQJ9.AQT.KJ9.T87")]
        [DataRow("8762.5432.54.432")]
        [DataRow("62.5.AQJ98.KQJ98")]
        public void Regression_NonTriggerAuctionsAreUnaffectedByTheConvention(string hand)
        {
            // Over a suit opening the natural overcall ladder must give the identical answer
            // with the convention configured and not configured.  Only auctions in which East
            // is the seat to act are usable here, since the fixture hand sits at position 2:
            // East acts after one call and again after five, so those are the only two shapes
            // usable with a single fixture hand at position 2.  If this arm were ever green
            // only because both sides threw, the IsFalse guard below would catch it.
            foreach (var auction in new[] { "1H", "1S", "1C", "1D", "1H Pass 1S Pass Pass" })
            {
                var off = Bid("N", 2, hand, auction, null);
                var on = Bid("N", 2, hand, auction, Std);
                Assert.IsFalse(off.StartsWith("EX", StringComparison.Ordinal), $"baseline threw for '{auction}'");
                Assert.AreEqual(off, on,
                    $"configuring Cappelletti changed the call in the non-trigger auction '{auction}'");
            }
        }

        [TestMethod]
        [DataRow("AQJ987.62.54.432")]
        [DataRow("KQJ98.AQ987.5.43")]
        [DataRow("62.KQ5.54.AKQJ98")]
        [DataRow("KQJ9.AQT.KJ9.T87")]
        [DataRow("8762.5432.54.432")]
        [DataRow("62.5.AQJ98.KQJ98")]
        [DataRow("AKQJ9.AKQ98.5.43")]
        public void Regression_OpeningPositionIsUnaffectedByTheConvention(string hand)
        {
            // The convention hooks into the overcall ladder only, so the opening bid of the
            // dealer must be identical either way.  This is the arm that would catch
            // Cappelletti leaking into the opening position.
            Assert.AreEqual(Bid("N", 1, hand, "", null), Bid("N", 1, hand, "", Std),
                "configuring Cappelletti changed the opening bid");

            // And the gate itself must be closed for the opener, whatever it opened.
            var ps = NextToAct("N", 1, hand, "", Std);
            Assert.AreEqual(PositionRole.Opener, ps.Role);
            Assert.IsFalse(Cappelletti.AppliesAt(ps), "Cappelletti claimed the opening position");
        }

        [TestMethod]
        public void Regression_ResponsesToOurOwnOpeningAreUnaffected()
        {
            // Partner opened, so we are the Responder and the opponents hold no 1NT.  The
            // convention must not reach a response to our own side's opening bid.
            const string opener = "AKQJ9.AKQ98.5.43";   // North opens a suit, not 1NT
            var opening = Bid("N", 1, opener, "", Std);
            // East passes so that South - partner of the opener - is the seat to act.
            var auction = $"{opening} Pass";
            Assert.AreNotEqual("1NT", opening, "the fixture opener bid 1NT, so this arm would hit the trigger");

            foreach (var responder in new[] { OneSuitedSpades, BothMajors, Balanced16, Bust, BothMinors })
            {
                // South is North's partner, so it is the Responder; East would be the
                // overcaller and is covered by the non-trigger sweep above.
                var ps = NextToAct("N", 3, responder, auction, Std);
                Assert.AreEqual(Direction.S, ps.Direction);
                Assert.AreEqual(PositionRole.Responder, ps.Role);
                Assert.IsFalse(Cappelletti.AppliesAt(ps), $"Cappelletti fired as responder to '{opening}'");
                Assert.AreEqual(Bid("N", 3, responder, auction, null),
                                Bid("N", 3, responder, auction, Std),
                                $"the response to partner's '{opening}' changed");
            }
        }

        [TestMethod]
        public void Regression_NaturalStructureIsStillReachableWhenTheConventionIsOff()
        {
            // The convention must not become the only way to reach these calls.  With no
            // conventions configured, the both-minors hand bids natural diamonds and the
            // balanced 16-count has no double available.
            Assert.AreEqual("2D", Overcall(BothMinors, conventions: null));
            Assert.AreEqual("Pass", Overcall(Balanced16, conventions: null));
            Assert.AreNotEqual(Overcall(BothMinors, conventions: null), Overcall(BothMinors, conventions: Std));
        }

        [TestMethod]
        public void Regression_TurningTheConventionOnNeverRemovesACall()
        {
            // Adding Cappelletti re-registers 2C-2NT and Double ahead of the natural ladder.
            // Every one of those denominations must still be available to the seat, so the
            // convention can only change a meaning, never shrink the menu.
            var psOff = NextToAct("N", 2, Bust, "1NT", null);
            var psOn = NextToAct("N", 2, Bust, "1NT", Std);
            var menuOff = psOff.GetPositionCalls().Keys.Select(c => c.ToString()).ToHashSet();
            var menuOn = psOn.GetPositionCalls().Keys.Select(c => c.ToString()).ToHashSet();

            foreach (var call in menuOff)
            {
                CollectionAssert.Contains(menuOn.ToList(), call,
                    $"configuring Cappelletti removed {call} from the overcaller's menu");
            }
        }

        [TestMethod]
        public void Regression_ExistingSuiteHandsStillBidTheSameWithoutConventions()
        {
            // Board 127 and board 132 are pinned by other suites; restated here so that a
            // change to the shared plumbing (Game/PairState/BiddingState) that breaks them
            // fails in this file too, next to the code that caused it.
            Assert.AreEqual("Pass", BridgeBidder.SuggestBid("W:- 9765.K842.Q.QJT2 - -", "EW",
                "1D Pass 1H 2D Pass Pass 2NT 3D Pass", Sys, Sys));
            Assert.AreEqual("4S", BridgeBidder.SuggestBid("W:KQ86.AQ84.K5.QT9 - - -", "All",
                "1NT 2D 2S 3H", Sys, Sys));
        }
    }
}

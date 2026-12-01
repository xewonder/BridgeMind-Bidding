using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBidding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TestBridgeBidder
{
    /// <summary>
    /// The TRIGGER SCOPE of Cappelletti / Modified Cappelletti, and the three fundamental
    /// positions that sit just outside it: a passed hand, opponent interference over one of our
    /// Cappelletti calls, and a 1NT the opponents have doubled or redoubled.
    ///
    /// The property under test is not "which bid comes back" - it is HONESTY.  A partnership that
    /// configured the convention must be able to tell, from the call the engine returns, whether
    /// that call is a Cappelletti agreement or a natural answer produced in a position the
    /// convention does not cover.  Every expected value here is MEASURED from the engine.
    ///
    /// Companion to <see cref="CappellettiTests"/>, which pins the calls inside the agreement.
    /// </summary>
    [TestClass]
    public class CappellettiScopeTests
    {
        private const string Std = "Cappelletti";
        private const string Mod = "ModifiedCappelletti";
        private const string Sys = "TwoOverOneGameForce";
        private const string Precision = "PrecisionClub";

        // ── Fixture hands, the same measured ones CappellettiTests uses ─────────
        private const string OneSuitedSpades = "AQJ987.62.54.432";     // 7 HCP, 6 spades
        private const string OneSuitedHearts = "632.AQJ987.54.43";     // 7 HCP, 6 hearts
        private const string HeartsAndClubs = "6.AQJ98.73.KQJ98";      // 13 HCP, 5 hearts 5 clubs
        private const string BothMajors = "KQJ98.AQ987.5.43";          // 12 HCP, 5-5 majors
        private const string Balanced16 = "KQJ9.AQT.KJ9.T87";          // 16 HCP, 4-3-3-3
        private const string Advancer = "KJ98.987.5432.76";            // 4 HCP, 4 spades 3 hearts
        private const string AdvancerBust = "8762.5432.54.432";        // 0 HCP
        private const string Bust = "8762.5432.54.432";                // 0 HCP
        private const string BothMinors = "62.5.AQJ98.KQJ98";          // 13 HCP, 5-5 minors

        private static string Deal(string dealer, int pos, string hand)
        {
            var slots = new[] { "-", "-", "-", "-" };
            slots[pos - 1] = hand;
            return dealer + ":" + string.Join(" ", slots);
        }

        private static Game GameFor(string dealer, int pos, string hand, string auction,
                                    string conventions, string system = Sys)
        {
            var game = Game.Parse(Deal(dealer, pos, hand), "None");
            game.BidSystemNS = system;
            game.BidSystemEW = system;
            game.ConventionsNS = conventions;
            game.ConventionsEW = conventions;
            game.ParseAuction(auction);
            return game;
        }

        private static PositionState NextToAct(string dealer, int pos, string hand, string auction,
                                               string conventions, string system = Sys) =>
            new BiddingState(GameFor(dealer, pos, hand, auction, conventions, system)).NextToAct;

        private static CallDetails Chosen(string dealer, int pos, string hand, string auction,
                                          string conventions, string system = Sys) =>
            BridgeBidder.SuggestCall(GameFor(dealer, pos, hand, auction, conventions, system));

        /// <summary>The named gap the engine stamped on the call it actually chose.</summary>
        private static string GapOf(string dealer, int pos, string hand, string auction,
                                    string conventions, string system = Sys) =>
            Cappelletti.GapNameOf(Chosen(dealer, pos, hand, auction, conventions, system));

        private static string BidOf(string dealer, int pos, string hand, string auction,
                                    string conventions, string system = Sys) =>
            Chosen(dealer, pos, hand, auction, conventions, system).Call.ToString();

        // ══════════════════════════════════════════════════════════════════════
        // A. The trigger scope is explicit, published, and is the gate itself
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Scope_IsPublishedAsDataNotOnlyAsProse()
        {
            // A consumer must be able to read the scope instead of inferring it from the absence
            // of a rule.  Seven conditions, in the order EvaluateTrigger evaluates them.
            Assert.AreEqual(7, Cappelletti.TriggerConditions.Length,
                "the published trigger-condition list changed length; keep it a projection of EvaluateTrigger");
            Assert.IsTrue(Cappelletti.TriggerConditions[0].Contains("PlaysCappellettiFamily"),
                "the first published condition is not the convention check the gate performs first");
            Assert.IsTrue(Cappelletti.TriggerConditions.All(c => !string.IsNullOrWhiteSpace(c)));

            Assert.AreEqual(4, Cappelletti.TriggersOn.Length,
                "the two passed-hand seats are published as triggers when the toggle is agreed; the " +
                "list must stay a projection of the gate");
            Assert.IsTrue(Cappelletti.DoesNotTriggerOn.Length >= 6,
                "the negative side of the scope is what stops a consumer over-reading the convention");
        }

        [TestMethod]
        public void Scope_ExplicitlyExcludesTheAuctionsItMustNotBeExtendedTo()
        {
            // Item 2 of the reported gaps has to be DEFINED, not left ambiguous: a 1NT overcall,
            // a 2NT opening and a strong-club opening are none of them triggers, and the scope
            // says so in words a front end can render.
            var excluded = string.Join(" | ", Cappelletti.DoesNotTriggerOn);
            StringAssert.Contains(excluded, "1NT OVERCALL");
            StringAssert.Contains(excluded, "2NT opening");
            StringAssert.Contains(excluded, "strong-club");
            StringAssert.Contains(excluded, "doubled or redoubled");
            StringAssert.Contains(excluded, "passed hand");
        }

        [TestMethod]
        [DataRow("2NT", DisplayName = "a 2NT opening is not a trigger")]
        [DataRow("1C", DisplayName = "a strong-club opening is not a trigger")]
        [DataRow("1H", DisplayName = "a suit opening is not a trigger")]
        public void Scope_ANonOneNotrumpOpeningIsReportedAsOutsideTheAgreement(string auction)
        {
            var ps = NextToAct("N", 2, BothMajors, auction, Std);
            var evaluation = Cappelletti.EvaluateTrigger(ps);

            Assert.AreEqual(PositionRole.Overcaller, ps.Role);
            Assert.IsFalse(evaluation.Applies, "Cappelletti fired over " + auction);
            Assert.AreEqual(Cappelletti.GapNonOneNotrumpOpening, evaluation.Reason,
                "the engine does not name the scope condition that excluded " + auction);

            // A scope statement, not a near miss: nothing is stamped on the call, because a
            // Cappelletti caveat on every suit overcall would hide the caveats that matter.
            Assert.IsNull(evaluation.Gap, "a non-1NT opening must not be reported as a near miss");
            Assert.IsNull(Cappelletti.GapNameOf(Chosen("N", 2, BothMajors, auction, Std)),
                "the call over " + auction + " was stamped with a Cappelletti caveat");
        }

        [TestMethod]
        public void Scope_AOneNotrumpOvercallByAnOpponentIsNotATrigger()
        {
            // North opened 1D; South's 1NT is an OVERCALL of our partner's... no: West is the
            // overcaller of North's 1D and South's 1NT is the opponents' overcall.  Either way
            // the OPENING bid is 1D, and that is the condition the gate reads.
            var ps = NextToAct("N", 4, BothMajors, "1D Pass 1NT", Std);
            var evaluation = Cappelletti.EvaluateTrigger(ps);

            Assert.AreEqual(PositionRole.Overcaller, ps.Role);
            Assert.AreEqual(1, ps.RoleRound, "this seat would otherwise be a live trigger position");
            Assert.IsFalse(evaluation.Applies, "Cappelletti fired over an opponent's 1NT overcall");
            Assert.AreEqual(Cappelletti.GapNonOneNotrumpOpening, evaluation.Reason);
            Assert.IsNull(evaluation.Gap);

            // The engine answers naturally and does NOT pretend the convention was in force.
            Assert.AreEqual("2S", BidOf("N", 4, BothMajors, "1D Pass 1NT", Std),
                "the natural 5-5 major overcall changed");
            Assert.IsNull(Cappelletti.GapNameOf(Chosen("N", 4, BothMajors, "1D Pass 1NT", Std)));
        }

        [TestMethod]
        [DataRow("N", 2, "1NT", DisplayName = "direct seat, dealer North")]
        [DataRow("E", 2, "1NT", DisplayName = "direct seat, dealer East")]
        [DataRow("S", 2, "1NT", DisplayName = "direct seat, dealer South")]
        [DataRow("W", 2, "1NT", DisplayName = "direct seat, dealer West")]
        [DataRow("N", 4, "1NT Pass Pass", DisplayName = "balancing seat by an unpassed hand")]
        public void Scope_TheTriggerFiresAndReportsNoGap(string dealer, int seat, string auction)
        {
            var ps = NextToAct(dealer, seat, BothMajors, auction, Std);
            var evaluation = Cappelletti.EvaluateTrigger(ps);

            Assert.IsTrue(evaluation.Applies, "the gate did not fire for " + auction);
            Assert.IsNull(evaluation.Gap, "an applicable position reported a gap");
            Assert.IsFalse(evaluation.IsNearMiss);
            Assert.IsTrue(Cappelletti.AppliesAt(ps), "AppliesAt disagrees with EvaluateTrigger");
            Assert.IsNull(Cappelletti.OutsideTriggerGap(ps));
            Assert.IsNull(Cappelletti.GapNameOf(Chosen(dealer, seat, BothMajors, auction, Std)),
                "a call inside the agreement was stamped as outside it");
        }

        [TestMethod]
        public void Scope_TheRegistryPublishesTheEngineGapListVerbatim()
        {
            // Both sides read ONE definition.  A gap the engine reports but the registry does not
            // publish - or the reverse - is exactly the drift this arm exists to catch.
            foreach (var id in new[] { Std, Mod })
            {
                CollectionAssert.AreEqual(
                    Cappelletti.ReportedGaps.ToList(),
                    BiddingIdentifiers.UnsupportedContinuationsForConvention(id).ToList(),
                    id + ": the published gap list is not Cappelletti.ReportedGaps, in order");
            }

            Assert.AreEqual(2, Cappelletti.ReportedGaps.Length,
                "the gap count changed; every entry must still be a real position or a real scope statement");
            Assert.AreEqual(2, Cappelletti.ReportedGaps.Distinct(StringComparer.Ordinal).Count(),
                "two published gaps are the same string");
        }

        [TestMethod]
        public void Scope_EveryPublishedGapIsClassifiedExactlyOnce()
        {
            // The three classifications are what let a consumer know whether a gap can ever be
            // stamped on a call, is a scope statement, or names an unimplemented continuation.
            // A gap in none of them would be published but unreachable; a gap in two would be
            // reported inconsistently.
            var classified = Cappelletti.StampedGaps
                .Concat(Cappelletti.ScopeGaps)
                .Concat(Cappelletti.ContinuationGaps)
                .ToList();

            CollectionAssert.AreEquivalent(Cappelletti.ReportedGaps.ToList(), classified,
                "the gap classifications do not partition ReportedGaps exactly");
            Assert.AreEqual(classified.Count, classified.Distinct(StringComparer.Ordinal).Count(),
                "a gap is classified in more than one bucket");

            // Since the fundamentals were implemented the engine stamps NOTHING: every position it
            // can reach is modelled, so GapNameOf has no gap left to read back.  A gap reappearing
            // here means a position was moved out of ModelledPositions without this arm being told.
            Assert.AreEqual(0, Cappelletti.StampedGaps.Length,
                "a gap is stamped on a call again; the position belongs in ModelledPositions or this " +
                "arm must say why it cannot be");
            CollectionAssert.Contains(Cappelletti.ScopeGaps.ToList(), Cappelletti.GapNonOneNotrumpOpening);
            CollectionAssert.Contains(Cappelletti.ContinuationGaps.ToList(), Cappelletti.GapAdvancedContinuations);
        }

        [TestMethod]
        public void Scope_TriggerScopeIsPublishedForBothVariantsAndNothingElse()
        {
            foreach (var id in new[] { Std, Mod })
            {
                var scope = BiddingIdentifiers.TriggerScopeForConvention(id);
                Assert.IsNotNull(scope, id + " publishes no trigger scope");
                CollectionAssert.AreEqual(Cappelletti.TriggerConditions.ToList(), scope.Conditions.ToList());
                CollectionAssert.AreEqual(Cappelletti.TriggersOn.ToList(), scope.TriggersOn.ToList());
                CollectionAssert.AreEqual(Cappelletti.DoesNotTriggerOn.ToList(), scope.DoesNotTriggerOn.ToList());
                StringAssert.Contains(scope.EvaluatedBy, "EvaluateTrigger",
                    "the published scope does not name the gate that enforces it");
            }

            Assert.IsNull(BiddingIdentifiers.TriggerScopeForConvention("Stayman"),
                "an unknown convention was given a trigger scope");
            Assert.IsNull(BiddingIdentifiers.TriggerScopeForConvention(null));
        }

        // ══════════════════════════════════════════════════════════════════════
        // B. Capability: `support` is derived from the engine, not a constant
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Capability_SupportIsAFunctionOfTheReportedGaps()
        {
            // The invariant that makes `support` a discriminating signal: Full if and only if the
            // engine reports no gaps.  Asserted across every published identifier on both axes,
            // so hard-coding either value reddens here.
            var systems = BiddingIdentifiers.SelectableSystems
                .Select(id => (Id: id, Support: BiddingIdentifiers.SupportForSystem(id),
                               Gaps: BiddingIdentifiers.UnsupportedContinuationsForSystem(id)));
            var conventions = BiddingIdentifiers.Conventions
                .Select(BiddingIdentifiers.CanonicalConvention)
                .Distinct(StringComparer.Ordinal)
                .Select(id => (Id: id, Support: BiddingIdentifiers.SupportForConvention(id),
                               Gaps: BiddingIdentifiers.UnsupportedContinuationsForConvention(id)));

            foreach (var entry in systems.Concat(conventions))
            {
                var expected = entry.Gaps.Length == 0 ? BiddingSupport.Full : BiddingSupport.Partial;
                Assert.AreEqual(expected, entry.Support,
                    entry.Id + " reports " + entry.Gaps.Length + " gaps but support is " + entry.Support);
            }

            // And the two ends of the scale are both actually reachable, otherwise the invariant
            // above could hold for a value that never varies - which is precisely the defect this
            // replaces.  An identifier the engine reports NO gaps for must come back Full, so a
            // hard-coded Partial reddens here.
            Assert.AreEqual(BiddingSupport.Full, BiddingIdentifiers.SupportForSystem(BiddingIdentifiers.TwoOverOneGameForce));
            Assert.AreEqual(BiddingSupport.Partial, BiddingIdentifiers.SupportForSystem(BiddingIdentifiers.PrecisionClub));
            Assert.AreEqual(BiddingSupport.Partial, BiddingIdentifiers.SupportForConvention(Std));
            Assert.AreEqual(BiddingSupport.Partial, BiddingIdentifiers.SupportForConvention(Mod));
            Assert.AreEqual(BiddingSupport.Full, BiddingIdentifiers.SupportForSystem("NotASystem"),
                "support for a gap-free identifier is not Full, so it is still a constant");
            Assert.AreEqual(BiddingSupport.Full, BiddingIdentifiers.SupportForConvention("NotAConvention"),
                "support for a gap-free identifier is not Full, so it is still a constant");
        }

        [TestMethod]
        public void Capability_TheSystemAndConventionGapListsComeFromTheEngine()
        {
            CollectionAssert.AreEqual(PrecisionClub.ReportedGaps.ToList(),
                BiddingIdentifiers.UnsupportedContinuationsForSystem(BiddingIdentifiers.PrecisionClub).ToList(),
                "the published Precision gap list is not PrecisionClub.ReportedGaps");
            CollectionAssert.AreEqual(Cappelletti.ReportedGaps.ToList(),
                BiddingIdentifiers.UnsupportedContinuationsForConvention(Std).ToList(),
                "the published Cappelletti gap list is not Cappelletti.ReportedGaps");
            Assert.AreEqual(0, BiddingIdentifiers.UnsupportedContinuationsForSystem(BiddingIdentifiers.TwoOverOneGameForce).Length);
            Assert.AreEqual(0, BiddingIdentifiers.UnsupportedContinuationsForConvention("NotAConvention").Length);
        }

        // ══════════════════════════════════════════════════════════════════════
        // C. FUNDAMENTAL 1 - the PASSED HAND is modelled, both ways
        //
        // These were the PassedHand_* GAP probes.  The positions are no longer holes: with the
        // CappellettiAfterPass agreement on they take the artificial rungs (with a takeout double
        // and no penalty rung), and with it off - the default - the natural ladder governs and the
        // call says so.  Both are modelled answers, so both assert a POSITION NAME and no gap.
        // Every expected value below is measured from the engine.
        // ══════════════════════════════════════════════════════════════════════

        private const string On = Std + "," + AfterPass;
        private const string OnMod = Mod + "," + AfterPass;
        private const string AfterPass = "CappellettiAfterPass";
        private const string PassedBalancing = "Pass 1NT Pass Pass";

        [TestMethod]
        [DataRow(Std, "AQJ987.62.54.432", "2C", DisplayName = "standard: six spades -> the one-suited 2C")]
        [DataRow(Mod, "AQJ987.62.54.432", "2D", DisplayName = "modified: six spades -> the one-suited 2D")]
        [DataRow(Std, "KQJ98.AQ987.5.43", "2D", DisplayName = "standard: 5-5 majors -> 2D")]
        [DataRow(Mod, "KQJ98.AQ987.5.43", "2C", DisplayName = "modified: 5-5 majors -> 2C")]
        [DataRow(Std, "6.AQJ98.73.KQJ98", "2H", DisplayName = "standard: hearts and a minor -> 2H")]
        [DataRow(Mod, "6.AQJ98.73.KQJ98", "2H", DisplayName = "modified: hearts and a minor -> 2H")]
        [DataRow(Std, "AQJ98.62.KQJ98.4", "2S", DisplayName = "standard: spades and a minor -> 2S")]
        [DataRow(Std, "62.5.AQJ98.KQJ98", "2NT", DisplayName = "standard: 5-5 minors -> 2NT")]
        [DataRow(Mod, "62.5.AQJ98.KQJ98", "2NT", DisplayName = "modified: 5-5 minors -> 2NT")]
        public void PassedHand_AgreementOnAppliesTheRungsOfItsOwnVariant(string conventions, string hand, string expected)
        {
            // The rungs apply "split by variant exactly as for an unpassed hand": the same hand
            // that bids 2C in the direct seat bids 2C here, and the modified swap still moves only
            // the two ambiguous denominations.
            var withToggle = conventions + "," + AfterPass;
            Assert.IsTrue(Cappelletti.AppliesAt(NextToAct("W", 1, hand, PassedBalancing, withToggle)),
                $"the trigger did not fire for a passed hand with {AfterPass} agreed ({conventions})");
            Assert.AreEqual(Cappelletti.PositionPassedHand,
                Cappelletti.PositionOf(NextToAct("W", 1, hand, PassedBalancing, withToggle)));
            Assert.IsNull(Cappelletti.GapNameOf(Chosen("W", 1, hand, PassedBalancing, withToggle)),
                "a passed hand inside the agreement was stamped as a gap");
            Assert.AreEqual(expected, BidOf("W", 1, hand, PassedBalancing, withToggle),
                $"the passed hand did not show {hand} with {expected}");
        }

        [TestMethod]
        [DataRow(On, "AQJ987.62.54.432", "2C", DisplayName = "standard: six spades -> 2C, not a double")]
        [DataRow(OnMod, "AQJ987.62.54.432", "2D", DisplayName = "modified: six spades -> 2D, not a double")]
        [DataRow(On, "KQJ98.AQ987.5.43", "2D", DisplayName = "standard: 5-5 majors -> 2D, not a double")]
        [DataRow(OnMod, "KQJ98.AQ987.5.43", "2C", DisplayName = "modified: 5-5 majors -> 2C, not a double")]
        [DataRow(On, "6.AQJ98.73.KQJ98", "2H", DisplayName = "standard: hearts and a minor -> 2H")]
        [DataRow(On, "62.5.AQJ98.KQJ98", "2NT", DisplayName = "standard: 5-5 minors -> 2NT")]
        public void PassedHand_AgreementOnStillDescribesTheHandBeforeDoubling(string conventions, string hand, string expected)
        {
            // A shaped hand describes itself with its rung; the takeout double is what is left for
            // the hands that have no rung, which is the whole point of keeping the rungs on.
            Assert.AreEqual(expected, BidOf("W", 1, hand, PassedBalancing, conventions));
        }

        [TestMethod]
        [DataRow(On, DisplayName = "standard Cappelletti")]
        [DataRow(OnMod, DisplayName = "modified Cappelletti")]
        public void PassedHand_AgreementOnDoubleIsTakeoutAndNeverAValuesDouble(string conventions)
        {
            // The principled difference: the pass already denied opening values, so the penalty
            // rung is not offered and the double is takeout-oriented.  Asserted on the text the
            // engine publishes AND on the shape it promises, because an annotation alone could
            // claim takeout while the rule still demanded a balanced 15+.
            var details = Chosen("W", 1, Balanced16, PassedBalancing, conventions);
            Assert.AreEqual("X", details.Call.ToString(), "the passed hand's takeout double was not bid");
            var text = string.Join(" | ", details.Annotations.Select(a => a.Text));
            StringAssert.Contains(text, UserText.CappellettiAfterPassTakenout,
                "the passed hand's double does not say it is takeout: " + text);
            Assert.IsFalse(text.Contains(UserText.CappellettiPenalty),
                "a passed hand was offered the penalty rung: " + text);
            Assert.IsNull(Cappelletti.GapNameOf(details));

            // The same hand, the same seat, the two agreements: unpassed it doubles for PENALTY,
            // passed it doubles for TAKEOUT.  That contrast is the whole principled difference, and
            // it is measured on the text the engine publishes for the call it actually chose.
            var unpassed = Chosen("N", 2, Balanced16, "1NT", conventions.Replace("," + AfterPass, ""));
            Assert.AreEqual("X", unpassed.Call.ToString(), "the unpassed penalty double moved");
            var unpassedText = string.Join(" | ", unpassed.Annotations.Select(a => a.Text));
            StringAssert.Contains(unpassedText, UserText.CappellettiPenalty,
                "the unpassed hand's double no longer claims penalty, so this arm compares nothing: " + unpassedText);

            // And a hand the penalty rung would refuse - a singleton, so not balanced - still has the
            // takeout double available, which is what "never a values double" buys the pair.
            var menu = NextToAct("W", 1, HeartsAndClubs, PassedBalancing, conventions)
                .GetPositionCalls().Keys.Select(c => c.ToString()).ToList();
            CollectionAssert.Contains(menu, "X",
                "the passed hand's double is gated on a balanced hand, so it is still a values double");

            // No call in this position may claim the penalty meaning.
            foreach (var hand in new[] { Balanced16, HeartsAndClubs, OneSuitedSpades, Advancer, Bust })
            {
                var d = Chosen("W", 1, hand, PassedBalancing, conventions);
                var t = string.Join(" | ", d.Annotations.Select(a => a.Text));
                Assert.IsFalse(t.Contains(UserText.CappellettiPenalty),
                    "a passed hand was offered the penalty rung: " + t);
            }
        }

        [TestMethod]
        public void PassedHand_AgreementOffIsModelledAndAnnotatedAsASeparateAgreement()
        {
            // The default.  The natural/competitive ladder governs, the call says the agreement is
            // off for a passed hand, and - because that IS an agreement - it is NOT a gap: the
            // position moved out of ReportedGaps and into ModelledPositions.
            var ps = NextToAct("W", 1, OneSuitedSpades, PassedBalancing, Std);
            Assert.AreEqual(2, ps.RoleRound, "the enforcing condition moved; this arm is now untested");
            Assert.IsTrue(ps.IsPassedHand);
            Assert.IsFalse(Cappelletti.AppliesAt(ps),
                "the artificial rungs fired for a passed hand that never agreed them");
            Assert.AreEqual(Cappelletti.PositionPassedHandAgreementOff, Cappelletti.PositionOf(ps),
                "the agreement-off passed hand is not reported as a modelled position");
            Assert.IsNull(Cappelletti.EvaluateTrigger(ps).Gap,
                "the agreement-off passed hand is still reported as a gap");

            var details = Chosen("W", 1, OneSuitedSpades, PassedBalancing, Std);
            Assert.IsNotNull(details.Call, "the engine refused to bid a passed hand");
            Assert.AreEqual(Cappelletti.PositionPassedHandAgreementOff, Cappelletti.PositionOf(ps));
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "a modelled answer was stamped with the unsupported-gap prefix");

            var note = details.Annotations.Single(a =>
                a.Text.StartsWith(UserText.CappellettiAfterPassOff, StringComparison.Ordinal));
            Assert.AreEqual(CallAnnotation.AnnotationType.Convention, note.Type);
            StringAssert.Contains(note.Text, AfterPass,
                "the note does not name the agreement that is off");
        }

        [TestMethod]
        [DataRow("AQJ987.62.54.432", "Pass")]
        [DataRow("KQJ98.AQ987.5.43", "Pass")]
        [DataRow("KQJ9.AQT.KJ9.T87", "Pass")]
        [DataRow("62.5.AQJ98.KQJ98", "Pass")]
        [DataRow("8762.5432.54.432", "Pass")]
        [DataRow("632.AQJ987.54.43", "Pass")]
        public void PassedHand_AgreementOffAnswersExactlyAsIfNoConventionWereConfigured(string hand, string expected)
        {
            // THE negative arm.  The default must change nothing: a pair that selected Cappelletti
            // but never agreed the passed-hand toggle gets the identical call to a pair with no
            // convention at all, so every request that does not send the token stays byte-identical.
            Assert.AreEqual(BidOf("W", 1, hand, PassedBalancing, null),
                            BidOf("W", 1, hand, PassedBalancing, Std),
                "the agreement-off passed hand changed the call for " + hand);

            // And the equality is pinned to an ABSOLUTE value, not only to a relation.  The
            // competitive ladder passes all six of these hands; the OVERCALL ladder would bid
            // 2S/2D/2H for several of them.  Asserting only the relation above stays green if BOTH
            // routes are sent to the same wrong ladder, which is exactly the dispatcher defect the
            // mutation plant on LCStandard.GetPositionCalls looks for.
            Assert.AreEqual(expected, BidOf("W", 1, hand, PassedBalancing, Std),
                "the agreement-off passed hand no longer answers from the competitive ladder: " + hand);
            Assert.AreEqual(expected, BidOf("W", 1, hand, PassedBalancing, null),
                "the no-convention baseline moved, so the comparison above proves nothing: " + hand);
        }

        [TestMethod]
        public void PassedHand_AgreementOffDoesNotLeakIntoTheUnpassedSeats()
        {
            // Switching the toggle on must not disturb a seat that never passed, and switching it
            // off must not disturb the trigger.  The unpassed answers are identical with and
            // without the token.
            foreach (var conventions in new[] { Std, Mod })
            {
                foreach (var hand in new[] { OneSuitedSpades, BothMajors, Balanced16, HeartsAndClubs, BothMinors, Bust })
                {
                    Assert.AreEqual(BidOf("N", 2, hand, "1NT", conventions),
                                    BidOf("N", 2, hand, "1NT", conventions + "," + AfterPass),
                        $"the toggle changed the direct-seat answer for {conventions} / {hand}");
                    Assert.AreEqual(BidOf("N", 4, hand, "1NT Pass Pass", conventions),
                                    BidOf("N", 4, hand, "1NT Pass Pass", conventions + "," + AfterPass),
                        $"the toggle changed the balancing-seat answer for {conventions} / {hand}");
                }
            }
        }

        [TestMethod]
        [DataRow(On, DisplayName = "standard Cappelletti")]
        [DataRow(OnMod, DisplayName = "modified Cappelletti")]
        public void PassedHand_AgreementOnStillAnswersEveryHandLegally(string conventions)
        {
            // The engine must never refuse to bid.  A passed hand has fewer values to work with, so
            // the sweep is deliberately weighted with busts and shapeless hands.
            foreach (var hand in new[] { Bust, Advancer, Balanced16, OneSuitedSpades, HeartsAndClubs, "8762.5432.54.432" })
            {
                var details = Chosen("W", 1, hand, PassedBalancing, conventions);
                Assert.IsNotNull(details, "no call produced for " + hand);
                Assert.IsNotNull(details.Call, "no call produced for " + hand);
                Assert.IsNull(Cappelletti.GapNameOf(details),
                    "a passed hand inside the agreement was stamped as a gap for " + hand);
            }
        }

        [TestMethod]
        public void PassedHand_AsAdvancerItIsStillInsideTheAgreement()
        {
            // The passed-hand position is about the OVERCALLER's trigger, not about the partnership.
            // North passed, East overcalled 2C, South passed: North is a passed hand AND the
            // advancer, and the advance structure is exactly what applies.
            const string auction = "Pass 1NT 2C Pass";
            var ps = NextToAct("W", 1, OneSuitedSpades, auction, Std);

            Assert.AreEqual(PositionRole.Advancer, ps.Role);
            Assert.IsTrue(ps.IsPassedHand);
            Assert.IsFalse(Cappelletti.AppliesAt(ps), "the trigger is an overcaller's gate, not an advancer's");
            Assert.IsNull(Cappelletti.EvaluateTrigger(ps).Gap,
                "an advancer position must not be reported as a passed-hand gap");
            Assert.AreEqual(Cappelletti.PositionAdvanceOneSuited, Cappelletti.PositionOf(ps),
                "the advancer's position is not named");

            var details = Chosen("W", 1, OneSuitedSpades, auction, Std);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "the advancer's call was stamped as outside the agreement");
            Assert.AreEqual("2S", details.Call.ToString(),
                "six spades and 7 HCP must still show the five-card major at 0-10");
        }

        [TestMethod]
        public void PassedHand_PrecisionPairGetsTheSameToggleAndNoGap()
        {
            // A Precision pair that has also agreed Cappelletti gets the same fundamentals.  It used
            // to be told about two holes in this position; now the only statement left is the
            // agreement-off note, plus whatever Precision itself reports.
            var details = Chosen("W", 1, OneSuitedSpades, PassedBalancing, On, Precision);
            Assert.AreEqual(Cappelletti.PositionPassedHand,
                Cappelletti.PositionOf(NextToAct("W", 1, OneSuitedSpades, PassedBalancing, On, Precision)));
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "a passed hand inside the after-pass agreement was stamped as a Cappelletti gap");

            var off = Chosen("W", 1, OneSuitedSpades, PassedBalancing, Std, Precision);
            Assert.IsNull(Cappelletti.GapNameOf(off),
                "the agreement-off passed hand is still reported as a Cappelletti gap under Precision");
            Assert.IsTrue(off.Annotations.Any(a =>
                a.Text.StartsWith(UserText.CappellettiAfterPassOff, StringComparison.Ordinal)),
                "a Precision pair was not told the after-pass agreement is off");
        }

        // ══════════════════════════════════════════════════════════════════════
        // D. FUNDAMENTAL 2 - ordinary INTERFERENCE over our convention calls
        //
        // These were the Interference_* GAP probes.  Interference defence is part of the fundamental
        // agreement, so every reachable contested position now resolves to a rung and no gap is
        // stamped.  GapInterference is gone from the stampable set with it.
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("1NT 2C 2D", "AQJ987.62.54.432", "2S", DisplayName = "six spades over their clubs")]
        [DataRow("1NT 2D 2H", "AQJ987.62.54.432", "2S", DisplayName = "six spades over their hearts")]
        [DataRow("1NT 2C 2D", "AQJ98.62.KQJ98.4", "2S", DisplayName = "five spades with a second minor, 13 points")]
        public void Interference_NewSuitIsNaturalFiveCardAndNonForcing(string auction, string hand, string expected)
        {
            var details = Chosen("N", 4, hand, auction, Std);
            Assert.AreEqual(expected, details.Call.ToString(),
                "the natural suit answer over interference changed for " + auction);
            Assert.IsNull(Cappelletti.GapNameOf(details), "interference was still reported as a gap");
            Assert.AreEqual(Cappelletti.PositionAdvancerOverInterference, Cappelletti.PositionOf(
                NextToAct("N", 4, hand, auction, Std)));

            // Natural: the call publishes length in the denomination it names, which an artificial
            // rung of this family deliberately does not.
            var suit = ((Bid)details.Call).Suit.Value;
            Assert.IsTrue(details.ShowHand().Suits[suit].Shape?.Min >= 5,
                expected + " over interference promised no length in the suit bid, so it is not natural");

            // Non-forcing: the engine registers no force on it, so partner may pass.
            Assert.IsFalse(details.Properties?.Forcing1Round == true ||
                           details.Properties?.ForcingToGame == true,
                "a natural suit over interference was declared forcing");
        }

        [TestMethod]
        [DataRow("1NT 2D 2H", "KJ9.43.AQ98.KJ93", DisplayName = "short hearts, length elsewhere")]
        [DataRow("1NT 2C 2D", "AQ98.KJ98.4.9876", DisplayName = "short diamonds, no five-card suit")]
        public void Interference_DoubleIsTakeoutOfTheUnbidSuits(string auction, string hand)
        {
            var details = Chosen("N", 4, hand, auction, Std);
            Assert.AreEqual("X", details.Call.ToString(),
                "the takeout double was not offered in " + auction + " with " + hand);
            var text = string.Join(" | ", details.Annotations.Select(a => a.Text));
            StringAssert.Contains(text, UserText.CappellettiInterferenceTakeout,
                "the double does not say it is takeout: " + text);
            Assert.IsNull(Cappelletti.GapNameOf(details));

            // Short in THEIR suit - the shape that makes it a takeout rather than a values double.
            var contract = (Bid)NextToAct("N", 4, hand, auction, Std).BiddingState.Contract.Bid;
            var theirs = contract.Suit.Value;
            Assert.IsTrue(details.ShowHand().Suits[theirs].Shape?.Max <= 2,
                "the interference double published length in " + theirs + ", so it is not takeout");
        }

        [TestMethod]
        [DataRow("1NT 2C 2D", "KJ98.KQ98.532.AJ", "3D", DisplayName = "the relay, made in their suit")]
        [DataRow("1NT 2D 2H", "KJ98.AQ8.532.AK3", "3H", DisplayName = "the ask after both majors, in their suit")]
        public void Interference_CueBidOfTheirSuitIsTheAskTheyAgreedUncontested(string auction, string hand, string expected)
        {
            // "Cue-bid of their suit = the relay/ask the uncontested rung already defines, now made
            // in their suit."  The cue-bid is the CHEAPEST bid in their denomination above the
            // contract, which is exactly what the rungs below resolve.
            var details = Chosen("N", 4, hand, auction, Std);
            Assert.AreEqual(expected, details.Call.ToString(),
                "the cue-bid ask over " + auction + " changed");
            var text = string.Join(" | ", details.Annotations.Select(a => a.Text));
            StringAssert.Contains(text, UserText.CappellettiInterferenceCueAsk,
                "the cue-bid does not say it is the ask: " + text);
            Assert.IsTrue(details.Properties?.Forcing1Round == true,
                "the cue-bid ask is not forcing one round, so partner could pass it");
            Assert.IsNull(Cappelletti.GapNameOf(details));
        }

        [TestMethod]
        public void Interference_CueBidAboveTheThreeLevelIsNotOfferedAsAnAsk()
        {
            // A cue-bid at the four level is a slam move, and slam exploration stays an exclusion.
            // Asserted on the MENU, not only on the chosen call: the rung being offered at all is the
            // defect, and a hand that happens to prefer another call would hide it.
            var menu = NextToAct("N", 4, BothMajors, "1NT 2NT 3C", Std).GetPositionCalls();
            CollectionAssert.DoesNotContain(
                menu.Keys.Select(c => c.ToString()).ToList(), "4C",
                "a four-level cue-bid was offered as the relay/ask");
            var details = Chosen("N", 4, BothMajors, "1NT 2NT 3C", Std);
            Assert.IsNotNull(details.Call);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "the both-minors advance over interference is still reported as a gap");
            Assert.AreEqual(Cappelletti.PositionAdvancerOverInterference,
                Cappelletti.PositionOf(NextToAct("N", 4, BothMajors, "1NT 2NT 3C", Std)));
            // A three-level cue IS the relay and must stay offered.
            var cheap = NextToAct("N", 4, BothMajors, "1NT 2C 2D", Std).GetPositionCalls();
            CollectionAssert.Contains(cheap.Keys.Select(c => c.ToString()).ToList(), "3D",
                "the three-level cue-bid ask disappeared, so the arm above proves nothing");
        }

        [TestMethod]
        [DataRow("1NT 2C 2D", 4, DisplayName = "their bid over our one-suited call")]
        [DataRow("1NT 2D 2H", 4, DisplayName = "their bid over our both-majors call")]
        [DataRow("1NT 2H 2S", 4, DisplayName = "their bid over our hearts-and-a-minor")]
        [DataRow("1NT 2NT 3C", 4, DisplayName = "their bid over our both-minors 2NT")]
        [DataRow("1NT 2C X", 4, DisplayName = "their double of our one-suited call")]
        [DataRow("1NT 2C Pass 2D X", 2, DisplayName = "their double of our relay")]
        [DataRow("1NT 2C Pass 2D 3C", 2, DisplayName = "their bid over our relay")]
        public void Interference_PassMeansNothingToDescribeAndIsAlwaysAvailable(string auction, int seat)
        {
            var menu = NextToAct("N", seat, AdvancerBust, auction, Std).GetPositionCalls();
            Assert.IsTrue(menu.ContainsKey(Call.Pass), auction + ": no pass on a contested menu");
            Assert.IsNull(Cappelletti.GapNameOf(Chosen("N", seat, AdvancerBust, auction, Std)));
        }

        [TestMethod]
        public void Interference_NotrumpOverTheirBidIsANaturalCompetitiveInvite()
        {
            // 2NT keeps its natural meaning over interference - the rungs' artificial both-minors
            // and minor-ask meanings are not forced onto a contested auction.
            var ps = NextToAct("N", 4, "AQ9.KJT.9876.KJ4", "1NT 2C 2D", Std);
            var menu = ps.GetPositionCalls();
            Assert.IsTrue(menu.ContainsKey(Bid._2NT), "2NT is not offered over 1NT-2C-2D");
            var shown = menu[Bid._2NT].ShowHand();
            Assert.IsTrue(shown.IsBalanced == true, "the competitive 2NT does not publish a balanced hand");
            Assert.IsTrue((shown.Points?.Min ?? 0) >= 11,
                "the competitive 2NT publishes fewer than 11 points, so it is not an invitation");
        }

        [TestMethod]
        [DataRow("1NT 2C X", "KQJ98.AQ987.5.43", "XX", DisplayName = "advancer redoubles with values")]
        [DataRow("1NT 2C X", "AQJ987.62.54.432", "2S", DisplayName = "advancer with a suit and no values bids it")]
        [DataRow("1NT 2C Pass 2D X", "KQJ98.AQ987.5.43", "XX", DisplayName = "overcaller redoubles over the doubled relay")]
        public void Interference_AfterTheirDoubleRedoubleIsTenPlusAndTheConventionStaysOn(
            string auction, string hand, string expected)
        {
            // "A double does not delete an agreement": the redouble claims 10+, and the suits and the
            // ask keep their meanings.  A bust hand therefore never has to redouble.
            var details = Chosen("N", auction == "1NT 2C Pass 2D X" ? 2 : 4, hand, auction, Std);
            Assert.AreEqual(expected, details.Call.ToString(),
                auction + " with " + hand + " did not answer as the stays-on agreement");
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "a doubled convention call was still reported as a gap");

            if (expected == "XX")
            {
                var text = string.Join(" | ", details.Annotations.Select(a => a.Text));
                StringAssert.Contains(text, UserText.CappellettiRedoubleValues,
                    "the redouble does not publish 10+ values: " + text);
                
                var shown = details.ShowHand();
                Assert.IsTrue((shown.Points?.Min ?? shown.HighCardPoints?.Min ?? 0) >= 10,
                    "the redouble was bid by a hand below the agreed 10+");
            }
        }

        [TestMethod]
        [DataRow("1NT 2C X", "8762.5432.54.432", DisplayName = "a bust never redoubles for the pair")]
        [DataRow("1NT 2C Pass 2D X", "8762.5432.54.432", DisplayName = "nor does the overcaller with a bust")]
        public void Interference_RedoubleIsGatedOnValues(string auction, string hand)
        {
            var details = Chosen("N", auction.Contains("Pass") ? 2 : 4, hand, auction, Std);
            Assert.AreNotEqual("XX", details.Call.ToString(),
                "a bust redoubled, so the 10+ promise on the call is a lie");
        }

        [TestMethod]
        [DataRow("1NT 2C Pass 2D 3C", "AQJ987.62.54.432", "3S", DisplayName = "the overcaller names spades over their bid")]
        [DataRow("1NT 2C Pass 2D 2H", "AQJ987.62.54.432", "2S", DisplayName = "the overcaller names spades over their hearts")]
        [DataRow("1NT 2H Pass 2NT 3C", "6.AQJ98.KQJ98.43", "3D", DisplayName = "the minor ask answered in diamonds")]
        public void Interference_OvercallersRebidOverTheirInterferenceResolvesTheAsk(
            string auction, string hand, string expected)
        {
            var details = Chosen("N", 2, hand, auction, Std);
            Assert.AreEqual(expected, details.Call.ToString(),
                "the overcaller's contested rebid changed for " + auction);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "interference over our ask was still reported as a gap");
            Assert.AreEqual(Cappelletti.PositionOvercallerRebidOverInterference,
                Cappelletti.PositionOf(NextToAct("N", 2, hand, auction, Std)));
        }

        [TestMethod]
        public void Interference_UncontestedPositionsStillGetTheConventionAndNoAnnotation()
        {
            // The other direction of the same truth: a modelled contested position must not have
            // disturbed an uncontested one.  Every expected call is the measured uncontested answer.
            var cases = new[]
            {
                ("1NT 2C Pass 2D Pass", 2, OneSuitedSpades, "2S"),
                ("1NT 2H Pass 2NT Pass", 2, HeartsAndClubs, "3C"),
                ("1NT 2D Pass 2NT Pass", 2, BothMajors, "3H"),
                ("1NT 2C Pass", 4, Advancer, "2D"),
                ("1NT 2D Pass", 4, Advancer, "2S"),
            };
            foreach (var (auction, seat, hand, expected) in cases)
            {
                var details = Chosen("N", seat, hand, auction, Std);
                Assert.IsNull(Cappelletti.GapNameOf(details),
                    "an uncontested Cappelletti position was stamped as a gap: " + auction);
                Assert.AreEqual(expected, details.Call.ToString(),
                    "the uncontested answer changed for " + auction);
            }
        }

        [TestMethod]
        public void Interference_NoContestedPositionThrowsOrRefusesToBid()
        {
            // The engine must never refuse to bid, in either direction and whichever of their calls
            // arrives.  This sweep is what makes "remove GapInterference from the stampable set"
            // an evidenced claim rather than an assertion.
            var auctions = new[]
            {
                ("N", "1NT 2C 2D", 4, Advancer),
                ("N", "1NT 2C 2D", 4, AdvancerBust),
                ("N", "1NT 2C X", 4, Advancer),
                ("N", "1NT 2D 2H", 4, Advancer),
                ("N", "1NT 2H 2S", 4, Advancer),
                ("N", "1NT 2S 2NT", 4, Advancer),
                ("N", "1NT 2NT 3C", 4, Advancer),
                ("N", "1NT 2C Pass 2D X", 2, OneSuitedSpades),
                ("N", "1NT 2C Pass 2D 2H", 2, OneSuitedSpades),
                ("N", "1NT 2H Pass 2NT X", 2, HeartsAndClubs),
                ("N", "1NT 2D Pass 2NT 3C", 2, BothMajors),
                ("N", "1NT X XX", 4, Advancer),
                ("N", "1NT X XX", 4, AdvancerBust),
                ("N", "1NT X Pass Pass XX", 2, Balanced16),
                ("W", PassedBalancing, 1, OneSuitedSpades),
                ("W", PassedBalancing, 1, AdvancerBust),
                
            };
            foreach (var (dealer, auction, seat, hand) in auctions)
            {
                foreach (var conventions in new[] { Std, Mod, On, OnMod, null })
                {
                    var details = Chosen(dealer, seat, hand, auction, conventions);
                    Assert.IsNotNull(details, "no call produced for " + auction);
                    Assert.IsNotNull(details.Call, "no call produced for " + auction);
                }
            }
        }

        [TestMethod]
        public void Interference_AContestedMenuAlwaysLeavesALegalAnswer()
        {
            // The fundamentals ladder must never leave a seat with nothing to do.  Pass has to be on
            // the menu and every entry has to be a legal next call, otherwise the modelled answer
            // would be a refusal in disguise.
            foreach (var auction in new[] { "1NT 2C 2D", "1NT 2C X", "1NT X XX", "1NT 2D 2H", "1NT 2C Pass 2D X" })
            {
                var ps = NextToAct("N", 4, Advancer, auction, Std);
                var menu = ps.GetPositionCalls();
                var names = menu.Keys.Select(c => c.ToString()).ToList();

                Assert.IsTrue(names.Count > 1, auction + ": the contested menu is empty or a single call");
                CollectionAssert.Contains(names, "Pass", auction + ": no pass available in a contested position");
                foreach (var call in menu.Keys)
                {
                    Assert.IsTrue(ps.IsValidNextCall(call),
                        auction + ": the menu offers the illegal call " + call);
                }
            }
        }

        [TestMethod]
        public void Interference_TheArtificialOvercallAgreesNoStrainSoBlackwoodIsNotOffered()
        {
            // The one call the convention removes from a contested menu, pinned because it is the
            // correct removal rather than a shrinkage bug.  With Cappelletti OFF, East's 2C is a
            // natural club overcall: it agrees clubs, so the competitive ladder offers 4NT.  With
            // Cappelletti ON, 2C shows one long suit of UNKNOWN denomination and agrees nothing,
            // so a key-card ask would be asking about a suit nobody has named.
            const string auction = "1NT 2C 2D";
            var off = NextToAct("N", 4, Advancer, auction, null).GetPositionCalls()
                .Keys.Select(c => c.ToString()).ToList();
            var on = NextToAct("N", 4, Advancer, auction, Std).GetPositionCalls()
                .Keys.Select(c => c.ToString()).ToList();

            CollectionAssert.Contains(off, "4NT",
                "the baseline no longer offers 4NT, so this arm cannot show what the convention removes");
            CollectionAssert.DoesNotContain(on, "4NT",
                "a key-card ask is offered over an artificial club bid that named no suit");
            CollectionAssert.Contains(on, "Pass");
            CollectionAssert.Contains(off, "Pass");
        }

        [TestMethod]
        public void Interference_NoConventionConfiguredMeansNothingIsClaimed()
        {
            // Negative arm for the same positions: a pair that never selected the convention gets
            // the natural answer and no Cappelletti annotation of any kind.
            foreach (var auction in new[] { "1NT 2C 2D", "1NT 2C X", "1NT X XX" })
            {
                var details = Chosen("N", 4, Advancer, auction, null);
                Assert.IsNull(Cappelletti.GapNameOf(details));
                Assert.IsFalse(details.Annotations.Any(a =>
                    a.Text.StartsWith(UserText.CappellettiUnsupported, StringComparison.Ordinal) ||
                    a.Text.StartsWith(UserText.CappellettiAfterPassOff, StringComparison.Ordinal)),
                    "a pair with no convention configured was told about Cappelletti in " + auction);
                Assert.IsNull(Cappelletti.PositionOf(NextToAct("N", 4, Advancer, auction, null)),
                    auction + ": the gate named a Cappelletti position with no convention selected");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // E. FUNDAMENTAL 3 - the applicable doubled and redoubled 1NT
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Redouble_TheGateReadsTheContractRiskNotANeighboursLastCall()
        {
            // This is the arm that proves the old guard was inert.  In "1NT X Pass Pass XX" the
            // overcaller's right-hand opponent REDOUBLED, so a gate keyed on
            // RightHandOpponent.Doubled saw nothing; only Contract.Risk records it.  Removing the
            // Risk condition from EvaluateTrigger reddens here.
            const string auction = "1NT X Pass Pass XX";
            var ps = NextToAct("N", 2, Balanced16, auction, Std);

            Assert.AreEqual(Risk.Redoubled, ps.BiddingState.Contract.Risk, "the contract is not redoubled");
            Assert.IsFalse(ps.RightHandOpponent.Doubled,
                "RHO's last call is a redouble, so the old RHO-based guard could never fire here");
            Assert.AreEqual(Bid._1NT, ps.BiddingState.Contract.Bid);
            Assert.IsTrue(ps.IsOpponentsContract);
            Assert.IsFalse(Cappelletti.AppliesAt(ps),
                "the artificial rungs re-fired over a redoubled 1NT");
            Assert.AreEqual(Cappelletti.PositionDoublerSecondTurn, Cappelletti.PositionOf(ps),
                "the doubler's second turn is not named as a modelled position");
        }

        [TestMethod]
        [DataRow("1NT X Pass Pass XX", 2, "8762.5432.54.432", "Pass", DisplayName = "doubler's second turn: leave it in")]
        [DataRow("1NT X XX Pass Pass", 2, "KQJ9.AQT.KJ9.T87", "Pass", DisplayName = "the other order: leave it in")]
        [DataRow("1NT X Pass Pass XX", 2, "AQJ987.62.54.432", "2S", DisplayName = "a light escape with a long suit")]
        [DataRow("1NT X XX Pass Pass", 2, "AQJ987.62.54.432", "2S", DisplayName = "the other order: light escape")]
        public void Redouble_DoublerSecondTurnLeavesItInOrEscapesNaturally(string auction, int seat, string hand, string expected)
        {
            var details = Chosen("N", seat, hand, auction, Std);
            Assert.AreEqual(expected, details.Call.ToString(), auction + " with " + hand + " changed");
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "the doubler's second turn is still reported as a gap");
            var text = string.Join(" | ", details.Annotations.Select(a => a.Text));
            StringAssert.Contains(text, expected == "Pass"
                ? UserText.CappellettiLeaveItIn : UserText.CappellettiLightEscape,
                "the answer does not publish its agreed meaning: " + text);
        }

        [TestMethod]
        [DataRow("8762.5432.54.432", "Pass", DisplayName = "a bust passes: to play")]
        [DataRow("KJ98.987.5432.76", "Pass", DisplayName = "no five-card suit: to play")]
        [DataRow("AQJ987.62.54.432", "2S", DisplayName = "six spades and a bust: run out")]
        [DataRow("632.AQJ987.54.43", "2H", DisplayName = "six hearts: run out")]
        public void Redouble_AdvancerRunsOutNaturallyOrPlaysIt(string hand, string expected)
        {
            // 1NT-(X)-(XX): the artificial rungs are OFF.  A new suit is a NATURAL run-out - the
            // denomination is the suit, which is the opposite of what 2C/2D mean uncontested.
            var details = Chosen("N", 4, hand, "1NT X XX", Std);
            Assert.AreEqual(expected, details.Call.ToString(),
                "the advancer's answer over the redouble changed for " + hand);
            Assert.AreEqual(Cappelletti.PositionAdvancerOverTheirRedouble,
                Cappelletti.PositionOf(NextToAct("N", 4, hand, "1NT X XX", Std)));
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "the advancer's call over a redouble is still reported as a gap");

            if (expected != "Pass")
            {
                var shown = details.ShowHand();
                var suit = ((Bid)details.Call).Suit.Value;
                Assert.IsTrue(shown.Suits[suit].Shape?.Min >= 5,
                    expected + " over their redouble promised no length, so it is not a run-out");
                Assert.IsFalse(details.Annotations.Any(a =>
                    a.Text.Contains(UserText.CappellettiBothMajors) ||
                    a.Text.Contains(UserText.CappellettiOneSuited)),
                    "an artificial rung meaning was forced onto a redoubled 1NT");
            }
        }

        [TestMethod]
        public void Redouble_NotrumpOverTheirRedoubleIsBothMinorsRunout()
        {
            // 2NT here is the both-minors RUN-OUT, not the uncontested invite and not the
            // minor-suit ask: the artificial meanings belong to the rungs, which are off.
            var details = Chosen("N", 4, BothMinors, "1NT X XX", Std);
            Assert.AreEqual("2NT", details.Call.ToString());
            var text = string.Join(" | ", details.Annotations.Select(a => a.Text));
            StringAssert.Contains(text, UserText.CappellettiRedoubleBothMinors,
                "2NT over their redouble does not say both minors: " + text);
            var shown = details.ShowHand();
            Assert.IsTrue(shown.Suits[Suit.Clubs].Shape?.Min >= 4 &&
                          shown.Suits[Suit.Diamonds].Shape?.Min >= 4,
                "2NT over their redouble published no minor length");
            Assert.IsNull(Cappelletti.GapNameOf(details));
        }

        [TestMethod]
        public void Redouble_NoArtificialMeaningIsForcedOntoTheAuction()
        {
            // The sweep the spec asks for: whatever the hand, no call over a doubled or redoubled
            // 1NT may claim a rung meaning.
            foreach (var hand in new[] { OneSuitedSpades, BothMajors, Balanced16, Advancer, AdvancerBust, BothMinors, HeartsAndClubs })
            {
                foreach (var auction in new[] { "1NT X XX", "1NT X Pass Pass XX", "1NT X XX Pass Pass" })
                {
                    var seat = auction == "1NT X XX" ? 4 : 2;
                    var details = Chosen("N", seat, hand, auction, Std);
                    Assert.IsNotNull(details.Call, auction + " produced no call for " + hand);
                    Assert.IsNull(Cappelletti.GapNameOf(details),
                        auction + " is still reported as a gap");
                    foreach (var annotation in details.Annotations)
                    {
                        Assert.IsFalse(annotation.Text.Contains(UserText.CappellettiPenalty),
                            auction + " still claims the penalty rung for " + hand);
                    }
                }
            }
        }

        [TestMethod]
        public void DoubledOneNotrump_TheUndoubledPenaltyAdvanceIsStillInsideTheAgreement()
        {
            // 1NT - X - Pass: our own penalty double, uncontested.  The advance structure applies
            // and must carry no caveat - otherwise the engine would be reporting a hole it does not
            // have.  This behaviour is explicitly unchanged by the fundamentals work.
            const string auction = "1NT X Pass";
            var ps = NextToAct("N", 4, Advancer, auction, Std);
            Assert.AreEqual(Risk.Doubled, ps.BiddingState.Contract.Risk,
                "the fixture no longer describes a doubled 1NT");

            var details = Chosen("N", 4, Advancer, auction, Std);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "an uncontested advance after our penalty double was stamped as a gap");
            Assert.AreEqual("Pass", details.Call.ToString());
            Assert.AreEqual(Cappelletti.PositionAdvancePenaltyDouble, Cappelletti.PositionOf(ps));
        }

        [TestMethod]
        public void DoubledOneNotrump_TheRungsNeverReFireOverADoubledContract()
        {
            // AppliesAt must stay false in every doubled and redoubled position: the rungs are the
            // trigger, and the trigger needs an undoubled 1NT.
            var auctions = new[]
            {
                ("1NT X Pass Pass XX", 2, Balanced16),
                ("1NT X XX", 4, Advancer),
                ("1NT X XX", 4, AdvancerBust),
                ("1NT X XX Pass Pass", 2, Balanced16),
                ("1NT X Pass", 4, Advancer),
            };
            foreach (var (auction, seat, hand) in auctions)
            {
                var ps = NextToAct("N", seat, hand, auction, Std);
                Assert.AreNotEqual(Risk.Undoubled, ps.BiddingState.Contract.Risk,
                    "fixture " + auction + " no longer describes a doubled or redoubled contract");
                Assert.IsFalse(Cappelletti.AppliesAt(ps),
                    "the artificial rungs fired in " + auction);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // F. The fundamentals facts: computed, partitioned, and not a copy
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Gaps_NoGapIsStampedOnAnyCallAnywhere()
        {
            // StampedGaps is the set GapNameOf can return.  Empty is a CLAIM, so it is tested by
            // sweeping the whole reachable table plus the near misses and reading the gap back off
            // the call the engine actually chose.
            var produced = new List<string>();
            foreach (var (auction, seat, hand, modifiers) in ReachableRows())
            {
                var conventions = modifiers.Length == 0 ? Std : Std + "," + modifiers;
                var details = Chosen("N", seat, hand, auction, conventions);
                Assert.IsNotNull(details?.Call, "no call produced for " + auction);
                var gap = Cappelletti.GapNameOf(details);
                if (gap != null && !produced.Contains(gap)) produced.Add(gap);
            }

            CollectionAssert.AreEqual(Cappelletti.StampedGaps.ToList(), produced,
                "the gaps the engine stamps on a call are not the gaps it publishes");
        }

        [TestMethod]
        public void Fundamentals_ModelledPositionsAreDistinctAndEveryOneIsProducedByTheTable()
        {
            Assert.IsTrue(Cappelletti.ModelledPositions.Length >= 12,
                "the modelled set shrank; the fundamentals are not implemented");
            Assert.AreEqual(Cappelletti.ModelledPositions.Length,
                Cappelletti.ModelledPositions.Distinct(StringComparer.Ordinal).Count(),
                "two modelled positions share a name");

            foreach (var variant in new[] { Std, Mod })
            {
                var report = Cappelletti.FundamentalsReport(variant);
                CollectionAssert.AreEquivalent(Cappelletti.ModelledPositions.ToList(), report.modelled.ToList(),
                    variant + ": the reachable table does not produce exactly the modelled positions");
                Assert.AreEqual(0, report.unmodelled.Length,
                    variant + ": reachable positions the engine does not model: " +
                    string.Join(" ; ", report.unmodelled));
                CollectionAssert.AreEqual(Cappelletti.ReportedGaps.ToList(), report.scopeExclusions.ToList(),
                    variant + ": the exported scope exclusions are not Cappelletti.ReportedGaps");
            }
        }

        [TestMethod]
        public void Fundamentals_CompleteIsComputedFromTheModelledSetNotDeclared()
        {
            // The invariant the capability contract rests on: complete says the reachable table is
            // fully covered, so it moves the moment a position stops being modelled.  Asserted as a
            // relation, not as `is true`, and the relation is then checked in the other direction by
            // the mutation plant that empties the table.
            foreach (var variant in new[] { Std, Mod })
            {
                var report = Cappelletti.FundamentalsReport(variant);
                var expected = report.unmodelled.Length == 0 &&
                               report.modelled.Length == Cappelletti.ModelledPositions.Length &&
                               Cappelletti.ModelledPositions.All(p => report.modelled.Contains(p));
                Assert.AreEqual(expected, report.complete,
                    variant + ": complete is not computed from the modelled-position set");
                Assert.AreEqual(Cappelletti.FundamentalsAreComplete(),
                    Cappelletti.FundamentalsReport(Std).complete &&
                    Cappelletti.FundamentalsReport(Mod).complete,
                    "FundamentalsAreComplete disagrees with the per-variant reports");
                Assert.IsTrue(report.complete,
                    variant + ": " + string.Join(" ; ", report.unmodelled));
            }

            // And it is not the same question as `support`: the two scope exclusions keep support
            // partial while fundamentals are complete, which is exactly the distinction Greta's
            // supportGate has to read.
            Assert.IsTrue(Cappelletti.FundamentalsAreComplete());
            Assert.AreEqual(BiddingSupport.Partial, BiddingIdentifiers.SupportForConvention(Std));
            Assert.AreEqual(2, Cappelletti.ReportedGaps.Length);
        }

        [TestMethod]
        public void Fundamentals_SupportStaysPartialAndIsStillDerivedFromTheGapList()
        {
            // The rule this work must NOT change: support is Full iff ReportedGaps is empty.  Two
            // legitimate exclusions remain, so partial stays - even though complete is true.
            foreach (var id in new[] { Std, Mod })
            {
                var gaps = BiddingIdentifiers.UnsupportedContinuationsForConvention(id);
                Assert.AreEqual(gaps.Length == 0 ? BiddingSupport.Full : BiddingSupport.Partial,
                    BiddingIdentifiers.SupportForConvention(id),
                    id + ": support is not a function of the reported gap list");
            }

            // Both ends of the scale stay reachable, so the rule above is a derivation and not a
            // label: an identifier the engine reports no gaps for still reads Full, which a
            // hard-coded Partial could never do.
            Assert.AreEqual(BiddingSupport.Full, BiddingIdentifiers.SupportForConvention("NotAConvention"));
            Assert.AreEqual(BiddingSupport.Partial, BiddingIdentifiers.SupportForConvention(Std));
            Assert.AreEqual(BiddingSupport.Partial, BiddingIdentifiers.SupportForConvention(Mod));
        }

        [TestMethod]
        public void Gaps_TheAdvancedContinuationGapIsPublishedButNeverClaimed()
        {
            // Lebensohl, a three-level ask after the both-majors bid, slam exploration and a
            // strong-advancer run-out are unimplemented continuations.  They must stay published
            // so nobody describes them as part of the treatment, and must never appear as a stamp
            // on a call, because the engine does not bid them.
            CollectionAssert.Contains(Cappelletti.ReportedGaps.ToList(), Cappelletti.GapAdvancedContinuations);

            var auctions = new[]
            {
                ("N", 2, BothMajors, "1NT"), ("N", 2, Balanced16, "1NT"),
                ("N", 4, Advancer, "1NT 2D Pass"), ("N", 4, AdvancerBust, "1NT X Pass"),
                ("N", 2, OneSuitedSpades, "1NT 2C Pass 2D Pass"),
                ("N", 4, Advancer, "1NT 2C 2D"), ("N", 4, Advancer, "1NT X XX"),
                ("W", 1, OneSuitedSpades, PassedBalancing),
            };
            foreach (var (dealer, seat, hand, auction) in auctions)
            {
                Assert.AreNotEqual(Cappelletti.GapAdvancedContinuations,
                    GapOf(dealer, seat, hand, auction, Std),
                    "the engine claimed an unimplemented continuation in " + auction);
            }
        }

        [TestMethod]
        public void Gaps_GapNameOfIsNullForACallInsideTheAgreement()
        {
            // The reader for the stamp must not answer on a call that IS the convention, or the
            // signal is worthless.  Measured against the six calls of the family.
            var hands = new[]
            {
                (OneSuitedSpades, "2C"), (BothMajors, "2D"), (HeartsAndClubs, "2H"),
                ("AQJ98.62.KQJ98.4", "2S"), (BothMinors, "2NT"), (Balanced16, "X"),
            };
            foreach (var (hand, expected) in hands)
            {
                var details = Chosen("N", 2, hand, "1NT", Std);
                Assert.AreEqual(expected, details.Call.ToString(), "the fixture no longer produces " + expected);
                Assert.IsNull(Cappelletti.GapNameOf(details),
                    expected + " is a Cappelletti agreement but was stamped as a gap");
            }
            Assert.IsNull(Cappelletti.GapNameOf(null), "GapNameOf must tolerate a null CallDetails");
        }

        [TestMethod]
        public void Gaps_TheCorrectionAfterPartnerPassesIsInsideTheAgreementAlthoughContested()
        {
            // The contested-by-nature correction: the overcaller only gets this turn when the 1NT
            // opener has reopened, so it must not be routed to the interference ladder's "nothing to
            // describe" answer - it must correct to its own suit and carry no gap.
            const string auction = "1NT 2C Pass Pass X";
            var details = Chosen("N", 2, OneSuitedHearts, auction, Std);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "the correction after partner's pass was reported as unsupported");
            Assert.AreEqual(Cappelletti.PositionCorrectionAfterPass,
                Cappelletti.PositionOf(NextToAct("N", 2, OneSuitedHearts, auction, Std)));
            Assert.AreEqual("2H", details.Call.ToString(),
                "the overcaller must correct to the suit it actually holds");
        }

        [TestMethod]
        public void Gaps_TheSuggestedBidProjectionAgreesWithTheCallDetails()
        {
            // POST /suggest-bid answers with the call text; the explain capability answers with the
            // CallDetails.  The two must never disagree about which call is suggested - including
            // for the positions this change added.
            var cases = new[]
            {
                ("N", 2, BothMajors, "1NT"), ("W", 1, OneSuitedSpades, PassedBalancing),
                ("W", 1, OneSuitedSpades, PassedBalancing), ("N", 4, Advancer, "1NT 2C 2D"),
                ("N", 4, BothMinors, "1NT X XX"), ("N", 2, Balanced16, "1NT X Pass Pass XX"),
                ("N", 2, OneSuitedSpades, "1NT 2C Pass 2D 3C"),
            };
            foreach (var (dealer, seat, hand, auction) in cases)
            {
                var conventions = auction == PassedBalancing ? On : Std;
                var viaText = BridgeBidder.SuggestBid(Deal(dealer, seat, hand), "None", auction,
                    Sys, Sys, conventions, conventions);
                var viaDetails = Chosen(dealer, seat, hand, auction, conventions).Call.ToString();
                Assert.AreEqual(viaText, viaDetails,
                    "SuggestBid and SuggestCallDetails disagree for " + auction);
            }
        }

        [TestMethod]
        public void Fundamentals_CompletenessRespondsToAnUnmodelledPosition()
        {
            // The positive control first: the real table is fully modelled, for both variants.
            foreach (var variant in new[] { Std, Mod })
            {
                Assert.IsTrue(Cappelletti.FundamentalsReport(variant).complete,
                    variant + ": " + string.Join(" ; ", Cappelletti.FundamentalsReport(variant).unmodelled));
            }

            // Now the counterfactual.  A position outside the trigger scope - their 1NT OVERCALL, a
            // published exclusion the family never reaches - must make the SAME function return false
            // and name the row.  Without this, `complete` could be a literal true that merely agrees
            // with reality today, which is exactly what a computed capability fact must guard.
            var counterfactual = new (string Auction, string Modified, int Seat, string Hand, string Modifiers)[]
            {
                ("1NT", "1NT", 2, "KQJ98.AQ987.5.43", ""),
                ("1D Pass 1NT", "1D Pass 1NT", 4, "KJ98.987.5432.76", ""),
            };
            foreach (var variant in new[] { Std, Mod })
            {
                var report = Cappelletti.FundamentalsReport(variant, counterfactual);
                Assert.IsFalse(report.complete,
                    variant + ": completeness did not react to a position the engine does not model");
                Assert.AreEqual(1, report.unmodelled.Length,
                    variant + ": the unmodelled row was not named");
                StringAssert.Contains(report.unmodelled[0], "1D Pass 1NT",
                    variant + ": the unmodelled row names the wrong auction");
            }

            // And a subset that IS fully modelled still reads true, so the assertion above is not
            // merely reacting to the table being shorter than the published set.
            var allModelled = new (string Auction, string Modified, int Seat, string Hand, string Modifiers)[]
            {
                ("1NT", "1NT", 2, "KQJ98.AQ987.5.43", ""),
                ("1NT X XX", "1NT X XX", 4, "KJ98.987.5432.76", ""),
            };
            Assert.IsTrue(Cappelletti.FundamentalsReport(Std, allModelled).complete,
                "a fully modelled subset reads false, so the counterfactual above proves nothing");
        }

        [TestMethod]
        public void SubAgreement_PositionsAreMeasuredAndCoverOnlyThePassedHandSeats()
        {
            var positions = Cappelletti.SubAgreementPositions(BiddingIdentifiers.CappellettiAfterPass);
            CollectionAssert.Contains(positions, Cappelletti.PositionPassedHand);
            CollectionAssert.Contains(positions, Cappelletti.PositionPassedHandAgreementOff);
            CollectionAssert.DoesNotContain(positions, Cappelletti.PositionTriggerDirect,
                "the sub-agreement claims it moves an unpassed seat");
            CollectionAssert.DoesNotContain(positions, Cappelletti.PositionAdvancerOverInterference,
                "the sub-agreement claims it moves an interference seat");
            Assert.AreEqual(0, Cappelletti.SubAgreementPositions("NotASubAgreement").Length,
                "an unknown token reported positions");
            Assert.IsTrue(Cappelletti.SubAgreementAuctionExamples(BiddingIdentifiers.CappellettiAfterPass).Length > 0,
                "no auction was measured for the positions the token moves");

            // The token is not a convention: enumerating Conventions must never yield it.
            CollectionAssert.DoesNotContain(
                BiddingIdentifiers.Conventions.Select(BiddingIdentifiers.CanonicalConvention)
                    .Distinct(StringComparer.Ordinal).ToList(),
                BiddingIdentifiers.CappellettiAfterPass);
            Assert.AreEqual(BiddingSupport.Partial,
                BiddingIdentifiers.SupportForConvention(BiddingIdentifiers.Cappelletti),
                "the variant's support changed, which the sub-agreement must not do");
        }

        /// <summary>
        /// The same rows the engine publishes in <see cref="Cappelletti.ReachablePositions"/>,
        /// re-read here so the sweep cannot silently drift from the table the export measures.
        /// The standard-variant auction is the one used; the modified variant is covered by the
        /// completeness arms.
        /// </summary>
        private static IEnumerable<(string Auction, int Seat, string Hand, string Modifiers)> ReachableRows()
        {
            foreach (var r in Cappelletti.ReachablePositions)
            {
                yield return (r.Auction, r.Seat, r.Hand, r.Modifiers);
            }
        }
    }
}


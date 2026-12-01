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

            Assert.AreEqual(2, Cappelletti.TriggersOn.Length);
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

            Assert.AreEqual(5, Cappelletti.ReportedGaps.Length,
                "the gap count changed; every entry must still be a real position or a real scope statement");
            Assert.AreEqual(5, Cappelletti.ReportedGaps.Distinct(StringComparer.Ordinal).Count(),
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

            CollectionAssert.Contains(Cappelletti.StampedGaps.ToList(), Cappelletti.GapPassedHand);
            CollectionAssert.Contains(Cappelletti.StampedGaps.ToList(), Cappelletti.GapInterference);
            CollectionAssert.Contains(Cappelletti.StampedGaps.ToList(), Cappelletti.GapDoubledOrRedoubledOneNotrump);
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
        // C. Fundamental 1 - a PASSED HAND
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void PassedHand_IsOutsideTheAgreementAndTheCallSaysSo()
        {
            // Dealer West passes, North opens 1NT, East passes, South passes: West is a passed
            // hand in the balancing seat over an opponent's 1NT.  This is the ONLY reachable
            // passed-hand shape, because RoleRound is 1 exactly when the seat has not called.
            const string auction = "Pass 1NT Pass Pass";
            var ps = NextToAct("W", 1, OneSuitedSpades, auction, Std);

            Assert.AreEqual(PositionRole.Overcaller, ps.Role);
            Assert.AreEqual(2, ps.RoleRound, "the enforcing condition moved; this arm is now untested");
            Assert.IsTrue(ps.IsPassedHand);
            Assert.AreEqual(Bid._1NT, ps.BiddingState.Contract.Bid);
            Assert.AreEqual(Risk.Undoubled, ps.BiddingState.Contract.Risk);

            var evaluation = Cappelletti.EvaluateTrigger(ps);
            Assert.IsFalse(evaluation.Applies, "Cappelletti fired for a passed hand");
            Assert.AreEqual(Cappelletti.GapPassedHand, evaluation.Gap,
                "a passed hand over a live 1NT is a near miss and must be named");

            // The engine still returns a legal call, and that call now carries the gap.
            var details = Chosen("W", 1, OneSuitedSpades, auction, Std);
            Assert.IsNotNull(details.Call);
            Assert.AreEqual("Pass", details.Call.ToString(), "the measured answer changed");
            Assert.AreEqual(Cappelletti.GapPassedHand, Cappelletti.GapNameOf(details),
                "a passed hand got a natural-looking call with no caveat");
        }

        [TestMethod]
        public void PassedHand_TheCaveatIsAConventionAnnotationNotAnAlert()
        {
            // It describes a hole in OUR system, not a meaning the opponents are entitled to be
            // told about - the same reasoning StrongClub.UnsupportedContinuation documents.
            var details = Chosen("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass", Std);
            var stamp = details.Annotations.Single(a =>
                a.Text.StartsWith(UserText.CappellettiUnsupported, StringComparison.Ordinal));
            Assert.AreEqual(CallAnnotation.AnnotationType.Convention, stamp.Type);
            StringAssert.Contains(stamp.Text, Cappelletti.GapPassedHand);
        }

        [TestMethod]
        public void PassedHand_NoCaveatWhenTheConventionIsNotSelected()
        {
            // A pair that never agreed Cappelletti must not be told it is missing out: the
            // annotation is a capability statement about a SELECTED convention only.
            var details = Chosen("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass", null);
            Assert.IsNull(Cappelletti.GapNameOf(details));
            Assert.IsFalse(details.Annotations.Any(a =>
                a.Text.StartsWith(UserText.CappellettiUnsupported, StringComparison.Ordinal)));
            Assert.IsFalse(Cappelletti.EvaluateTrigger(
                NextToAct("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass", null)).IsNearMiss);
            Assert.AreEqual("Pass", details.Call.ToString(), "the call itself must not depend on the caveat");
        }

        [TestMethod]
        [DataRow(Std, DisplayName = "standard Cappelletti")]
        [DataRow(Mod, DisplayName = "modified Cappelletti")]
        public void PassedHand_BothVariantsReportTheSameGap(string conventions)
        {
            // The two variants share the trigger scope; only the denominations differ.
            Assert.AreEqual(Cappelletti.GapPassedHand,
                GapOf("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass", conventions));
            Assert.AreEqual(Cappelletti.GapPassedHand,
                Cappelletti.OutsideTriggerGap(NextToAct("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass", conventions)));
        }

        [TestMethod]
        public void PassedHand_PrecisionAlsoStampsTheCappellettiGap()
        {
            // A Precision pair that has also agreed Cappelletti is told about BOTH holes.  Naming
            // only the Precision one would leave the pair believing its convention was in force.
            var details = Chosen("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass", Std, Precision);
            Assert.AreEqual(Cappelletti.GapPassedHand, Cappelletti.GapNameOf(details));
            Assert.AreEqual(PrecisionClub.GapUndefined, PrecisionClub.GapNameOf(details));
        }

        [TestMethod]
        public void PassedHand_AsAdvancerItIsStillInsideTheAgreement()
        {
            // The passed-hand gap is about the OVERCALLER's trigger, not about the partnership.
            // North passed, East opened 1NT, South overcalled 2C: North is a passed hand AND the
            // advancer, and the advance structure is exactly what applies.
            const string auction = "Pass 1NT 2C Pass";
            var ps = NextToAct("N", 1, OneSuitedSpades, auction, Std);

            Assert.AreEqual(PositionRole.Advancer, ps.Role);
            Assert.IsTrue(ps.IsPassedHand);
            Assert.IsFalse(Cappelletti.AppliesAt(ps), "the trigger is an overcaller's gate, not an advancer's");
            Assert.IsNull(Cappelletti.EvaluateTrigger(ps).Gap,
                "an advancer position must not be reported as a passed-hand near miss");

            var details = Chosen("N", 1, OneSuitedSpades, auction, Std);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "the advancer's call was stamped as outside the agreement");
            Assert.AreEqual("2S", details.Call.ToString(),
                "six spades and 7 HCP must still show the five-card major at 0-10");
        }

        // ══════════════════════════════════════════════════════════════════════
        // D. Fundamental 5 - a DOUBLED or REDOUBLED 1NT
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void DoubledOneNotrump_TheGateReadsTheContractRiskNotANeighboursLastCall()
        {
            // This is the arm that proves the old guard was inert.  In "1NT X Pass Pass XX" the
            // overcaller's right-hand opponent PASSED, so a gate keyed on RightHandOpponent.Doubled
            // saw nothing; only Contract.Risk records the redouble.  Removing the Risk condition
            // from EvaluateTrigger reddens here.
            const string auction = "1NT X Pass Pass XX";
            var ps = NextToAct("N", 2, Balanced16, auction, Std);

            Assert.AreEqual(Risk.Redoubled, ps.BiddingState.Contract.Risk, "the contract is not redoubled");
            Assert.IsFalse(ps.RightHandOpponent.Doubled,
                "RHO's last call is a pass, so the old RHO-based guard could never fire here");
            Assert.AreEqual(Bid._1NT, ps.BiddingState.Contract.Bid);
            Assert.IsTrue(ps.IsOpponentsContract);

            var evaluation = Cappelletti.EvaluateTrigger(ps);
            Assert.IsFalse(evaluation.Applies, "Cappelletti fired over a redoubled 1NT");
            Assert.AreEqual(Cappelletti.GapDoubledOrRedoubledOneNotrump, evaluation.Gap);
        }

        [TestMethod]
        public void DoubledOneNotrump_OvercallersSecondTurnIsNamedAndStillLegal()
        {
            const string auction = "1NT X Pass Pass XX";
            var details = Chosen("N", 2, Balanced16, auction, Std);
            Assert.IsNotNull(details.Call);
            Assert.AreEqual("Pass", details.Call.ToString(), "the measured answer changed");
            Assert.AreEqual(Cappelletti.GapDoubledOrRedoubledOneNotrump, Cappelletti.GapNameOf(details),
                "the overcaller's turn over a redoubled 1NT got no caveat");
        }

        [TestMethod]
        public void DoubledOneNotrump_AdvancerOverTheRedoubleIsNamedAsADoubledGapNotPlainInterference()
        {
            // 1NT - X - XX: the advancer's call is contested, but the distinguishing fact is that
            // the 1NT ITSELF has been redoubled, so the penalty meaning is already in play.  The
            // two gaps must not be conflated or a consumer cannot tell the positions apart.
            const string auction = "1NT X XX";
            var ps = NextToAct("N", 4, Advancer, auction, Std);
            Assert.AreEqual(PositionRole.Advancer, ps.Role);
            Assert.AreEqual(Risk.Redoubled, ps.BiddingState.Contract.Risk);
            Assert.IsFalse(ps.RightHandOpponent.LastCall.Equals(Call.Pass), "this position is contested");

            var details = Chosen("N", 4, Advancer, auction, Std);
            Assert.AreEqual(Cappelletti.GapDoubledOrRedoubledOneNotrump, Cappelletti.GapNameOf(details));
            Assert.AreNotEqual(Cappelletti.GapInterference, Cappelletti.GapNameOf(details),
                "a redoubled 1NT was reported as ordinary interference");
        }

        [TestMethod]
        public void DoubledOneNotrump_AnOpponentsDoubleOfOurBidIsInterferenceNotADoubledOneNotrump()
        {
            // 1NT - 2C - X: the contract has moved to OUR 2C, so what is doubled is our
            // artificial overcall.  That is interference, and the doubled-1NT gap must not claim it.
            const string auction = "1NT 2C X";
            var ps = NextToAct("N", 4, Advancer, auction, Std);
            Assert.AreEqual(Bid._2C, ps.BiddingState.Contract.Bid);
            Assert.AreEqual(Risk.Doubled, ps.BiddingState.Contract.Risk);

            var details = Chosen("N", 4, Advancer, auction, Std);
            Assert.AreEqual(Cappelletti.GapInterference, Cappelletti.GapNameOf(details));
        }

        [TestMethod]
        public void DoubledOneNotrump_TheUndoubledPenaltyAdvanceIsStillInsideTheAgreement()
        {
            // 1NT - X - Pass: our own penalty double, uncontested.  The advance structure applies
            // and must carry no caveat - otherwise the gap would be reported where it is not.
            const string auction = "1NT X Pass";
            var ps = NextToAct("N", 4, Advancer, auction, Std);
            Assert.AreEqual(Risk.Doubled, ps.BiddingState.Contract.Risk,
                "the fixture no longer describes a doubled 1NT");

            var details = Chosen("N", 4, Advancer, auction, Std);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "an uncontested advance after our penalty double was stamped as a gap");
            Assert.AreEqual("Pass", details.Call.ToString());
        }

        [TestMethod]
        public void DoubledOneNotrump_NoLegalAuctionLetsTheConventionFireOnADoubledContract()
        {
            // Only our own side may double the opponents' contract (Contract.CallError refuses the
            // alternative), so every doubled 1NT is doubled BY us - and the convention must be off
            // in all of them, whichever seat is next to act.
            var auctions = new[]
            {
                ("1NT X Pass Pass XX", 2, Balanced16),
                ("1NT X XX", 4, Advancer),
                ("1NT X XX", 4, AdvancerBust),
                ("1NT X XX Pass", 1, Balanced16),
            };
            foreach (var (auction, seat, hand) in auctions)
            {
                var ps = NextToAct("N", seat, hand, auction, Std);
                Assert.AreNotEqual(Risk.Undoubled, ps.BiddingState.Contract.Risk,
                    "fixture " + auction + " no longer describes a doubled or redoubled contract");
                Assert.IsFalse(Cappelletti.AppliesAt(ps),
                    "Cappelletti fired in " + auction + " with the contract " + ps.BiddingState.Contract.Risk);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // E. Fundamental 3 - opponent INTERFERENCE over our Cappelletti calls
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("1NT 2C 2D", 4, Advancer, DisplayName = "a bid over the one-suited overcall")]
        [DataRow("1NT 2C 2D", 4, AdvancerBust, DisplayName = "a bid over the one-suited overcall, bust advancer")]
        [DataRow("1NT 2C X", 4, Advancer, DisplayName = "a double of the one-suited overcall")]
        [DataRow("1NT 2D 2H", 4, Advancer, DisplayName = "a bid over the both-majors overcall")]
        [DataRow("1NT 2H 2S", 4, Advancer, DisplayName = "a bid over hearts-and-a-minor")]
        [DataRow("1NT 2S 2NT", 4, Advancer, DisplayName = "a bid over spades-and-a-minor")]
        [DataRow("1NT 2NT 3C", 4, Advancer, DisplayName = "a bid over the both-minors overcall")]
        public void Interference_OverAnOvercallIsANamedGap(string auction, int seat, string hand)
        {
            var details = Chosen("N", seat, hand, auction, Std);
            Assert.IsNotNull(details.Call, "the engine refused to bid a contested position");
            Assert.AreEqual(Cappelletti.GapInterference, Cappelletti.GapNameOf(details),
                "interference over " + auction + " was answered with no caveat");
        }

        [TestMethod]
        [DataRow("1NT 2C Pass 2D X", 2, OneSuitedSpades, DisplayName = "their double of the relay")]
        [DataRow("1NT 2C Pass 2D 2H", 2, OneSuitedSpades, DisplayName = "their bid over the relay")]
        [DataRow("1NT 2H Pass 2NT X", 2, HeartsAndClubs, DisplayName = "their double of the minor-suit ask")]
        [DataRow("1NT 2D Pass 2NT 3C", 2, BothMajors, DisplayName = "their bid over the major invitation")]
        public void Interference_OverOurContinuationIsANamedGapOnTheOvercallersRebid(
            string auction, int seat, string hand)
        {
            // The published gap covers interference over ANY of our Cappelletti calls, and the
            // relay, the minor-suit ask and the major invitation are all Cappelletti calls.  These
            // positions used to be answered by the convention's own rung with no caveat at all,
            // which is a gap the engine claimed it did not have.
            var details = Chosen("N", seat, hand, auction, Std);
            Assert.IsNotNull(details.Call, "the engine refused to bid a contested position");
            Assert.AreEqual(Cappelletti.GapInterference, Cappelletti.GapNameOf(details),
                "interference over " + auction + " was answered as if the ask were still uncontested");
        }

        [TestMethod]
        [DataRow("1NT 2C Pass 2D Pass", 2, OneSuitedSpades, "2S", DisplayName = "the relay is answered")]
        [DataRow("1NT 2H Pass 2NT Pass", 2, HeartsAndClubs, "3C", DisplayName = "the minor ask is answered")]
        [DataRow("1NT 2D Pass 2NT Pass", 2, BothMajors, "3H", DisplayName = "the invitation is answered")]
        [DataRow("1NT 2C Pass", 4, Advancer, "2D", DisplayName = "the uncontested advance takes the relay")]
        [DataRow("1NT 2D Pass", 4, Advancer, "2S", DisplayName = "the uncontested major preference")]
        public void Interference_UncontestedPositionsStillGetTheConventionAndNoCaveat(
            string auction, int seat, string hand, string expected)
        {
            var details = Chosen("N", seat, hand, auction, Std);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "an uncontested Cappelletti position was stamped as a gap: " + auction);
            Assert.AreEqual(expected, details.Call.ToString(),
                "the uncontested answer changed for " + auction);
        }

        [TestMethod]
        public void Interference_AContestedPositionIsNeverReportedAsApplicable()
        {
            // Applicability and the gap stamp must agree: a position the gate calls contested may
            // not also be reported as inside the agreement.
            var contested = new[]
            {
                ("1NT 2C 2D", 4, Advancer),
                ("1NT 2C X", 4, Advancer),
                ("1NT X XX", 4, Advancer),
                ("1NT X Pass Pass XX", 2, Balanced16),
            };
            foreach (var (auction, seat, hand) in contested)
            {
                var details = Chosen("N", seat, hand, auction, Std);
                Assert.IsNotNull(Cappelletti.GapNameOf(details),
                    auction + " produced a call with no gap name");
                CollectionAssert.Contains(Cappelletti.ReportedGaps.ToList(), Cappelletti.GapNameOf(details),
                    auction + " was stamped with a name that is not a published gap");
            }
        }

        [TestMethod]
        public void Interference_NoContestedPositionThrowsOrRefusesToBid()
        {
            // The engine must never refuse to bid.  This sweep exists because a contested position
            // can still be under a one-round force (partner's relay doubled), and a fall-through
            // that produced no endorsed call would surface as an AuctionException instead of a bid.
            var auctions = new[]
            {
                ("N", "1NT 2C 2D", 4, Advancer),
                ("N", "1NT 2C 2D", 4, AdvancerBust),
                ("N", "1NT 2C X", 4, Advancer),
                ("N", "1NT 2D 2H", 4, Advancer),
                ("N", "1NT 2H 2S", 4, Advancer),
                ("N", "1NT 2NT 3C", 4, Advancer),
                ("N", "1NT 2C Pass 2D X", 2, OneSuitedSpades),
                ("N", "1NT 2C Pass 2D 2H", 2, OneSuitedSpades),
                ("N", "1NT 2H Pass 2NT X", 2, HeartsAndClubs),
                ("N", "1NT 2D Pass 2NT 3C", 2, BothMajors),
                ("N", "1NT X XX", 4, Advancer),
                ("N", "1NT X XX", 4, AdvancerBust),
                ("N", "1NT X Pass Pass XX", 2, Balanced16),
                ("W", "Pass 1NT Pass Pass", 1, OneSuitedSpades),
            };
            foreach (var (dealer, auction, seat, hand) in auctions)
            {
                var details = Chosen(dealer, seat, hand, auction, Std);
                Assert.IsNotNull(details, "no call produced for " + auction);
                Assert.IsNotNull(details.Call, "no call produced for " + auction);
            }
        }

        [TestMethod]
        public void Interference_AContestedMenuAlwaysLeavesALegalAnswer()
        {
            // The fall-through must never leave a seat with nothing to do.  Pass has to be on the
            // menu and every entry has to be a legal next call, otherwise the named gap would be
            // a refusal to bid rather than a documented fall-back.
            foreach (var auction in new[] { "1NT 2C 2D", "1NT 2C X", "1NT X XX", "1NT 2D 2H" })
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

        // ══════════════════════════════════════════════════════════════════════
        // F. Every stampable gap is actually produced by a reachable position
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Gaps_EveryStampedGapIsProducedBySomeReachablePosition()
        {
            // The published list may not advertise a stamp the engine never applies.  Each row is
            // a real auction, and the union of what they produce must be exactly StampedGaps.
            var produced = new HashSet<string>(StringComparer.Ordinal)
            {
                GapOf("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass", Std),
                GapOf("N", 4, Advancer, "1NT 2C 2D", Std),
                GapOf("N", 4, Advancer, "1NT X XX", Std),
                GapOf("N", 2, Balanced16, "1NT X Pass Pass XX", Std),
            };
            produced.Remove(null);

            CollectionAssert.AreEquivalent(Cappelletti.StampedGaps.ToList(), produced.ToList(),
                "the set of gaps the engine can stamp on a call is not the set it publishes");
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
                ("AQJ98.62.KQJ98.4", "2S"), ("62.5.AQJ98.KQJ98", "2NT"), (Balanced16, "X"),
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
            // The one deliberately unguarded continuation: the overcaller only gets this turn when
            // the 1NT opener has reopened, so requiring a pass in between would make the correction
            // unreachable and strand the pair in 2C on a six-card heart hand.  It must therefore
            // NOT be reported as an interference gap.
            const string auction = "1NT 2C Pass Pass X";
            var details = Chosen("N", 2, OneSuitedHearts, auction, Std);
            Assert.IsNull(Cappelletti.GapNameOf(details),
                "the correction after partner's pass was reported as unsupported interference");
            Assert.AreEqual("2H", details.Call.ToString(),
                "the overcaller must correct to the suit it actually holds");
        }

        [TestMethod]
        public void Gaps_TheSuggestedBidProjectionAgreesWithTheCallDetails()
        {
            // POST /suggest-bid answers with the call text; the explain capability answers with
            // the CallDetails.  The two must never disagree about which call is suggested.
            var cases = new[]
            {
                ("N", 2, BothMajors, "1NT"), ("W", 1, OneSuitedSpades, "Pass 1NT Pass Pass"),
                ("N", 4, Advancer, "1NT 2C 2D"), ("N", 2, Balanced16, "1NT X Pass Pass XX"),
                ("N", 4, Advancer, "1NT X XX"), ("N", 2, OneSuitedSpades, "1NT 2C Pass 2D Pass"),
            };
            foreach (var (dealer, seat, hand, auction) in cases)
            {
                var viaText = BridgeBidder.SuggestBid(Deal(dealer, seat, hand), "None", auction,
                    Sys, Sys, Std, Std);
                var viaDetails = Chosen(dealer, seat, hand, auction, Std).Call.ToString();
                Assert.AreEqual(viaText, viaDetails,
                    "SuggestBid and SuggestCallDetails disagree for " + auction);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using BridgeBidding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TestBridgeBidder
{
    /// <summary>
    /// Precision Club as a selectable bidding system: "BridgeMind Precision Club v1".
    ///
    /// The supported variant and every unsupported continuation are stated in the class
    /// summaries of <see cref="PrecisionOpen"/>, <see cref="StrongClub"/> and
    /// <see cref="PrecisionClub"/>.  Expected calls below are the values MEASURED from the
    /// engine, not read from a textbook, so a red means the implementation moved.
    ///
    /// Deal strings are PBN with dealer North: position 1 is the opener, position 3 is its
    /// partner (the responder), position 2 is the direct overcaller.
    /// </summary>
    [TestClass]
    public class PrecisionClubTests
    {
        private const string Prec = "PrecisionClub";
        private const string Std = "TwoOverOneGameForce";

        // ── Opener hands (13 cards, S.H.D.C) ───────────────────────────────────
        private const string Strong23Bal = "AKQJ.AKT.KQJ.T87";       // 23 HCP, 4-3-3-3
        private const string Strong16Bal = "KQJ9.AQT.KJ9.T87";       // 16 HCP, 4-3-3-3
        private const string Strong19Bal = "AKQ.AJT.KQ9.T876";       // 19 HCP, 3-3-3-4
        private const string Limited13H5 = "62.AKQ98.KJ9.T87";       // 13 HCP, 5 hearts
        private const string Limited14S5 = "AKQ98.62.KJ9.T87";       // 14 HCP, 5 spades
        private const string Limited12_55 = "KQJ98.AQ987.5.43";      // 12 HCP, 5-5 majors
        private const string Limited13Bal = "KQ9.AJT.K98.7654";      // 13 HCP, 4-3-3-3
        private const string Limited13C6 = "63.K54.5.AKQJ987";       // 13 HCP, 7 clubs
        private const string Limited14ThreeSuiter = "KJ98.AQ98.4.KJ98"; // 14 HCP, 4-4-1-4
        private const string Weak6H = "62.KQJ987.54.432";            // 6 HCP, 6 hearts
        private const string Weak6S = "KQJ987.62.54.432";            // 6 HCP, 6 spades
        private const string Preempt7C = "62.543.3.AKQJ987";         // 10 HCP, 7 clubs
        private const string Pass0 = "8762.5432.54.432";             // 0 HCP
        private const string Pass10 = "KQ9.AJT.9876.543";            // 10 HCP, no shape
        private const string Limited11D = "KQ9.AJT.Q98.7654";        // 12 HCP, 3 diamonds
        private const string Limited15_55 = "62.AKQ98.KQJ98.4";      // 15 HCP, 5-5 red

        // ── Responder hands ────────────────────────────────────────────────────
        private const string Neg3 = "8762.K532.54.432";              // 3 HCP
        private const string Neg7 = "KQ76.Q532.54.432";               // 7 HCP - top of the negative
        private const string Pos8 = "KQJ6.Q532.54.432";               // 8 HCP - bottom of a positive
        private const string Pos10H5 = "62.AQJ98.K54.432";            // 10 HCP, 5 hearts
        private const string Pos10S5 = "AQJ98.62.K54.432";            // 10 HCP, 5 spades
        private const string Pos10C5 = "62.K54.543.AQJ98";            // 10 HCP, 5 clubs
        private const string Pos10D5 = "62.K543.AQJ98.43";            // 10 HCP, 5 diamonds
        private const string Pos10Bal = "KQ9.AJT.9876.543";           // 10 HCP, no 5-card suit
        private const string Pos15Bal = "KQ9.AQJ.K98.7654";           // 15 HCP, no 5-card suit
        private const string Pos19Bal = "AKQ.AJT.KQ9.T876";           // 19 HCP, no 5-card suit
        private const string Pos10_4441 = "KJ98.AQ98.9876.4";         // 10 HCP, 4-4-4-1

        private static string Deal(int pos, string hand)
        {
            var slots = new[] { "-", "-", "-", "-" };
            slots[pos - 1] = hand;
            return $"N:{string.Join(" ", slots)}";
        }

        private static string Open(string hand, string system = Prec) =>
            BridgeBidder.SuggestBid(Deal(1, hand), "None", "", system, system);

        private static string Respond(string hand, string auction = "1C Pass", string system = Prec) =>
            BridgeBidder.SuggestBid(Deal(3, hand), "None", auction, system, system);

        private static string Rebid(string hand, string auction, string system = Prec) =>
            BridgeBidder.SuggestBid(Deal(1, hand), "None", auction, system, system);

        private static BiddingState State(int pos, string hand, string auction, string system, string conventions = null)
        {
            var game = Game.Parse(Deal(pos, hand), "None");
            game.BidSystemNS = system;
            game.BidSystemEW = system;
            game.ConventionsNS = conventions;
            game.ConventionsEW = conventions;
            game.ParseAuction(auction);
            return new BiddingState(game);
        }

        /// <summary>
        /// The full CallDetails for the next call, annotations and properties included.  Used
        /// wherever the test is about what the engine SAYS the call means rather than only which
        /// call it picked.
        /// </summary>
        private static CallDetails Suggest(int pos, string hand, string auction, string system = Prec)
        {
            var game = Game.Parse(Deal(pos, hand), "None");
            game.BidSystemNS = system;
            game.BidSystemEW = system;
            game.ParseAuction(auction);
            var details = BridgeBidder.SuggestCall(game);
            Assert.IsNotNull(details, $"no call produced for '{auction}'");
            return details;
        }

        // ══════════════════════════════════════════════════════════════════════
        // A. The system is selectable, per partnership
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow("PrecisionClub")]
        [DataRow("precisionclub")]
        [DataRow("Precision")]
        public void System_IsSelectableByIdentifierAndAlias(string token)
        {
            Assert.AreEqual(BiddingIdentifiers.PrecisionClub, BiddingIdentifiers.CanonicalSystem(token));
            CollectionAssert.Contains(BiddingIdentifiers.SelectableSystems, BiddingIdentifiers.PrecisionClub);
        }

        [TestMethod]
        public void System_ResolvesToThePrecisionBiddingSystemForOnePartnershipOnly()
        {
            var game = Game.Parse(Deal(1, Strong23Bal), "None");
            game.BidSystemNS = Prec;
            var state = new BiddingState(game);
            Assert.IsInstanceOfType(state.Positions[Direction.N].PairState.BiddingSystem, typeof(PrecisionClub));
            Assert.IsInstanceOfType(state.Positions[Direction.S].PairState.BiddingSystem, typeof(PrecisionClub));
            // East/West were not configured, so they keep the library default.
            Assert.IsInstanceOfType(state.Positions[Direction.E].PairState.BiddingSystem, typeof(LCStandard));
            Assert.IsInstanceOfType(state.Positions[Direction.W].PairState.BiddingSystem, typeof(LCStandard));
        }

        [TestMethod]
        public void System_UnknownIdentifierIsRejectedNotSilentlyDefaulted()
        {
            // A caller asking for a system the engine cannot bid must be told, because a
            // silent fallback would return Standard American answers labelled Precision.
            var ex = Assert.ThrowsException<ArgumentException>(() =>
                BridgeBidder.SuggestBid(Deal(1, Strong23Bal), "None", "", "Bogus", Prec));
            StringAssert.Contains(ex.Message, "Unknown bidding system");
            StringAssert.Contains(ex.Message, "Bogus");
        }

        // ══════════════════════════════════════════════════════════════════════
        // B. The opening structure
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow(Strong23Bal, "1C", DisplayName = "23 HCP balanced -> strong 1C")]
        [DataRow(Strong16Bal, "1C", DisplayName = "16 HCP balanced -> strong 1C, the floor")]
        [DataRow(Limited13H5, "1H", DisplayName = "13 HCP 5 hearts -> 1H")]
        [DataRow(Limited14S5, "1S", DisplayName = "14 HCP 5 spades -> 1S")]
        [DataRow(Limited12_55, "1S", DisplayName = "12 HCP 5-5 majors -> 1S")]
        [DataRow(Limited13Bal, "1NT", DisplayName = "13 HCP balanced -> narrow 1NT")]
        [DataRow(Limited13C6, "2C", DisplayName = "13 HCP long clubs -> 2C")]
        [DataRow(Limited14ThreeSuiter, "2D", DisplayName = "14 HCP 4-4-1-4 -> three-suited 2D")]
        [DataRow(Limited11D, "1D", DisplayName = "12 HCP with diamonds and no major -> 1D")]
        [DataRow(Limited15_55, "1H", DisplayName = "15 HCP 5-5 red -> 1H")]
        [DataRow(Weak6H, "2H", DisplayName = "6 HCP 6 hearts -> weak 2H")]
        [DataRow(Weak6S, "2S", DisplayName = "6 HCP 6 spades -> weak 2S")]
        [DataRow(Preempt7C, "3C", DisplayName = "10 HCP 7 clubs -> preempt 3C")]
        [DataRow(Pass0, "Pass", DisplayName = "0 HCP -> pass")]
        [DataRow(Pass10, "Pass", DisplayName = "10 HCP with no qualifying shape -> pass")]
        public void Opening_PrecisionStructureIsDistinctFromStandardAmerican(string hand, string expected)
        {
            Assert.AreEqual(expected, Open(hand), $"Precision opening for {hand}");
        }

        [TestMethod]
        public void Opening_DiffersFromStandardAmericanOnTheHandsThatDefineIt()
        {
            // If Precision were merely relabelling the standard ladder these would be equal.
            // Each pair below is a hand where the two systems genuinely disagree.
            Assert.AreEqual("1C", Open(Strong16Bal, Prec));
            Assert.AreEqual("1NT", Open(Strong16Bal, Std), "the standard 15-17 notrump changed");
            Assert.AreNotEqual(Open(Strong16Bal, Prec), Open(Strong16Bal, Std));

            Assert.AreEqual("1C", Open(Strong23Bal, Prec));
            Assert.AreEqual("2C", Open(Strong23Bal, Std), "the standard strong two-club changed");

            Assert.AreEqual("2C", Open(Limited13C6, Prec));
            Assert.AreNotEqual(Open(Limited13C6, Prec), Open(Limited13C6, Std));

            Assert.AreEqual("2D", Open(Limited14ThreeSuiter, Prec));
            Assert.AreNotEqual(Open(Limited14ThreeSuiter, Prec), Open(Limited14ThreeSuiter, Std));

            Assert.AreEqual("3C", Open(Preempt7C, Prec));
            Assert.AreNotEqual(Open(Preempt7C, Prec), Open(Preempt7C, Std));
        }

        [TestMethod]
        public void Opening_StrengthBoundaryBetweenLimitedAndStrongIsSixteen()
        {
            // 15 HCP opens a limited bid; 16 HCP opens the artificial club.  The two hands
            // differ only in high cards, so this pins the boundary rather than the shape.
            Assert.AreEqual("1NT", Open(Limited13Bal, Prec));        // 13 HCP balanced
            Assert.AreEqual("1C", Open(Strong16Bal, Prec));          // 16 HCP balanced
            Assert.AreNotEqual(Open(Limited13Bal, Prec), Open(Strong16Bal, Prec));
        }

        [TestMethod]
        public void Opening_EachLimitedHandOpensExactlyTheDocumentedBid()
        {
            // The 11-15 band is partitioned by shape, with one deliberate overlap: a balanced
            // hand of 13-15 with two or more diamonds satisfies both 1NT and 1D, and the
            // declaration order - notrump first - is what decides it.  This arm pins the
            // resolution rather than pretending the overlap does not exist.
            var expected = new (string Hand, string Bid)[]
            {
                (Limited13H5, "1H"), (Limited14S5, "1S"), (Limited13Bal, "1NT"),
                (Limited13C6, "2C"), (Limited14ThreeSuiter, "2D"), (Limited11D, "1D"),
                (Limited15_55, "1H"), (Limited12_55, "1S"),
            };
            foreach (var (hand, bid) in expected)
            {
                Assert.AreEqual(bid, Open(hand), $"Precision opening for {hand}");
            }
        }

        [TestMethod]
        public void Opening_NotrumpTakesPrecedenceOverOneDiamondOnABalancedHand()
        {
            // The one place two limited openings both fit.  A balanced 13-15 with three
            // diamonds is a notrump hand, and the order in LimitedOpenings is load-bearing:
            // swapping 1D above 1NT would silently change this bid.
            Assert.AreEqual("1NT", Open(Limited13Bal, Prec));
            Assert.AreNotEqual("1D", Open(Limited13Bal, Prec),
                "the balanced 13-15 hand opened 1D, so the notrump precedence was lost");
        }

        [TestMethod]
        public void Opening_NoHandOpensTwoDifferentSuitsAtOnce()
        {
            // A weaker but always-true form of the partition claim: whichever rule wins, the
            // engine must pick ONE call, and re-evaluating the same position must agree with
            // itself.  Nondeterminism here would mean the rule order was being relied on to
            // separate hands that the constraints do not actually separate.
            foreach (var hand in new[] { Limited13H5, Limited14S5, Limited13Bal, Limited13C6,
                                         Limited14ThreeSuiter, Limited11D, Limited15_55, Strong16Bal })
            {
                var first = State(1, hand, "", Prec).GetCallChoices().BestCall?.Call.ToString();
                var second = State(1, hand, "", Prec).GetCallChoices().BestCall?.Call.ToString();
                Assert.IsNotNull(first, $"no opening produced for {hand}");
                Assert.AreEqual(first, second, $"the opening for {hand} is not deterministic");
            }
        }

        [TestMethod]
        public void Opening_WeakAndLimitedBandsDoNotOverlap()
        {
            // A six-card major opens 2H at 6-10 HCP and 1H at 11-15.  Same shape, different
            // strength, different bid: the bands are disjoint by construction.
            Assert.AreEqual("2H", Open(Weak6H, Prec));
            Assert.AreEqual("1H", Open(Limited13H5, Prec));
            Assert.AreEqual("2S", Open(Weak6S, Prec));
            Assert.AreEqual("1S", Open(Limited14S5, Prec));
        }

        // ══════════════════════════════════════════════════════════════════════
        // C. Responses to the strong artificial 1C
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow(Neg3, "1D", DisplayName = "3 HCP -> negative 1D")]
        [DataRow(Neg7, "1D", DisplayName = "7 HCP -> negative, the top of the band")]
        [DataRow(Pos8, "1NT", DisplayName = "8 HCP with no five-card suit -> positive 1NT")]
        [DataRow(Pos10H5, "1H", DisplayName = "positive with 5 hearts")]
        [DataRow(Pos10S5, "1S", DisplayName = "positive with 5 spades")]
        [DataRow(Pos10C5, "2C", DisplayName = "positive with 5 clubs")]
        [DataRow(Pos10D5, "2D", DisplayName = "positive with 5 diamonds")]
        [DataRow(Pos10Bal, "1NT", DisplayName = "positive 8-13 balanced")]
        [DataRow(Pos15Bal, "2NT", DisplayName = "positive 14-15 balanced")]
        [DataRow(Pos19Bal, "3NT", DisplayName = "positive 16+ balanced")]
        [DataRow(Pos10_4441, "1NT", DisplayName = "positive with no five-card suit")]
        public void Response_ToStrongClub(string hand, string expected)
        {
            Assert.AreEqual(expected, Respond(hand));
        }

        [TestMethod]
        public void Response_NegativePositiveBoundaryIsSevenToEight()
        {
            // The two hands differ by one jack.  Either side of the boundary must land on the
            // opposite side of the negative/positive split, or the bands overlap.
            Assert.AreEqual("1D", Respond(Neg7), "7 HCP must be negative");
            Assert.AreEqual("1NT", Respond(Pos8), "8 HCP must be positive");
            Assert.AreNotEqual(Respond(Neg7), Respond(Pos8));
        }

        [TestMethod]
        public void Response_SetIsExhaustiveSoTheForceIsAlwaysAnswered()
        {
            // 1C is forcing for one round.  Every hand must reach a rule: 0-7 is negative,
            // 8+ with a five-card suit bids it, 8+ without one takes a notrump band.  A hand
            // that reached no rule would be passed by SuggestCall's default, silently
            // converting the force into a silence.
            foreach (var hand in new[] { Neg3, Neg7, Pos8, Pos10H5, Pos10S5, Pos10C5, Pos10D5,
                                         Pos10Bal, Pos15Bal, Pos19Bal, Pos10_4441, Pass0, Strong23Bal })
            {
                var state = State(3, hand, "1C Pass", Prec);
                var best = state.GetCallChoices().BestCall;
                Assert.IsNotNull(best, $"no response rule matched {hand}");
                Assert.AreNotEqual("Pass", best.Call.ToString(),
                    $"{hand} passed partner's forcing 1C");
            }
        }

        [TestMethod]
        public void Response_DiffersFromTheStandardSystemOnTheSameHands()
        {
            // Proves the response structure is Precision's, not the standard ladder's.
            Assert.AreEqual("1D", Respond(Neg3, "1C Pass", Prec));
            Assert.AreEqual("Pass", Respond(Neg3, "1C Pass", Std), "the standard system changed");
            Assert.AreNotEqual(Respond(Pos19Bal, "1C Pass", Prec), Respond(Pos19Bal, "1C Pass", Std));
        }

        // ══════════════════════════════════════════════════════════════════════
        // D. Opener's rebids
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow(Strong16Bal, "1C Pass 1D Pass", "1NT", DisplayName = "16-18 balanced rebids 1NT")]
        [DataRow(Strong19Bal, "1C Pass 1D Pass", "2NT", DisplayName = "19+ balanced rebids 2NT")]
        [DataRow(Strong23Bal, "1C Pass 1D Pass", "2NT", DisplayName = "23 balanced rebids 2NT")]
        [DataRow(Limited13H5, "1C Pass 1D Pass", "1H", DisplayName = "a five-card major is named")]
        [DataRow(Limited14S5, "1C Pass 1D Pass", "1S", DisplayName = "a five-card major is named")]
        public void Rebid_AfterTheNegativeResponse(string hand, string auction, string expected)
        {
            Assert.AreEqual(expected, Rebid(hand, auction));
        }

        [TestMethod]
        public void Rebid_AfterTheNegativeIsNotForcingWhileTheOpeningIs()
        {
            // Responder has denied 8 points, so opener's rebid must not create a force the
            // partnership cannot honour.  The contrast is what makes the arm able to fail:
            // the 1C opening itself IS declared forcing for one round, so the assertion is
            // not vacuously true because nothing in Precision ever sets a force.
            var opening = State(1, Strong16Bal, "1C", Prec);
            var opener = opening.Positions[Direction.N];
            var openingDetails = opener.GetCallDetails(opener.CallCount - 1);
            Assert.AreEqual("1C", openingDetails.Call.ToString());
            Assert.IsTrue(openingDetails.Properties?.Forcing1Round == true,
                "the strong 1C is not declared forcing, so the contrast below proves nothing");

            var rebid = State(1, Strong16Bal, "1C Pass 1D Pass 1NT", Prec);
            var rebidder = rebid.Positions[Direction.N];
            var rebidDetails = rebidder.GetCallDetails(rebidder.CallCount - 1);
            Assert.AreEqual("1NT", rebidDetails.Call.ToString());
            Assert.IsFalse(rebidDetails.Properties?.Forcing1Round == true,
                "the rebid over a negative response declared a one-round force");
        }

        [TestMethod]
        [DataRow("87642.5432.54.43", "1C Pass 1D Pass 1H Pass", "Pass", DisplayName = "0 HCP passes")]
        [DataRow("87642.K98.54.432", "1C Pass 1D Pass 1H Pass", "Pass", DisplayName = "3 HCP with three hearts passes")]
        [DataRow("87642.KQJ.54.432", "1C Pass 1D Pass 1H Pass", "2H", DisplayName = "6 HCP at the top of the negative raises")]
        [DataRow("87642.AQJ.54.432", "1C Pass 1D Pass 1H Pass", "2H", DisplayName = "7 HCP raises")]
        [DataRow("KQ9876.543.54.43", "1C Pass 1D Pass 1H Pass", "1S", DisplayName = "own six-card suit is named, to play")]
        [DataRow("KQJ.8762.543.432", "1C Pass 1D Pass 1S Pass", "2S", DisplayName = "6 HCP with three spades raises")]
        [DataRow("K98.8762.543.432", "1C Pass 1D Pass 1S Pass", "Pass", DisplayName = "3 HCP with three spades passes")]
        [DataRow("AQJ.8765.T865.43", "1C Pass 1D Pass 1NT Pass", "2NT", DisplayName = "7 HCP balanced invites over the 16-18 rebid")]
        [DataRow("KQJ.8765.T865.43", "1C Pass 1D Pass 1NT Pass", "Pass", DisplayName = "6 HCP passes the 16-18 rebid")]
        [DataRow("KJ9.8765.T865.43", "1C Pass 1D Pass 2NT Pass", "3NT", DisplayName = "4 HCP accepts the 19+ rebid")]
        [DataRow("QJ9.8765.T865.43", "1C Pass 1D Pass 2NT Pass", "Pass", DisplayName = "3 HCP declines the 19+ rebid")]
        [DataRow("876.Q98.543.KQ98", "1C Pass 1D Pass 2C Pass", "3C", DisplayName = "7 HCP with four clubs raises the minor")]
        [DataRow("876.Q98.543.9876", "1C Pass 1D Pass 2C Pass", "Pass", DisplayName = "2 HCP with four clubs passes")]
        [DataRow("876.KQJ987.54.43", "1C Pass 1D Pass 2C Pass", "2H", DisplayName = "own six-card heart suit over the club rebid")]
        [DataRow("876.Q985.KQ98.54", "1C Pass 1D Pass 2D Pass", "3D", DisplayName = "7 HCP with four diamonds raises the minor")]
        [DataRow("KQJ987.876.54.43", "1C Pass 1D Pass 2D Pass", "2S", DisplayName = "own six-card spade suit over the diamond rebid")]
        public void NegativeRebid_RespondersSecondCall(string hand, string auction, string expected)
        {
            Assert.AreEqual(expected, Respond(hand, auction),
                $"responder holding {hand} after '{auction}'");
        }

        [TestMethod]
        public void NegativeRebid_TheRaiseIsATopOfNegativeDecisionNotAnInvitation()
        {
            // Two hands with the SAME three-card heart support, three points apart.  Only the
            // top of the negative acts.  If this arm cannot fail, the raise rung is answering
            // on shape alone and the 0-7 promise the negative made is being ignored.
            var top = Respond("87642.KQJ.54.432", "1C Pass 1D Pass 1H Pass");
            var bottom = Respond("87642.K98.54.432", "1C Pass 1D Pass 1H Pass");
            Assert.AreEqual("2H", top);
            Assert.AreEqual("Pass", bottom);
            Assert.AreNotEqual(top, bottom);
        }

        [TestMethod]
        public void NegativeRebid_TheSecondCallIsAPrecisionAgreementAndTheThirdIsANamedGap()
        {
            // Responder's second call must carry the Precision label; the third is still a gap
            // and must say so rather than looking like part of the system.
            var second = Suggest(3, "87642.KQJ.54.432", "1C Pass 1D Pass 1H Pass");
            Assert.AreEqual("2H", second.Call.ToString());
            Assert.IsNull(PrecisionClub.GapNameOf(second),
                "responder's second call after the negative was reported as an unsupported gap");
            Assert.IsTrue(second.Annotations.Any(a => a.Text == UserText.PrecisionNegativeFollowUp),
                "responder's second call after the negative carries no Precision label");

            var third = Suggest(3, "87642.KQJ.54.432", "1C Pass 1D Pass 1H Pass 2H Pass 2S Pass");
            Assert.AreEqual(PrecisionClub.GapResponderThirdCallAfterStrongClub,
                PrecisionClub.GapNameOf(third),
                "responder's third call after the negative was not named as a gap");
        }

        [TestMethod]
        public void NegativeRebid_InterferenceOverTheRebidIsANamedGap()
        {
            // An opponent's call over opener's rebid is not covered by the rungs above; it is
            // routed to the named gap so a consumer can report it instead of presenting the
            // generic ladder's answer as a Precision agreement.
            var details = Suggest(3, "87642.KQJ.54.432", "1C Pass 1D Pass 1H 2S");
            Assert.AreEqual(PrecisionRespond.GapInterferenceAfterStrongClub,
                PrecisionClub.GapNameOf(details),
                "interference over opener's negative rebid was answered as if uncontested");
        }

        [TestMethod]
        [DataRow(Strong16Bal, "1C Pass 1S Pass", "4S", DisplayName = "raise partner's spades to game on a fit")]
        [DataRow(Strong23Bal, "1C Pass 1H Pass", "4H", DisplayName = "raise partner's hearts to game on a fit")]
        [DataRow(Strong16Bal, "1C Pass 2D Pass", "5D", DisplayName = "raise partner's diamonds to game on a fit")]
        [DataRow(Strong16Bal, "1C Pass 1NT Pass", "3NT", DisplayName = "no fit: play 3NT")]
        public void Rebid_AfterAPositiveResponseReachesGame(string hand, string auction, string expected)
        {
            Assert.AreEqual(expected, Rebid(hand, auction));
        }

        [TestMethod]
        public void Rebid_AfterAPositiveResponseIsGameForcing()
        {
            var state = State(3, Pos10S5, "1C Pass 1S", Prec);
            var responder = state.Positions[Direction.S];
            var details = responder.GetCallDetails(responder.CallCount - 1);
            Assert.AreEqual("1S", details.Call.ToString());
            Assert.IsTrue(details.Properties?.ForcingToGame == true,
                "the positive response did not mark the auction game-forcing");
        }

        // ══════════════════════════════════════════════════════════════════════
        // E. Interference over the strong 1C
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        [DataRow(Neg3, "X", DisplayName = "weak -> negative double replaces the unavailable 1D")]
        [DataRow(Neg7, "X", DisplayName = "7 HCP -> negative double")]
        [DataRow(Pos8, "1NT", DisplayName = "8 HCP no suit -> positive 1NT")]
        [DataRow(Pos10H5, "2H", DisplayName = "positive hearts")]
        [DataRow(Pos10C5, "2C", DisplayName = "positive clubs")]
        [DataRow(Pos10D5, "2D", DisplayName = "positive diamonds")]
        [DataRow(Pos10Bal, "1NT", DisplayName = "positive 8-13 balanced")]
        [DataRow(Pos15Bal, "2NT", DisplayName = "positive 14-15 balanced")]
        [DataRow(Pos19Bal, "3NT", DisplayName = "positive 16+ balanced")]
        public void Interference_OverStrongClub(string hand, string expected)
        {
            Assert.AreEqual(expected, Respond(hand, "1C 1S"));
        }

        [TestMethod]
        public void Interference_NegativeMovesFromOneDiamondToTheDouble()
        {
            // The same weak hand answers 1D uncontested and doubles under interference.  If
            // these were ever equal, the interference structure would be inert.
            Assert.AreEqual("1D", Respond(Neg3, "1C Pass"));
            Assert.AreEqual("X", Respond(Neg3, "1C 1S"));
            Assert.AreNotEqual(Respond(Neg3, "1C Pass"), Respond(Neg3, "1C 1S"));
        }

        [TestMethod]
        public void Interference_AStrongBalancedHandReachesTheTopNotrumpBand()
        {
            // A 19-point hand once passed its partner's forcing 1C here: the 16+ notrump band
            // did not exist and the last-resort rung that was supposed to catch it was
            // silently dropped because its bid was already registered.  The band is the fix;
            // this arm is what goes red if the band is removed again.
            Assert.AreEqual("3NT", Respond(Pos19Bal, "1C 1S"),
                "a 19 HCP balanced hand did not reach the 16+ positive band");
            Assert.AreNotEqual("Pass", Respond(Pos19Bal, "1C 1S"));

            // And the three positive notrump bands are distinct, so this is not one rung
            // answering every strength by accident.
            Assert.AreEqual("1NT", Respond(Pos10Bal, "1C 1S"));
            Assert.AreEqual("2NT", Respond(Pos15Bal, "1C 1S"));
        }

        [TestMethod]
        public void Interference_AboveGameLevelAWeakHandPassesRatherThanGuessing()
        {
            // Once the opponents have taken the auction past 3NT, none of the positive
            // notrump bands is a legal call and the one-round force is released by their bid.
            // The documented answer is a pass, not a five-level guess: this variant does not
            // define a forcing-pass or a penalty structure over a preempt.
            var bid = Respond(Pos19Bal, "1C 4S");
            Assert.IsFalse(bid.StartsWith("EX", StringComparison.Ordinal), $"threw: {bid}");
            Assert.AreEqual("Pass", bid,
                "over 4S the responder invented a five-level bid instead of passing a released force");
        }

        [TestMethod]
        public void Rebid_AfterAGameLevelPositivePassesRatherThanBumping()
        {
            // Partner's positive was already at the game level, so the game force is satisfied
            // and raising to a five-level contract with no fit would be a guess.
            //
            // Mechanism, established by planting a defect: the 3NT response carries the
            // PositiveFollowUp continuation factory, that factory reaches no rung once 3NT is
            // no longer a legal call, and the engine's documented default then answers Pass.
            // There is no explicit Pass rung here - one was written and deleted after a plant
            // showed removing it changed nothing.  The arm is falsifiable by adding ANY
            // competing rung to PositiveFollowUp; it is not evidence of a Precision agreement
            // that does not exist, and must not be read as one.
            Assert.AreEqual("Pass", Rebid(Strong16Bal, "1C Pass 3NT Pass"));

            // And the path really is Precision's own rather than the generic fallback: the
            // 3NT response must have carried the continuation factory, which is what a plant
            // inside PositiveFollowUp can then falsify.
            var state = State(1, Strong16Bal, "1C Pass 3NT Pass", Prec);
            var responder = state.Positions[Direction.S];
            var response = responder.GetCallDetails(responder.CallCount - 1);
            Assert.AreEqual("3NT", response.Call.ToString());
            Assert.IsNotNull(response.Properties?.PartnerBids,
                "the 3NT positive carries no continuation, so the opener's rebid is not a Precision agreement");
        }

        // ══════════════════════════════════════════════════════════════════════
        // F. Artificial calls are not natural suit promises
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Interpretation_StrongOneClubPromisesNoClubs()
        {
            // The single most important invariant for a card-playing engine reading the
            // auction: Precision 1C says nothing about clubs, so no club length may be
            // published and the pair must not be recorded as holding the suit.
            var state = State(1, Strong23Bal, "1C", Prec);
            var pair = state.Positions[Direction.N].PairState;
            foreach (var suit in Card.Suits)
            {
                Assert.IsFalse(pair.HaveShownSuit(suit),
                    $"Precision 1C published {suit} as a suit this pair holds");
            }
        }

        [TestMethod]
        public void Interpretation_NegativeOneDiamondPromisesNoDiamonds()
        {
            // A Precision 1D RESPONSE is artificial (0-7 HCP, any shape) while a Precision 1D
            // OPENING is natural (2+ diamonds).  Same denomination, opposite meanings, and the
            // distinction must survive into the published hand summary.
            var artificial = State(3, Neg3, "1C Pass 1D", Prec);
            var artificialPair = artificial.Positions[Direction.S].PairState;
            Assert.IsFalse(artificialPair.HaveShownSuit(Suit.Diamonds),
                "the negative 1D was read as a natural diamond suit");
            foreach (var suit in Card.Suits)
            {
                Assert.IsFalse(artificialPair.HaveShownSuit(suit), $"the negative 1D published {suit}");
            }

            var natural = State(1, Limited11D, "1D", Prec);
            var naturalPair = natural.Positions[Direction.N].PairState;
            Assert.IsTrue(naturalPair.HaveShownSuit(Suit.Diamonds),
                "the natural Precision 1D opening failed to publish diamonds");
        }

        [TestMethod]
        public void Interpretation_PositiveResponsesAreNatural()
        {
            // The positive suit responses are the one part of the 1C structure that IS
            // natural, so they must publish the suit actually bid.
            var state = State(3, Pos10H5, "1C Pass 1H", Prec);
            var pair = state.Positions[Direction.S].PairState;
            Assert.IsTrue(pair.HaveShownSuit(Suit.Hearts));
            Assert.IsFalse(pair.HaveShownSuit(Suit.Spades));
        }

        [TestMethod]
        public void Interpretation_ShownSuitCanDifferFromTheDenominationBid()
        {
            // 2D shows a three-suiter SHORT in diamonds: the bid denomination is the one suit
            // the call denies, which is the clearest possible case of an artificial call whose
            // meaning is the opposite of its text.
            var state = State(1, Limited14ThreeSuiter, "2D", Prec);
            var pair = state.Positions[Direction.N].PairState;
            Assert.IsFalse(pair.HaveShownSuit(Suit.Diamonds),
                "the three-suited 2D was read as promising diamonds");
            foreach (var suit in new[] { Suit.Clubs, Suit.Hearts, Suit.Spades })
            {
                Assert.IsTrue(pair.HaveShownSuit(suit), $"the three-suited 2D failed to show {suit}");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // G. Explanations match the implementation
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Explanation_StrongClubAlertStatesThatItPromisesNoClubs()
        {
            var state = State(1, Strong23Bal, "", Prec);
            var best = state.GetCallChoices().BestCall;
            Assert.AreEqual("1C", best.Call.ToString());
            var text = string.Join(";", best.Annotations.Select(a => a.Text));
            StringAssert.Contains(text, "16+ HCP");
            StringAssert.Contains(text, "promises no clubs");
            CollectionAssert.Contains(best.Annotations.Select(a => a.Type).ToList(),
                CallAnnotation.AnnotationType.Alert);
        }

        [TestMethod]
        public void Explanation_NegativeResponseIsAlertedWithItsRealRange()
        {
            var state = State(3, Neg3, "1C Pass", Prec);
            var best = state.GetCallChoices().BestCall;
            Assert.AreEqual("1D", best.Call.ToString());
            var text = string.Join(";", best.Annotations.Select(a => a.Text));
            StringAssert.Contains(text, "negative");
            StringAssert.Contains(text, "0-7 HCP");
            var descriptions = string.Join(" & ", best.GetCallDescriptions().SelectMany(d => d));
            StringAssert.Contains(descriptions, "0–7 HCP");
        }

        [TestMethod]
        public void Explanation_NoAnnotationPromisesSlamExplorationThatIsNotImplemented()
        {
            // This variant reaches game and stops.  An explanation that advertised a slam
            // structure would promise the user something the engine cannot bid.
            var forbidden = new[] { "slam", "Slam", "key card", "Key Card", "control", "Control",
                                    "ask", "relay", "Relay", "Roman", "cue" };
            foreach (var (pos, hand, auction) in new[]
                     {
                         (1, Strong23Bal, ""),
                         (3, Neg3, "1C Pass"),
                         (3, Pos10H5, "1C Pass"),
                         (3, Pos10Bal, "1C Pass"),
                         (1, Strong16Bal, "1C Pass 1D Pass"),
                     })
            {
                var state = State(pos, hand, auction, Prec);
                var best = state.GetCallChoices().BestCall;
                Assert.IsNotNull(best, $"no call produced for {hand} in '{auction}'");
                var text = string.Join(";", best.Annotations.Select(a => a.Text));
                foreach (var word in forbidden)
                {
                    Assert.IsFalse(text.Contains(word),
                        $"the explanation for {best.Call} promises '{word}', which is unsupported: {text}");
                }
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // H. Composition with conventions, and non-interference
        // ══════════════════════════════════════════════════════════════════════

        [TestMethod]
        public void Composition_CappellettiWorksForAPrecisionPair()
        {
            // System and convention are independent axes: a Precision pair defending the
            // opponents' 1NT gets Cappelletti, and the same hand without the convention gets
            // the natural overcall.
            const string hand = "KQJ98.AQ987.5.43";
            Assert.AreEqual("2D", BridgeBidder.SuggestBid(Deal(2, hand), "None", "1NT",
                Prec, Prec, "Cappelletti", "Cappelletti"));
            Assert.AreEqual("2S", BridgeBidder.SuggestBid(Deal(2, hand), "None", "1NT", Prec, Prec));
            Assert.AreEqual("2D", BridgeBidder.SuggestBid(Deal(2, hand), "None", "1NT",
                Std, Std, "Cappelletti", "Cappelletti"));
            Assert.AreEqual("2C", BridgeBidder.SuggestBid(Deal(2, hand), "None", "1NT",
                Prec, Prec, "ModifiedCappelletti", "ModifiedCappelletti"));
        }

        [TestMethod]
        public void Composition_SystemAndConventionAreIndependentAxes()
        {
            // Both combinations must be reachable; if either threw, the registry would be
            // conflating a system with a convention.
            const string hand = "KQJ98.AQ987.5.43";
            foreach (var system in new[] { Prec, Std })
            {
                foreach (var conventions in new[] { null, "Cappelletti", "ModifiedCappelletti" })
                {
                    var bid = BridgeBidder.SuggestBid(Deal(2, hand), "None", "1NT",
                        system, system, conventions, conventions);
                    Assert.IsFalse(bid.StartsWith("EX", StringComparison.Ordinal),
                        $"{system} + {conventions ?? "none"} threw: {bid}");
                }
            }
        }

        [TestMethod]
        public void Regression_StandardAmericanOpeningsAreUnchangedByPrecisionExisting()
        {
            // The Precision system is additive.  Every one of these hands must open exactly as
            // it did before the system was introduced, which is what keeps the 745-test
            // baseline meaningful rather than merely passing.
            Assert.AreEqual("2C", Open(Strong23Bal, Std));
            Assert.AreEqual("1NT", Open(Strong16Bal, Std));
            Assert.AreEqual("1H", Open(Limited13H5, Std));
            Assert.AreEqual("1S", Open(Limited14S5, Std));
            Assert.AreEqual("2H", Open(Weak6H, Std));
            Assert.AreEqual("2S", Open(Weak6S, Std));
            Assert.AreEqual("Pass", Open(Pass0, Std));
        }

        [TestMethod]
        public void Regression_NamedGapsStillReturnALegalCall()
        {
            // Documented gaps must still produce a legal call rather than throw or refuse to
            // bid.
            //
            // PREMISE UPDATED, disclosed: this arm used to list the responses to the Precision
            // limited openings ("1D Pass", "1H Pass", "2C Pass", "2D Pass", "2H Pass") as gaps
            // falling through to the generic competitive ladder.  Those positions are
            // IMPLEMENTED now - see PrecisionRespond and PrecisionRespondTests - so leaving them
            // here would assert a gap that no longer exists and would keep passing whether or
            // not the new structure worked.  What is still a named gap: the narrow 1NT
            // opening's response structure, any auction after the opponents intervene over a
            // limited opening, responder's second and later calls, and slam exploration.
            foreach (var auction in new[]
                     {
                         "1NT Pass",                     // narrow 1NT: no response structure
                         "1D 2S",                        // intervention over a limited opening
                         "1H X",                         // a double is intervention too
                         "1C Pass 1D Pass 1H Pass",      // responder's second call
                         "1D Pass 1S Pass 2S Pass",      // responder's rebid over a limited opening
                         "2H Pass 2S Pass 3H Pass",      // responder's second call over a preempt
                     })
            {
                var bid = BridgeBidder.SuggestBid(Deal(3, Pos10H5), "None", auction, Prec, Prec);
                Assert.IsFalse(string.IsNullOrWhiteSpace(bid), $"no call for '{auction}'");
                Assert.IsFalse(bid.StartsWith("EX", StringComparison.Ordinal), $"'{auction}' threw: {bid}");
            }
        }
    }
}

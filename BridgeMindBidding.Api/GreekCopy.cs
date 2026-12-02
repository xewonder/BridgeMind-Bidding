using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BridgeMindBidding.Api;

/// <summary>
/// ══════════════════════════════════════════════════════════════════════════════
///  PROVENANCE - READ THIS BEFORE USING ANY STRING IN THIS FILE
/// ══════════════════════════════════════════════════════════════════════════════
/// The BridgeBidding engine carries NO Greek text of any kind.
/// <c>BridgeBidding.UserText</c> holds English strings only, and GET /bidding-options
/// publishes <c>explanations.languages = ["en"]</c> together with an explicit note that no
/// Greek explanation text exists anywhere in the engine.
///
/// Every string in this file is therefore NEW COPY, authored for the definitions export so
/// that a Greek-speaking Tutor / Live Coach has something to show.  It is:
///   - NOT engine-sourced, and must never be presented as if it were;
///   - NOT reviewed by the owner;
///   - marked <c>engineSourced: false, reviewedByOwner: false</c> wherever it is emitted.
///
/// Where a sentence can be composed from measured engine data (suits shown, point ranges,
/// forcing) it is composed here by <see cref="Compose"/> rather than written out, so the
/// Greek cannot contradict the engine even in principle.  Only the sentences that name a
/// ROLE or explain a PURPOSE are hand-written, and those are held in the two dictionaries
/// below so a reviewer has exactly one place to read.
///
/// REGISTER: matched against the read-only Greek locales of greta-bidding-integration
/// (src/locales/el/glossary.json and settings.json).  Terms reused verbatim from there are
/// listed in <see cref="AttestedTerms"/>; terms this file introduces that are NOT attested
/// in those locales are listed in <see cref="UnattestedTerms"/> and are the ones a reviewer
/// should look at hardest.
/// ══════════════════════════════════════════════════════════════════════════════
/// </summary>
public static class GreekCopy
{
    /// <summary>Greek terminology lifted verbatim from greta-bidding-integration's el locales.</summary>
    public static readonly IReadOnlyDictionary<string, string> AttestedTerms =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["major"] = "μαζέρ",
            ["minor"] = "μινέρ",
            ["double"] = "Κοντρέ",
            ["redouble"] = "Ρεκοντρέ",
            ["pass"] = "Πάσο",
            ["game"] = "Μανς",
            ["slam"] = "Σλαμ",
            ["forcing"] = "Επιτακτικό",
            ["overcall (noun)"] = "παρέμβαση",
            ["opening"] = "άνοιγμα",
            ["opener"] = "ανοίξας",
            ["responder"] = "απαντών",
            ["advancer"] = "συνεχίζων",
            ["run-out"] = "φυγή",
            ["ask"] = "ερώτημα",
            ["artificial"] = "τεχνητό",
            ["suit"] = "χρώμα",
            ["long suit"] = "μακρύ χρώμα",
            ["distribution / shape"] = "κατανομή",
            ["rebid"] = "επαναδήλωση",
            ["penalty"] = "τιμωρητικό",
            ["Spades"] = "Πίκες",
            ["Hearts"] = "Κούπες",
            ["Diamonds"] = "Καρά",
            ["Clubs"] = "Σπαθιά",
            ["No Trump"] = "Χωρίς Ατού",
        };

    /// <summary>
    /// Terms this file had to introduce because the existing Greek locales do not carry them.
    /// These are the strings most in need of owner review.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> UnattestedTerms =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["balanced"] = "ισορροπημένη κατανομή",
            ["relay"] = "ρελέ",
            ["natural"] = "φυσικό",
            ["invitational"] = "προσκλητικό",
            ["preference"] = "προτίμηση",
            ["support"] = "στήριξη",
            ["overcaller"] = "παρεμβαίνων",
            ["to play (final contract)"] = "για τελικό συμβόλαιο",
            ["one round"] = "για έναν γύρο",
            ["points"] = "πόντοι",
            ["weak"] = "αδύναμο",
            ["undisclosed second suit"] = "δεύτερο χρώμα που δεν κατονομάζεται",

            // Added with the fundamentals copy, for the six positions that had no Greek at all.
            // None of these is attested in greta-bidding-integration's el locales, so every one of
            // them is wording the owner has to read before it can be called reviewed.
            ["interference (their call over ours)"] = "παρεμβολή",
            ["doubled"] = "διπλό",
            ["redoubled"] = "αναποδ",
            ["shortness"] = "κοντοστάσια",
            ["takeout (as a promise)"] = "ζήτημα χρώματος (takeout)",
            ["values (honour strength)"] = "φύλλα",
            ["passed hand"] = "χέρι που έχει περάσει",
            ["to leave a contract in"] = "αφήνουμε μέσα",
        };

    private static readonly Dictionary<string, string> SuitEl = new(StringComparer.Ordinal)
    {
        ["Spades"] = "Πίκες",
        ["Hearts"] = "Κούπες",
        ["Diamonds"] = "Καρά",
        ["Clubs"] = "Σπαθιά",
    };

    // ── Hand-written Greek, keyed by ROLE, not by denomination ─────────────────
    // Keying by role is deliberate and load-bearing: the same denomination means a different
    // thing under each variant, so a table keyed by call name would either be wrong for one
    // variant or would have to be duplicated and kept in step.  A table keyed by role is
    // correct for both and makes the role dispatch visible in the copy itself.
    private static readonly Dictionary<string, (string Alert, string Short)> ByRole =
        new(StringComparer.Ordinal)
        {
            ["penaltyDouble"] = (
                "Cappelletti: τιμωρητικό Κοντρέ στο 1NT",
                "Τιμωρητικό Κοντρέ. Δείχνει τουλάχιστον τα φύλλα του ανοίξαντα στο 1NT (15+ HCP) και " +
                "ισορροπημένη κατανομή. Είναι η μόνη δήλωση της οικογένειας που δεσμεύει ένα " +
                "ισορροπημένο δυνατό χέρι, οπότε ένα ακανόνιστο χέρι με τους ίδιους πόντους " +
                "κατεβαίνει στα σκαλοπάτια της δεύτερης πίστας."),
            ["oneLongSuit"] = (
                "Cappelletti: ένα μακρύ χρώμα (6+), οποιαδήποτε ονομασία",
                "Τεχνητή δήλωση. Δείχνει ένα μακρύ χρώμα με 6+ φύλλα, σε οποιαδήποτε από τις τέσσερις " +
                "ονομασίες. Η ονομασία που δηλώνεται ΔΕΝ κατονομάζει το χρώμα: το χέρι μπορεί να είναι " +
                "οποιοδήποτε από τα τέσσερα, και το ρελέ του συνεχίζοντα είναι αυτό που αναγκάζει τον " +
                "παρεμβαίνοντα να κατονομάσει το χρώμα του. Το Πάσο του συνεχίζοντα πάνω σε αυτή τη " +
                "δήλωση δείχνει 6+ φύλλα στην ονομασία που δηλώθηκε και ζητά διόρθωση αν το χρώμα του " +
                "παρεμβαίνοντα είναι άλλο."),
            ["bothMajors"] = (
                "Cappelletti: 5-5 ή καλύτερα και στα δύο μαζέρ",
                "Τεχνητή δήλωση. Δείχνει 5-5 ή καλύτερα και στα δύο μαζέρ. Προσοχή: η ονομασία που " +
                "δηλώνεται δεν είναι κανένα από τα δύο μαζέρ, οπότε το Πάσο του συνεχίζοντα πάνω της " +
                "υπόσχεται μήκος στην ονομασία που δηλώθηκε και όχι σε κάποιο μαζέρ."),
            ["majorAndMinor:hearts"] = (
                "Cappelletti: 5+ Κούπες και ένα 5+ μινέρ",
                "Δείχνει 5+ Κούπες και ένα 5+ μινέρ, το οποίο δεν κατονομάζεται. Εδώ η ονομασία που " +
                "δηλώνεται είναι φυσική κατά το ήμισυ: οι Κούπες είναι πραγματικά το χρώμα της δήλωσης, " +
                "ενώ το μινέρ μένει αδιευκρίνιστο ώσπου ο συνεχίζων να ρωτήσει με 2NT."),
            ["majorAndMinor:spades"] = (
                "Cappelletti: 5+ Πίκες και ένα 5+ μινέρ",
                "Δείχνει 5+ Πίκες και ένα 5+ μινέρ, το οποίο δεν κατονομάζεται. Οι Πίκες είναι το φυσικό " +
                "κομμάτι της δήλωσης, το μινέρ μένει αδιευκρίνιστο ώσπου ο συνεχίζων να ρωτήσει με 2NT."),
            ["bothMinors"] = (
                "Cappelletti: 5-5 ή καλύτερα και στα δύο μινέρ",
                "Τεχνητή δήλωση. Δείχνει 5-5 ή καλύτερα και στα δύο μινέρ. Ο συνεχίζων διαλέγει το " +
                "καλύτερο μινέρ στο επίπεδο τρία για τελικό συμβόλαιο."),
        };

    /// <summary>
    /// Greek alert/short text for one overcall, resolved through its measured ROLE.
    /// <paramref name="variantLabel"/> is prefixed so an opponent is always told WHICH of the
    /// two agreements is in use - the same rule the engine's own English alert follows.
    /// </summary>
    public static (string Alert, string Short) ForOvercall(string role, string variantLabel)
    {
        if (!ByRole.TryGetValue(role, out var copy))
        {
            return ($"{variantLabel}: δήλωση που το ρελέ δεν ταξινόμησε",
                    "Η μηχανή προσφέρει αυτή τη δήλωση αλλά καμία αρχετυπική κατανομή δεν την παρήγαγε, " +
                    "οπότε ο ρόλος της δεν μετρήθηκε. Μην την περιγράψετε στον χρήστη.");
        }
        // Replace the neutral family prefix with the variant actually in use, exactly as the
        // engine does for its English alert text.
        var alert = copy.Alert.StartsWith("Cappelletti:", StringComparison.Ordinal)
            ? variantLabel + ":" + copy.Alert.Substring("Cappelletti".Length + 1)
            : copy.Alert;
        return (alert, copy.Short);
    }

    // ── Hand-written Greek for each continuation block, keyed by a stable key ──
    private static readonly Dictionary<string, string> BlockPurpose = new(StringComparer.Ordinal)
    {
        ["advancerAfterOneSuited"] =
            "Απαντήσεις του συνεχίζοντα μετά τη δήλωση ενός μακρού χρώματος. Το ρελέ είναι επιτακτικό " +
            "για έναν γύρο και υποχρεώνει τον παρεμβαίνοντα να κατονομάσει το χρώμα του.",
        ["advancerAfterBothMajors"] =
            "Απαντήσεις του συνεχίζοντα μετά τη δήλωση των δύο μαζέρ. Ο παρεμβαίνων έχει υποσχεθεί πέντε " +
            "φύλλα σε κάθε μαζέρ, οπότε τρία φύλλα φτάνουν ήδη για οκτάφυτη συμφωνία.",
        ["advancerAfterHeartsAndMinor"] =
            "Απαντήσεις του συνεχίζοντα μετά τη δήλωση Κούπες και μινέρ. Το 2NT είναι ερώτημα για το " +
            "μινέρ και είναι επιτακτικό για έναν γύρο.",
        ["advancerAfterSpadesAndMinor"] =
            "Απαντήσεις του συνεχίζοντα μετά τη δήλωση Πίκες και μινέρ. Το 2NT είναι ερώτημα για το " +
            "μινέρ και είναι επιτακτικό για έναν γύρο.",
        ["advancerAfterBothMinors"] =
            "Απαντήσεις του συνεχίζοντα μετά τη δήλωση των δύο μινέρ. Η προτίμηση στο επίπεδο τρία είναι " +
            "για τελικό συμβόλαιο, ενώ το επίπεδο τέσσερα χρειάζεται τεσσάρων φύλλων στήριξη.",
        ["advancerAfterPenaltyDouble"] =
            "Απαντήσεις του συνεχίζοντα μετά το τιμωρητικό Κοντρέ. Το Πάσο παίζει άμυνα, ενώ μια δήλωση " +
            "στο επίπεδο δύο είναι αδύναμη φυγή.",
        ["overcallerRelayAnswer"] =
            "Ο παρεμβαίνων κατονομάζει το εξάφυλλο χρώμα του σε απάντηση στο ρελέ. Το χρώμα προέρχεται " +
            "από το χέρι και όχι από τη δήλωση - αυτός είναι ο λόγος ύπαρξης της σύμβασης.",
        ["overcallerCorrectionAfterPass"] =
            "Η διόρθωση του παρεμβαίνοντα αφότου ο συνεχίζων πέρασε τη δήλωση ενός μακρού χρώματος. Το " +
            "Πάσο του συνεχίζοντα υποσχέθηκε μήκος στην ονομασία που δηλώσαμε, οπότε αν αυτό δεν είναι " +
            "το δικό μας χρώμα πρέπει να το πούμε.",
        ["overcallerMinorAskAnswer"] =
            "Ο παρεμβαίνων κατονομάζει το μινέρ σε απάντηση στο ερώτημα 2NT. Το ερώτημα είναι επιτακτικό " +
            "για έναν γύρο, οπότε αυτή η θέση πρέπει πάντα να παράγει δήλωση.",
        ["overcallerMajorInviteAnswer"] =
            "Ο παρεμβαίνων απαντά στο ισορροπημένο προσκλητικό για Μανς μετά τη δήλωση των δύο μαζέρ: " +
            "αρνείται με 3 Κούπες στο ελάχιστο, αποδέχεται με 4 Κούπες στο μέγιστο.",

        // ── The six fundamentals positions ───────────────────────────────────
        // Keyed by POSITION, exactly as the export keys its blocks, so the same sentence is correct
        // under both treatments. Each says what the engine's own annotations for the position claim.
        ["passedHandOverTheirOneNotrump"] =
            "Τα σκαλοπάτια της Cappelletti σε χέρι που έχει περάσει, όταν η επιπλέον συμφωνία " +
            "CappellettiAfterPass είναι ενεργή. Η αρχή είναι ίδια με το μη πασαμένο χέρι, με μία " +
            "αρχή-διαφορά: το Κοντρέ είναι ζήτημα χρώματος και το τιμωρητικό σκαλοπάτι δεν υπάρχει.",
        ["passedHandAgreementOffNaturalLadder"] =
            "Το ίδιο χέρι που έχει περάσει χωρίς τη συμφωνία CappellettiAfterPass - η προεπιλογή, " +
            "άρη στην κάθε αιτήματα που δεν στέλνουν το token μένουν αναλλοίωτα. Εδώ ορίζει η " +
            "φυσική/αγωνιστική κλιμάκα: είναι μοντελοποιημένη απάντηση, όχι κενό της σύμβασης.",
        ["advancerOverTheirInterference"] =
            "Ο συνεχίζων πάνω στην παρεμβολή των αντιπάλων μέσα στη δική μας σύμβαση. Η παρεμβολή " +
            "τους δεν σβήνει τη συμφωνία, οπότε αυτό δεν είναι η γενική ανταγωνιστική κλιμάκα.",
        ["overcallerRebidOverTheirInterference"] =
            "Ο παρεμβαίνων ξανά, πάνω στην παρεμβολή τους, με το ρελέ ή το ερώτημα του συνεχίζοντα " +
            "σε ισχύ: κατονομάζει το χρώμα που είχε ήδη υποσχεθεί.",
        ["advancerOverTheirRedouble"] =
            "Ο συνεχίζων πάνω στο αναποδ των αντιπάλων στο δικό μας τιμωρητικό Κοντρέ. Τα τεχνητά " +
            "σκαλοπάτια είναι σβηστά: μένουμε σε άμυνα, φεύγουμε φυσικά σε δικό μας χρώμα, ή παίζουμε " +
            "και τα δύο μινέρ.",
        ["doublerSecondTurnOverRedoubledOneNotrump"] =
            "Ο δεύτερος γύρος αυτού που κάναμε το Κοντρέ, πάνω στο αναποδ 1NT: Πάσο για να μείνει " +
            "μέσα, ή φυσική ελαφριά διαφυγή με μήκος.",
    };

    public static string ForBlock(string continuationKey) =>
        BlockPurpose.TryGetValue(continuationKey, out var text)
            ? text
            : "Δεν υπάρχει ελληνική περιγραφή για αυτό το μπλοκ συνεχείων.";

    // ── Per-call Greek for the continuation calls that carry convention meaning ──
    // Only the calls whose meaning cannot be composed from measured data are listed here.
    private static readonly Dictionary<string, string> CallOverrides = new(StringComparer.Ordinal)
    {
        ["advancerAfterOneSuited|relay"] =
            "Ρελέ: ερώτημα για το χρώμα του παρεμβαίνοντα. Επιτακτικό για έναν γύρο, χωρίς δική του " +
            "απαίτηση σε φύλλα - είναι το σκαλοπάτι που απαντά πάντα.",
        ["advancerAfterOneSuited|Pass"] =
            "Πάσο πάνω στη δήλωση ενός μακρού χρώματος: δείχνει 6+ φύλλα στην ονομασία που δηλώθηκε και " +
            "ζητά από τον παρεμβαίνοντα να διορθώσει στο δικό του χρώμα αν είναι διαφορετικό.",
        ["advancerAfterBothMajors|Pass"] =
            "Πάσο πάνω στη δήλωση των δύο μαζέρ: δείχνει 6+ φύλλα στην ονομασία που δηλώθηκε - η οποία " +
            "ΔΕΝ είναι κανένα από τα δύο μαζέρ που περιγράφει η δήλωση.",
        ["advancerAfterBothMajors|2NT"] =
            "Ισορροπημένο προσκλητικό για Μανς: ζητά από τον παρεμβαίνοντα να διαλέξει μαζέρ. Επιτακτικό " +
            "για έναν γύρο, γιατί ένα προσκλητικό που ο σύντροφος θα μπορούσε να περάσει θα άφηνε το " +
            "ζευγάρι στο 2NT ενώ υπάρχει γνωστή συμφωνία 5-5 σε μαζέρ δίπλα του.",
        ["advancerAfterHeartsAndMinor|2NT"] =
            "Ερώτημα για το μινέρ. Επιτακτικό για έναν γύρο, οπότε ο παρεμβαίνων υποχρεούται να το " +
            "κατονομάσει.",
        ["advancerAfterSpadesAndMinor|2NT"] =
            "Ερώτημα για το μινέρ. Επιτακτικό για έναν γύρο, οπότε ο παρεμβαίνων υποχρεούται να το " +
            "κατονομάσει.",
        ["advancerAfterPenaltyDouble|Pass"] =
            "Πάσο: παίζει άμυνα εναντίον του 1NT με Κοντρέ. Είναι η προεπιλογή με οτιδήποτε δεν είναι " +
            "εντελώς αδύναμο χέρι.",
        ["overcallerRelayAnswer|heartsPassModified"] =
            "Πάσο στο ρελέ: δείχνει Κούπες. Στην Modified Cappelletti η δήλωση ενός μακρού χρώματος είναι " +
            "το 2D, οπότε το φθηνότερο ρελέ είναι το 2H - πάνω από τις Κούπες - και δεν υπάρχει χώρος να " +
            "κατονομαστούν.",
        ["overcallerRelayAnswer|relayFallbackPass"] =
            "Πάσο ασφαλείας. Το ρελέ είναι επιτακτικό για έναν γύρο, οπότε η θέση πρέπει πάντα να παράγει " +
            "δήλωση· αυτό το σκαλοπάτι πιάνει ένα χέρι που καμία κατανομή δεν ταίριαξε. Δεν είναι μέρος " +
            "της συμφωνίας και δεν πρέπει να περιγράφεται ως τέτοιο.",
        ["overcallerMajorInviteAnswer|3H"] =
            "Άρνηση του προσκλητικού: ελάχιστος παρεμβαίνων, 7-12 HCP, με πέντε Κούπες.",
        ["overcallerMajorInviteAnswer|4H"] =
            "Αποδοχή του προσκλητικού: μέγιστος παρεμβαίνων, 13+ HCP, με πέντε Κούπες.",

        // ── The fundamentals the export used to publish no Greek for ──────────
        // Same rule as above: only the calls whose meaning cannot be composed from the measured
        // shape and strength are written out, and each key is a POSITION plus a call, never a
        // treatment, so the copy stays correct for both variants. Where a denomination carries a
        // different role in each variant (the cue-bid ask, the 2-level rungs) NO override is written
        // here and the measured composer is used instead, because a role-blind sentence keyed on the
        // denomination would be wrong for one of the two.
        // REGISTER: παρεμβαίνων / παρεμβαίνοντα = the OVERCALLER, συνεχίζων = the advancer,
        // παρεμβολή = the opponents' interference, διπλό = doubled, αναποδ = redoubled.
        ["passedHandOverTheirOneNotrump|Double"] =
            "Κοντρέ για takeout από χέρι που έχει περάσει: 7-17 HCP και τουλάχιστον τρία φύλλα σε κάθε " +
            "μη δηλωμένο χρώμα. Δεν είναι τιμωρητικό - το Πάσο στην αρχή της δημοπρασίας έχει ήδη αρνηθεί " +
            "φύλλα για άνοιγμα, γι' αυτό το σκαλοπάτι της τιμωρίας δεν προσφέρεται καν σε αυτή τη θέση.",
        ["passedHandOverTheirOneNotrump|Pass"] =
            "Πάσο: κανένα σκαλοπάτι της σύμβασης δεν ταιριάζει στο χέρι. Ο παρεμβαίνων που έχει ήδη " +
            "περάσει δεν δεσμεύει δύναμη άνω του ορίου πάσο, οπότε η απουσία δήλωσης δεν είναι σφάλμα.",
        ["passedHandAgreementOffNaturalLadder|Pass"] =
            "Πάσο. Σε αυτή τη θέση η Cappelletti ΔΕΝ είναι συμφωνημένη για χέρι που έχει περάσει: η " +
            "φυσική/αγωνιστική κλιμάκα ορίζει την απάντηση, και ο κινητήρας γράφει τον λόγο πάνω σε " +
            "κάθε δήλωση. Είναι μοντελοποιημένη απάντηση, όχι κενό της σύμβασης.",
        ["advancerOverTheirInterference|Pass"] =
            "Πάσο ως συνεχίζων πάνω στην παρεμβολή τους: δεν έχεις συμφωνία ούτε κάτι να περιγράψεις " +
            "αυτή τη στιγμή.",
        ["advancerOverTheirInterference|Double"] =
            "Κοντρέ ως συνεχίζων πάνω στην παρεμβολή τους: ζήτημα χρώματος στα μη δηλωμένα χρώματα " +
            "(takeout), με κοντοστάσια στο δικό τους - γι' αυτό δεν είναι Κοντρέ για φύλλα.",
        ["advancerOverTheirInterference|2NT"] =
            "2NT ως φυσικός ανταγωνιστικός προσκλητικός: 11-12, ισορροπημένο με κρατήμα. Εδώ δεν " +
            "είναι το τεχνητό νόημα της άμαχης ακολουθίας: η δική τους παρεμβολή πήρε τον χώρο που αυτό " +
            "θα χρειαζόταν.",
        ["overcallerRebidOverTheirInterference|Pass"] =
            "Πάσο ως παρεμβαίνων πάνω στην παρεμβολή τους: τίποτα να προσθέτήσεις τώρα· η σύμβαση " +
            "παραμένει σε ισχύ.",
        ["advancerOverTheirRedouble|Pass"] =
            "Πάσο πάνω στο αναποδ των αντιπάλων: μένουμε σε άμυνα στο 1NT με αναποδ. Είναι το συμβόλαιο " +
            "για το οποίο γίνεται ο λόγος, άρα και για το οποίο μπορείς να μείνεις.",
        ["advancerOverTheirRedouble|2NT"] =
            "2NT: φυγή με και τα δύο μινέρ, 4-4. Δεν είναι ούτε το προσκλητικό ούτε το ερώτημα για " +
            "μινέρ της άμαχης ακολουθίας - πάνω σε αναποδ 1NT τα τεχνητά σκαλοπάτια είναι σβηστά.",
        ["doublerSecondTurnOverRedoubledOneNotrump|Pass"] =
            "Πάσο: αφήνουμε μέσα το 1NT με αναποδ, 8+ HCP. Αυτός ήταν και ο λόγος του Κοντρέ.",
    };

    /// <summary>
    /// Composes the Greek description of one continuation call.  Where a hand-written override
    /// exists for <paramref name="overrideKey"/> it wins; otherwise the sentence is built from
    /// the MEASURED data (suits shown, point range, forcing flags) so it cannot disagree with
    /// the engine.
    /// </summary>
    /// <param name="overrideKey">"continuationKey|callName", or a distinguishing suffix the
    /// caller supplies when the same call name carries two different meanings in one block.</param>
    /// <param name="engineShows">
    /// The node's own engine-authored `shows` string, used for ONE purpose: to stop this sentence
    /// contradicting the data printed beside it. FIXED 2026-12-02 for a reported defect where 26
    /// nodes published e.g. `shows: "0-9 points | 3+ H"` while the Greek said "no named
    /// distribution". The two structured lists can legitimately be empty when the engine states the
    /// meaning through its call DESCRIPTIONS rather than through ShowHand()
    /// (CappellettiDefinitions.cs:1826 floors SuitsShown at PromisedLengthFloor=3, and ShowHand()
    /// yields nothing at all for a descriptor-only node), and in that case asserting "nothing is
    /// named" is false. Nothing is translated out of `engineShows` and no meaning is inferred from
    /// it: it is only tested for naming a distribution, so the honest fallback is to say that the
    /// engine's own description carries the meaning instead of claiming silence.
    /// </param>
    public static string Compose(string overrideKey, string callName, IReadOnlyList<string> suitsShown,
                                 int? pointsMin, int? pointsMax, bool forcing1Round, bool forcingToGame,
                                 string? engineShows = null)
    {
        if (CallOverrides.TryGetValue(overrideKey, out var text)) return text;

        // Does the engine's own description name a shape or a strength, even though the measured
        // lists are empty?  Only a suit MARKER or a numeric range counts. Deliberately narrow: a
        // prose description with no suit and no numbers must NOT suppress the honest "this rung
        // fires when nothing else fits" clause, or the fix would silence a true statement to make a
        // false one disappear.
        var engineNamesSomething = !string.IsNullOrWhiteSpace(engineShows) && (
            Regex.IsMatch(engineShows, "[\u2660\u2665\u2666\u2663]") ||
            Regex.IsMatch(engineShows, @"(?<![A-Za-z])[SHDC](?![A-Za-z])") ||
            Regex.IsMatch(engineShows, @"\d\s*\+\s*(?![A-Za-z])") ||
            Regex.IsMatch(engineShows, @"\d\s*[-–]\s*\d+"));

        var parts = new List<string>();
        if (callName == "Pass") parts.Add("Πάσο");
        else if (suitsShown.Count == 0 && engineNamesSomething)
        {
            // Do not claim "no named distribution" when the same node says otherwise.
            parts.Add("Το νόημα της δήλωσης το ορίζει η ίδια η περιγραφή της μηχανής (βλ. «shows» " +
                      "αυτού του κόμβου), όχι ξεχωριστά μετρημένο σχήμα");
        }
        else parts.Add($"Δείχνει {DescribeSuits(suitsShown)}");

        if (pointsMin != null)
        {
            parts.Add(pointsMax == null
                ? $"{pointsMin.Value}+ πόντοι"
                : $"{pointsMin.Value}-{pointsMax.Value} πόντοι");
        }
        if (forcing1Round) parts.Add("Επιτακτικό για έναν γύρο");
        else if (forcingToGame) parts.Add("Επιτακτικό μέχρι Μανς");
        else parts.Add("μη επιτακτικό");

        // No measured shape or strength, AND the engine's description names nothing either: only
        // then is "this rung fires when no other fits" the true statement.
        if (suitsShown.Count == 0 && pointsMin == null && !engineNamesSomething)
        {
            parts.Add("χωρίς δική του απαίτηση σε φύλλα: είναι το σκαλοπάτι που απαντά όταν κανένα " +
                      "άλλο δεν ταιριάζει");
        }
        return string.Join(" · ", parts) + ".";
    }

    private static string DescribeSuits(IReadOnlyList<string> suitsShown)
    {
        if (suitsShown.Count == 0) return "καμία κατονομαζόμενη κατανομή";
        return string.Join(" και ", suitsShown.Select(s => SuitEl.TryGetValue(s, out var el) ? el : s));
    }

    /// <summary>
    /// Greek for an overcall, composed from measured data. Kept separate from
    /// <see cref="ForOvercall"/> so the hand-written role prose and the measured figures can be
    /// shown side by side without one silently overwriting the other.
    /// </summary>
    public static string ComposeOvercall(string naturalness, IReadOnlyList<string> suitsShown,
                                         string? denominationBid, int? pointsMin, int? pointsMax,
                                         bool? balanced, bool forcing1Round)
    {
        var parts = new List<string>
        {
            naturalness switch
            {
                "artificial" => denominationBid == null
                    ? "Τεχνητή δήλωση."
                    : $"Τεχνητή δήλωση: η ονομασία {SuitOrNoTrump(denominationBid)} δεν περιγράφει το χέρι.",
                "naturalPlusUndisclosedSuit" =>
                    "Φυσική ως προς την ονομασία που δηλώνεται, με ένα δεύτερο χρώμα που δεν κατονομάζεται.",
                _ => "Φυσική δήλωση.",
            }
        };

        var shapes = suitsShown.Select(s => $"{s}").ToList();
        if (shapes.Count > 0) parts.Add($"Δείχνει {string.Join(" και ", shapes.Select(SuitOrNoTrump))}");
        else if (denominationBid != null) parts.Add("Δείχνει ένα από τα τέσσερα χρώματα, χωρίς να κατονομάζει ποιο");

        if (pointsMin != null)
        {
            parts.Add(pointsMax == null ? $"{pointsMin.Value}+ πόντοι" : $"{pointsMin.Value}-{pointsMax.Value} πόντοι");
        }
        if (balanced == true) parts.Add("ισορροπημένη κατανομή");
        if (balanced == false) parts.Add("ακανόνιστη κατανομή");
        parts.Add(forcing1Round ? "Επιτακτικό για έναν γύρο" : "μη επιτακτικό");
        return string.Join(" · ", parts) + ".";
    }

    private static string SuitOrNoTrump(string suit) =>
        SuitEl.TryGetValue(suit, out var el) ? el : suit;
}

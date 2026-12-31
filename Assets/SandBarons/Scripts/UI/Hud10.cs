using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.18: tracks in the sand, and the book of what was found at their end.</summary>
    public partial class Hud
    {
        public static readonly string[,] Places = {
            { "The merchant's cart", "Spices, oil and a ledger. The last line says: \"Today I sold a spoon to a young man. He says he will empty the desert. We laughed a lot.\"", "Το κάρο του εμπόρου", "Μπαχαρικά, λάδι κι ένα τεφτέρι. Η τελευταία γραμμή λέει: «Σήμερα πούλησα ένα κουταλάκι σε έναν νεαρό. Λέει πως θα αδειάσει την έρημο. Γελάσαμε πολύ.»" },
            { "The postman's motorcycle", "Forty letters that never arrived. One is for you: \"If you read this, bring back the ladder you borrowed.\"", "Η μηχανή του ταχυδρόμου", "Σαράντα γράμματα που δεν έφτασαν ποτέ. Το ένα είναι για σένα: «Αν το διαβάζεις, φέρε πίσω τη σκάλα που δανείστηκες.»" },
            { "The shrine of the worms", "Before anybody sold sand, they brought it here as a gift. The bowls are still warm.", "Το ιερό των σκουληκιών", "Πριν αρχίσει κάποιος να πουλάει άμμο, την έφερναν εδώ για δώρο. Τα μπολ είναι ακόμα ζεστά." },
            { "The smugglers' store", "Gold coins, two barrels and a note: \"Back in five minutes.\" The date on it is a hundred years old.", "Η αποθήκη των λαθρεμπόρων", "Χρυσά νομίσματα, δύο βαρέλια κι ένα σημείωμα: «Επιστρέφω σε πέντε λεπτά.» Η ημερομηνία είναι πριν από εκατό χρόνια." },
            { "Miss Evelyn's piano", "She ordered it by post and moved away before it came. It is only a little out of tune. Every key crunches.", "Το πιάνο της δεσποινίδας Έβελιν", "Το παράγγειλε με το ταχυδρομείο κι έφυγε πριν φτάσει. Είναι λίγο ξεκούρδιστο. Κάθε πλήκτρο τρίζει από την άμμο." },
            { "The telephone box", "The line still works. A voice says: \"All our operators are busy. You are number 48,211 in the queue.\"", "Ο τηλεφωνικός θάλαμος", "Η γραμμή δουλεύει ακόμα. Μια φωνή λέει: «Όλες οι γραμμές είναι απασχολημένες. Είστε ο αριθμός 48.211 στην αναμονή.»" },
            { "The stargazer's camp", "He drew every star over this desert, and in the corner a small square with the words: \"There is stone under here. I have seen it.\"", "Ο αστρονόμος", "Σχεδίασε κάθε αστέρι πάνω από αυτή την έρημο. Στη γωνία έχει ένα μικρό τετράγωνο με τις λέξεις: «Εδώ κάτω έχει πέτρα. Την είδα.»" },
            { "The optimist's boat", "Two oars, a rod and a life ring. Written on the seat: \"One day it will rain.\"", "Η βάρκα του αισιόδοξου", "Δύο κουπιά, ένα καλάμι κι ένα σωσίβιο. Στο κάθισμα γράφει: «Κάποια μέρα θα βρέξει.»" },
            { "Digger number one", "The first robot that was ever sent to dig. They gave it a spoon. Its counter stands at 9,999,999 and it looks happy.", "Ο εκσκαφέας νούμερο ένα", "Το πρώτο ρομπότ που έστειλαν να σκάψει. Του έδωσαν ένα κουταλάκι. Ο μετρητής του γράφει 9.999.999 και φαίνεται ευτυχισμένο." },
            { "The golden spoon", "The first Sand Baron began with a spoon, just like you. On the stone: \"It is only a lot of small spoonfuls.\"", "Το χρυσό κουταλάκι", "Ο πρώτος Βαρόνος της Άμμου ξεκίνησε με ένα κουταλάκι, όπως εσύ. Στην πέτρα γράφει: «Είναι απλώς πολλές μικρές κουταλιές.»" } };
        static string TrailText(int k) => k == World.TCamels ? L.T("Tracks of camels", "Ίχνη από καμήλες") : k == World.TFox ? L.T("Tracks of a fox", "Ίχνη αλεπούς") : k == World.TDrag ? L.T("Something heavy was dragged here", "Κάτι βαρύ σύρθηκε από εδώ") : k == World.TWorm ? L.T("The furrow of a small worm", "Αυλάκι από μικρό σκουλήκι") : L.T("Fresh footprints", "Φρέσκες πατημασιές");
        int placeN = -1; float placeT, trailT; long placePay; bool placeNew; public void Trail(int kind) { trailT = 120; Pop(TrailText(kind) + L.T(". Follow them before a storm comes", ". Ακολούθησέ τα πριν έρθει θύελλα"), 1); }
        public void Place(int n, long pay) { placeN = Mathf.Clamp(n, 0, Places.GetLength(0) - 1); placeT = 18; placePay = pay; trailT = 0; } public void TestPlace() => placeN = -1;
        /// <summary>Arrows to where the tracks begin and to what lies under your feet, and the page that was found.</summary>
        void Tracks(Player me)
        {
            bool now = Event.current.type == EventType.Repaint; if (w.trOn == 1 && !World.Below(me.y))
            {
                var c = new Color(1, .86f, .60f); float ex = w.trX - me.x, ez = w.trZ - me.z, dEnd = Mathf.Sqrt(ex * ex + ez * ez); if (now) trailT -= Time.deltaTime; if (trailT > 0) { w.TrailAt(.02f, out float x, out float z); float d = Mathf.Sqrt((x - me.x) * (x - me.x) + (z - me.z) * (z - me.z)); if (d < 7 || dEnd < 20) trailT = 0; else Point(new Vector3(x, w.f.Height(x, z) + .8f, z), TrailText(w.trKind), c, 6); }
                if (dEnd < 9 && !G.ctl.lookSecret) { float k = w.SecretCover; Point(new Vector3(w.trX, Mathf.Max(w.f.Height(w.trX, w.trZ), w.trY) + 1.3f, w.trZ), k > 0 ? L.T("Something is buried here. Dig: ", "Κάτι είναι θαμμένο εδώ. Σκάψε: ") + P1(Mathf.Max(.1f, k)) + L.T(" m of sand", " μ. άμμος") : L.T("E  look inside", "E  δες τι είναι"), k > 0 ? c : Green, 0); }
            }
            if (placeN < 0) return; if (now) placeT -= Time.deltaTime; if (placeT < 0) { placeN = -1; return; } float a = Mathf.Clamp01(placeT * 1.5f) * Mathf.Clamp01((18 - placeT) * 3), X = W / 2 - 400, Y = H - 372; Box(new Rect(X, Y, 800, 226), new Color(.88f, .80f, .64f, .97f * a)); Txt(new Rect(X + 34, Y + 18, 540, 40), L.T(Places[placeN, 0], Places[placeN, 2]), 30, new Color(.32f, .17f, .07f, a), true); Txt(new Rect(X + 580, Y + 20, 186, 36), "+$" + N(placePay), 27, new Color(.16f, .36f, .12f, a), true, TextAnchor.UpperRight);
            Txt(new Rect(X + 34, Y + 66, 732, 110), L.T(Places[placeN, 1], Places[placeN, 3]), 24, new Color(.16f, .10f, .06f, a), false, TextAnchor.UpperLeft, true); Txt(new Rect(X + 34, Y + 186, 732, 28), L.T("Hidden places: ", "Κρυμμένα μέρη: ") + w.SecretsFound + " / " + World.Secrets, 20, new Color(.45f, .30f, .16f, a), true);
        }
        // ---------------- the book
        int bookAt = -1; public void Book() { page = Page.Book; bookAt = -1; }
        void BookPage()
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .55f), false); float x = W / 2 - 640, y = 90; Box(new Rect(x, y, 1280, 860), new Color(Ink.r, Ink.g, Ink.b, .97f)); Txt(new Rect(x + 40, y + 22, 700, 54), L.T("Hidden places", "Κρυμμένα μέρη"), 42, Cream, true); Txt(new Rect(x + 800, y + 34, 370, 36), w.SecretsFound + " / " + World.Secrets, 30, Amber, true, TextAnchor.UpperRight); if (Btn(new Rect(x + 1200, y + 26, 48, 48), "X")) { page = Page.Goals; return; }
            for (int i = 0; i < World.Secrets; i++) { bool got = (w.secrets >> i & 1) != 0; var r = new Rect(x + 40 + i % 2 * 605, y + 100 + i / 2 * 94, 593, 84); bool over = r.Contains(Event.current.mousePosition); if (got && (over || bookAt < 0)) bookAt = i; Box(r, got ? bookAt == i ? new Color(.42f, .30f, .15f, .96f) : new Color(.26f, .185f, .10f, .96f) : new Color(.13f, .10f, .075f, .96f)); Txt(new Rect(r.x + 24, r.y, 50, 84), (i + 1).ToString(), 32, got ? Amber : Dim, true, TextAnchor.MiddleCenter); Txt(new Rect(r.x + 92, r.y, 486, 84), got ? L.T(Places[i, 0], Places[i, 2]) : "?", 27, got ? Cream : Dim, true, TextAnchor.MiddleLeft); }
            Box(new Rect(x + 40, y + 586, 1198, 236), new Color(.88f, .80f, .64f, .97f)); if (bookAt >= 0) { Txt(new Rect(x + 76, y + 608, 1120, 44), L.T(Places[bookAt, 0], Places[bookAt, 2]), 32, new Color(.32f, .17f, .07f), true); Txt(new Rect(x + 76, y + 662, 1126, 150), L.T(Places[bookAt, 1], Places[bookAt, 3]), 27, new Color(.16f, .10f, .06f), false, TextAnchor.UpperLeft, true); } else Txt(new Rect(x + 76, y + 600, 1126, 210), L.T("Now and then somebody leaves tracks in the sand. Follow them to their end and dig. A storm wipes them out.", "Πότε πότε κάποιος αφήνει ίχνη στην άμμο. Ακολούθησέ τα ως το τέλος και σκάψε. Η θύελλα τα σβήνει."), 27, new Color(.16f, .10f, .06f), false, TextAnchor.MiddleLeft, true);
        }
    }
}

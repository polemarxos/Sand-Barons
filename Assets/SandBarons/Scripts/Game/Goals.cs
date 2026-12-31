using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Achievements. They belong to the player, not to one desert, and open hats and suits.</summary>
    public class Goal { public string key, en, el, den, del; public System.Func<World, double> now; public double max = 1; public int hat = -1, suit = -1, trim = -1; public bool done; }
    public static class Goals
    {
        static readonly Dictionary<string, int> n = new Dictionary<string, int>(); public static readonly List<Goal> All = new List<Goal>(); static float t; static int gemsIn(World w) { int m = 0; foreach (var q in w.finds) if (q.taken && World.Below(q.y) && q.kind == FindKind.Gem) { var c = w.CaveAt(q.x, q.z); if (c != null) m |= 1 << c.id; } int k = 0; while (m > 0) { k += m & 1; m >>= 1; } return k; }
        static void G(string key, string en, string el, string den, string del, double max, System.Func<World, double> now, int hat = -1, int suit = -1, int trim = -1) => All.Add(new Goal { key = key, en = en, el = el, den = den, del = del, max = max, now = now, hat = hat, suit = suit, trim = trim });
        static int Count(World w, BKind k) { int c = 0; foreach (var b in w.list) if (b.kind == k) c++; return c; }
        static Goals()
        {
            G("spoon", "Blisters", "Φουσκάλες", "Dig 1,000 sand by hand", "Σκάψε 1.000 άμμο με το χέρι", 1000, w => N("spoon"));
            G("shovel", "Human digger", "Ανθρώπινος εκσκαφέας", "Dig 25,000 sand by hand", "Σκάψε 25.000 άμμο με το χέρι", 25000, w => N("spoon"), -1, -1, 9);
            G("lesson", "Good student", "Καλός μαθητής", "Finish the building lesson", "Τελείωσε το μάθημα χτισίματος", 1, w => N("lesson"));
            G("belts", "Moving along", "Όλα κυλάνε", "Have 150 belts", "Στρώσε 150 ιμάντες", 150, w => Count(w, BKind.Belt));
            G("filter", "Sorted", "Κάθε κατεργάρης στον πάγκο του", "Put a filter to work", "Βάλε ένα φίλτρο σε δουλειά", 1, w => w.list.Exists(b => b.kind == BKind.Filter && b.cargo > 0) ? 1 : 0);
            G("glass", "Seeing red", "Στα κόκκινα", "Sell 1,000 loads of red sand", "Πούλα 1.000 φορτία κόκκινη άμμο", 1000, w => w.sold[2], -1, -1, 8);
            G("chips", "Black gold", "Μαύρος χρυσός", "Sell 1,000 loads of black sand", "Πούλα 1.000 φορτία μαύρη άμμο", 1000, w => w.sold[3]);
            G("money", "Good business", "Καλές δουλειές", "Earn $10,000 in one minute", "Βγάλε $10.000 σε ένα λεπτό", 10000, w => Income.PerMin);
            G("money2", "Money like sand", "Λεφτά σαν άμμος", "Earn $100,000 in one minute", "Βγάλε $100.000 σε ένα λεπτό", 100000, w => Income.PerMin, -1, 7);
            G("baron", "Sand Baron", "Βαρόνος της Άμμου", "Get the Sand Baron licence", "Πάρε την άδεια Βαρόνου", 4, w => w.LicenceLevel, -1, 6);
            G("emperor", "Emperor of Sand", "Αυτοκράτορας της Άμμου", "Get the highest licence", "Πάρε την ανώτατη άδεια", 5, w => w.LicenceLevel, 6, -1, 10);
            G("relics", "Archaeologist", "Αρχαιολόγος", "Find 5 ancient relics", "Βρες 5 αρχαία κειμήλια", 5, w => w.relics);
            G("cave", "Into the dark", "Στο σκοτάδι", "Climb down into a cave", "Κατέβα σε μια σπηλιά", 1, w => N("cave"), 5);
            G("caves", "Cave explorer", "Σπηλαιολόγος", "Bring crystals out of all five caves", "Βγάλε κρυστάλλους και από τις πέντε σπηλιές", 5, w => gemsIn(w), -1, -1, 11);
            G("egg", "Egg thief", "Κλέφτης αυγών", "Get out of a cave with a worm egg", "Βγες από σπηλιά με αυγό σκουληκιού", 1, w => N("egg"));
            G("hatch", "It is a worm!", "Είναι σκουλήκι!", "Hatch an egg in a worm dock", "Εκκόλαψε ένα αυγό σε αποβάθρα σκουληκιού", 1, w => N("hatch"), 8);
            G("tame", "Worm whisperer", "Γητευτής σκουληκιών", "Have a tame sandworm", "Απόκτησε ήμερο σκουλήκι", 1, w => w.worms.Exists(q => !q.wild) ? 1 : 0);
            G("ride", "Hold on tight", "Κρατήσου γερά", "Ride a sandworm", "Καβάλησε ένα σκουλήκι", 1, w => N("ride"), -1, 8);
            G("grown", "Big eater", "Φαγανό", "Raise a worm to level 5", "Μεγάλωσε ένα σκουλήκι ως το επίπεδο 5", 5, w => { int l = 0; foreach (var q in w.worms) if (!q.wild && q.Level > l) l = q.Level; return l; }, 10);
            G("wild", "Not today", "Όχι σήμερα", "Drive off a wild worm by hand", "Διώξε άγριο σκουλήκι με τα χέρια σου", 1, w => N("wild"));
            G("storm", "Weathered", "Θαλασσοδαρμένος", "Live through 3 sandstorms", "Άντεξε 3 αμμοθύελλες", 3, w => N("storm"));
            G("train", "All aboard", "Επιβιβαστείτε", "Join two stations with rails", "Ένωσε δύο σταθμούς με ράγες", 1, w => w.tracks.Count);
            G("secret", "Tracker", "Ιχνηλάτης", "Follow tracks to a hidden place", "Ακολούθησε ίχνη ως ένα κρυμμένο μέρος", 1, w => N("secret")); G("secrets", "Nothing stays hidden", "Τίποτα δεν μένει κρυφό", "Find all ten hidden places", "Βρες και τα δέκα κρυμμένα μέρη", World.Secrets, w => w.SecretsFound);
            G("rope", "Over the hills", "Πάνω από τους λόφους", "Hang a cableway between two stations", "Κρέμασε τελεφερίκ ανάμεσα σε δύο σταθμούς", 1, w => { foreach (var r in w.ropes) if (!r.bore) return 1; return 0; });
            G("bore", "Light at the end", "Φως στην άκρη", "Let a worm dig a tunnel", "Βάλε ένα σκουλήκι να σκάψει σήραγγα", 1, w => { foreach (var r in w.ropes) if (r.bore && r.dug >= 1) return 1; return 0; });
            G("pearl", "Pearl diver", "Μαργαριτάρι", "Find the pearl of the lake under the rock", "Βρες το μαργαριτάρι της υπόγειας λίμνης", 1, w => { foreach (var q in w.finds) if (q.kind == FindKind.Pearl && q.taken) return 1; return 0; });
            G("deco", "Home sweet home", "Σπίτι μου σπιτάκι μου", "Put 10 things into the tent", "Βάλε 10 πράγματα στη σκηνή", 10, w => w.decos.Count);
            G("band", "Song of the sand", "Το τραγούδι της άμμου", "Strike 200 notes", "Παίξε 200 νότες", 200, w => N("band"));
            G("slide", "Timber!", "Κάτω όλα", "Dig at the foot of a big dune until it comes down", "Σκάψε στους πρόποδες μεγάλου λόφου μέχρι να κατέβει", 1, w => N("slide"));
            G("line", "Desert express", "Εξπρές της ερήμου", "Have a railway over 150 m long", "Φτιάξε γραμμή τρένου πάνω από 150 μ.", 150, w => { float l = 0; foreach (var q in w.tracks) l = Mathf.Max(l, q.len); return l; }, -1, 9);
            G("green", "Gardener", "Κηπουρός", "Let an oasis grow to its full size", "Άφησε μια όαση να μεγαλώσει τελείως", 100, w => { int m = 0; foreach (var b in w.list) if (b.kind == BKind.Well) m = Mathf.Max(m, Mathf.Min(b.cargo, b.fed + 15)); return m; });
            G("dates", "Swept clean", "Παστρικά", "Empty one whole land", "Άδειασε μια ολόκληρη περιοχή", 1, w => w.LandsDone);
            G("robots", "Many small hands", "Πολλά μικρά χέρια", "Have 9 robots", "Απόκτησε 9 ρομπότ", 9, w => w.bots.Count);
            G("rocket", "Let it blow", "Ας φυσάει", "Have 30 desert trees", "Απόκτησε 30 δέντρα της ερήμου", 30, w => Count(w, BKind.Tree), 7);
            G("camel", "Ship of the desert", "Το καράβι της ερήμου", "Tame a camel", "Ημέρωσε μια καμήλα", 1, w => N("camel"));
            G("fox", "Good nose", "Καλή μύτη", "Make friends with a desert fox", "Κάνε φίλη μια αλεπού της ερήμου", 1, w => N("fox"));
            G("pup", "Nanny", "Νταντά", "Raise a small worm of your own", "Μεγάλωσε ένα δικό σου σκουληκάκι", 1, w => N("pup"));
            G("table", "Six and six", "Εξάρες", "Win a game at the table in the tent", "Κέρδισε ένα παιχνίδι στο τραπέζι της σκηνής", 1, w => N("table"));
            G("broom", "New broom", "Νέα σκούπα", "Have a sweeper that works alone", "Βάλε μια σκούπα να δουλεύει μόνη της", 1, w => { foreach (var c in w.cars) if (c.auto) return 1; return 0; });
            G("funnel", "Down the drain", "Από κάτω", "Have 3 funnels under the dunes", "Απόκτησε 3 υπόγειες χοάνες", 3, w => Count(w, BKind.Funnel));
            G("radio", "Somebody out there", "Σε ακούμε", "Answer 5 calls for help", "Βοήθησε 5 φορές όποιον καλεί στον ασύρματο", 5, w => N("radio"));
            G("bandit", "Night watch", "Νυχτοφύλακας", "Make 10 bandits drop their sack", "Κάνε 10 ληστές να παρατήσουν το σακί τους", 10, w => N("bandit"));
            G("boom", "Bigger spoon", "Μεγαλύτερο κουτάλι", "Set off 10 sticks of dynamite", "Ανατίναξε 10 δυναμίτες", 10, w => N("boom"));
            G("hire", "The boss", "Το αφεντικό", "Have 6 workers from the city", "Απόκτησε 6 εργάτες από την πόλη", 6, w => w.Workers);
            G("ship", "Lost and found", "Χαμένο και βρέθηκε", "Open the captain's chest in the lost ship", "Άνοιξε το σεντούκι του καπετάνιου στο χαμένο πλοίο", 1, w => N("ship"));
            G("camp", "Mine again", "Πάλι δικά μου", "Take back what the bandits have in their camp", "Πάρε πίσω ό,τι έχουν οι ληστές στο λημέρι τους", 1, w => N("camp")); G("crown", "King of the dunes", "Βασιλιάς των αμμόλοφων", "Find the crown in the buried pyramid", "Βρες το στέμμα στη θαμμένη πυραμίδα", 1, w => N("crown"));
            G("twist", "Out of breath", "Κόπηκε η ανάσα", "Blow up a whirlwind", "Ανατίναξε έναν ανεμοστρόβιλο", 1, w => N("twist"));
            G("crew", "Company", "Παρέα", "Play with a friend", "Παίξε με έναν φίλο", 2, w => w.players.Count);
            G("half", "Half a desert", "Μισή έρημος", "Remove half of all the sand", "Βγάλε τη μισή άμμο της ερήμου", 50, w => 100 * (1 - Mathf.Clamp01(w.LeftShown)));
            G("end", "Every last grain", "Ως τον τελευταίο κόκκο", "Take the last grain of sand", "Πάρε τον τελευταίο κόκκο άμμου", 3, w => w.ending, 9);
            foreach (var g in All) g.done = PlayerPrefs.GetInt("goal_" + g.key, 0) == 1 || g.hat == 10 && PlayerPrefs.GetInt("goal_mother", 0) == 1;   // the hat once came from another goal
        }
        static double N(string k) { if (!n.TryGetValue(k, out int v)) n[k] = v = PlayerPrefs.GetInt("n_" + k, 0); return v; }
        /// <summary>Counts something the player did.</summary>
        public static void Add(string k, int by = 1) { int v = (int)N(k) + by; n[k] = v; if (!AutoTest.Running) PlayerPrefs.SetInt("n_" + k, v); }
        public static double Now(Goal g, World w) => g.done ? g.max : System.Math.Min(g.max, g.now(w)); public static int Done { get { int k = 0; foreach (var g in All) if (g.done) k++; return k; } }
        public static Goal ForHat(int h) => All.Find(g => g.hat == h); public static Goal ForSuit(int s) => All.Find(g => g.suit == s); public static Goal ForTrim(int c) => All.Find(g => g.trim == c); public static bool Open(Goal g) => g == null || g.done;
        public static string Prize(Goal g) => g.hat >= 0 ? L.T("Hat: ", "Καπέλο: ") + L.T(Looks.HatEn[g.hat], Looks.HatEl[g.hat]) : g.suit >= 0 ? L.T("New suit", "Νέα ρούχα") : g.trim >= 0 ? L.T("New colour", "Νέο χρώμα") : "";
        public static void Tick(World w, float dt)
        {
            t -= dt; if (t > 0) return; t = 1; if (Game.I.tutor != null || w.time < 2) return; foreach (var g in All) if (!g.done && g.now(w) >= g.max) { g.done = true; if (!AutoTest.Running) PlayerPrefs.SetInt("goal_" + g.key, 1); Game.I.hud.Won(g); }
        }
    }

    /// <summary>What came in, minute by minute, seen from this PC.</summary>
    public static class Income
    {
        public const int Len = 60; public static readonly List<float> Last = new List<float>(); static long had = -1; static float t; public static float PerMin { get { float s = 0; int n = Mathf.Min(12, Last.Count); for (int i = Last.Count - n; i < Last.Count; i++) s += Last[i]; return n == 0 ? 0 : s; } }
        public static void Reset() { Last.Clear(); had = -1; t = 0; } public static void Tick(World w, float dt) { if (had < 0) had = w.earned; t += dt; if (t < 5) return; t -= 5; Last.Add(w.earned - had); had = w.earned; if (Last.Count > Len) Last.RemoveAt(0); }
    }
}

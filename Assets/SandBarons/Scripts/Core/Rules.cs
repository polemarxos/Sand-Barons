using System;
namespace SandBarons
{
    /// <summary>What travels on belts. One belt item is a "load": 10 units of sand, or one piece of a product.</summary>
    public enum Item : byte { None, Sand, Glass, Crystal, Spice }

    public enum BKind : byte { Belt, Splitter, TradePad, Hopper, Digger, Solar, Turbine, Furnace, Grower, Sifter, Silo, Thumper, WormDock, DronePort, Outpost, Count }

    public enum Up : byte { Tool, Pack, Boots, Digger, Furnace, Grower, Sifter, Worm, Power, Deals, Count }

    public class BDef
    {
        public BKind kind; public string en, el, infoEn, infoEl;
        public int w, d, cost, licence, power, buffer;   // power: negative = produces
        public bool output;
    }

    public static class Rules
    {
        public const int UnitsPerLoad = 10;
        public const float UnitVolume = 0.01f;           // m3 of sand in one unit
        public const float BeltStep = 0.14f;             // seconds for an item to move one slot (4 slots per metre)
        public const int BeltSlots = 4;
        public const float DiggerReach = 8f, OutpostReach = 42f;
        public const int SpiceToCall = 12, SpicePerTrip = 3, WormTripLoads = 220, MaxPlayers = 4;

        static readonly int[] price = { 0, 10, 45, 230, 130 };
        public static int Price(Item i) => price[(int)i];
        /// <summary>Total earned needed for each licence level.</summary>
        public static readonly int[] Licence = { 0, 300, 4000, 25000, 120000 };
        public static readonly string[] LicenceEn = { "Drifter", "Digger", "Trader", "Industrialist", "Sand Baron" };
        public static readonly string[] LicenceEl = { "Περιπλανώμενος", "Σκαφτιάς", "Έμπορος", "Βιομήχανος", "Βαρόνος της Άμμου" };

        public static readonly BDef[] B =
        {
            D(BKind.Belt, "Conveyor belt", "Ιμάντας", "Moves loads in the direction of the arrow.", "Μεταφέρει φορτία προς τη φορά του βέλους.", 1,1, 4, 1, 0, 0, true),
            D(BKind.Splitter, "Splitter", "Διαχωριστής", "Shares what comes in between front, left and right.", "Μοιράζει ό,τι έρχεται μπροστά, αριστερά και δεξιά.", 1,1, 40, 2, 0, 2, true),
            D(BKind.TradePad, "Trade pad", "Πίστα εμπορίου", "Buys everything that reaches it.", "Αγοράζει ό,τι φτάσει πάνω της.", 5,5, 1200, 2, 0, 0, false),
            D(BKind.Hopper, "Hopper", "Χοάνη", "Empty your pack in it. It feeds a belt.", "Αδειάζεις μέσα το σακίδιό σου και τροφοδοτεί έναν ιμάντα.", 2,2, 60, 1, 0, 60, true),
            D(BKind.Digger, "Auto digger", "Αυτόματος εκσκαφέας", "Digs the sand around it, 8 m reach.", "Σκάβει μόνος του την άμμο γύρω του, ως 8 μ.", 3,3, 320, 1, 3, 8, true),
            D(BKind.Solar, "Solar panel", "Ηλιακό πάνελ", "Makes 5 kW.", "Βγάζει 5 kW.", 2,2, 140, 1, -5, 0, false),
            D(BKind.Turbine, "Wind turbine", "Ανεμογεννήτρια", "Makes 30 kW.", "Βγάζει 30 kW.", 2,2, 1100, 3, -30, 0, false),
            D(BKind.Furnace, "Glass furnace", "Φούρνος γυαλιού", "2 sand become 1 glass.", "2 άμμος γίνονται 1 γυαλί.", 3,3, 700, 2, 4, 12, true),
            D(BKind.Grower, "Crystal grower", "Θάλαμος κρυστάλλων", "2 glass and 1 sand become 1 silicon crystal.", "2 γυαλιά και 1 άμμος γίνονται 1 κρύσταλλος πυριτίου.", 3,4, 4200, 3, 10, 12, true),
            D(BKind.Sifter, "Spice sifter", "Κόσκινο μπαχαρικού", "5 sand become 1 spice.", "5 άμμος γίνονται 1 μπαχαρικό.", 3,3, 1900, 3, 6, 15, true),
            D(BKind.Silo, "Silo", "Σιλό", "Keeps up to 400 loads.", "Κρατάει ως 400 φορτία.", 3,3, 600, 2, 0, 400, true),
            D(BKind.Thumper, "Thumper", "Σφυροκόπος", "Feed it 12 spice and a sandworm comes. It needs a free worm dock.", "Με 12 μπαχαρικά φωνάζει ένα σκουλήκι. Θέλει ελεύθερη αποβάθρα.", 2,2, 5000, 4, 5, 12, false),
            D(BKind.WormDock, "Worm dock", "Αποβάθρα σκουληκιού", "Home of one tamed worm. 3 spice for each trip, 220 loads back.", "Σπίτι για ένα ήμερο σκουλήκι. 3 μπαχαρικά κάθε βόλτα, 220 φορτία πίσω.", 6,6, 7500, 4, 4, 500, true),
            D(BKind.DronePort, "Drone port", "Βάση drone", "Flies 30 loads at a time to the nearest trade pad.", "Πετάει 30 φορτία τη φορά ως την πιο κοντινή πίστα εμπορίου.", 3,3, 2600, 3, 5, 60, false),
            D(BKind.Outpost, "Outpost", "Φυλάκιο", "You can build within 42 m of it.", "Χτίζεις ως 42 μ. γύρω του.", 3,3, 3000, 3, 0, 0, false),
        };
        static BDef D(BKind k, string en, string el, string ie, string il, int w, int d, int cost, int lic, int pow, int buf, bool o) =>
            new BDef { kind = k, en = en, el = el, infoEn = ie, infoEl = il, w = w, d = d, cost = cost, licence = lic, power = pow, buffer = buf, output = o };

        public static BDef Def(BKind k) => B[(int)k];

        // tools: spoon, trowel, spade, sand vacuum, twin vacuum
        public static readonly string[] ToolEn = { "Tiny spoon", "Trowel", "Spade", "Sand vacuum", "Turbo vacuum" };
        public static readonly string[] ToolEl = { "Κουταλάκι", "Μυστρί", "Φτυάρι", "Ρουφηχτήρας άμμου", "Τούρμπο ρουφηχτήρας" };
        public static readonly int[] ToolScoop = { 1, 4, 14, 9, 24 };
        public static readonly float[] ToolTime = { 0.42f, 0.5f, 0.75f, 0.12f, 0.12f };
        public static readonly float[] ToolRadius = { 0.45f, 0.6f, 0.8f, 1.1f, 1.6f };
        public static readonly int[] PackSize = { 20, 60, 200, 600, 2000 };

        public static readonly string[] UpEn = { "Tool", "Backpack", "Boots", "Diggers", "Furnaces", "Crystal growers", "Sifters", "Worm appetite", "Power plants", "Trade deals" };
        public static readonly string[] UpEl = { "Εργαλείο", "Σακίδιο", "Μπότες", "Εκσκαφείς", "Φούρνοι", "Θάλαμοι κρυστάλλων", "Κόσκινα", "Όρεξη σκουληκιών", "Ρεύμα", "Συμφωνίες" };
        static readonly int[][] upCost =
        {
            new[]{ 45, 220, 2400, 18000 }, new[]{ 60, 300, 2200, 15000 }, new[]{ 120, 900, 6000 },
            new[]{ 500, 2000, 8000, 30000 }, new[]{ 900, 4000, 16000, 50000 }, new[]{ 6000, 20000, 60000, 150000 }, new[]{ 2500, 9000, 30000, 90000 },
            new[]{ 12000, 40000, 120000, 300000 }, new[]{ 700, 3500, 14000, 45000 }, new[]{ 1500, 8000, 35000, 120000 },
        };
        public static int UpMax(Up u) => upCost[(int)u].Length;
        public static int UpCost(Up u, int level) => level < UpMax(u) ? upCost[(int)u][level] : -1;
        public static float Speed(int level) => 1f + 0.4f * level;
        public static float WalkSpeed(int boots) => 4.6f + 0.9f * boots;
    }
}

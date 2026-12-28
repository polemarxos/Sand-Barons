using System;
namespace SandBarons
{
    /// <summary>What travels on belts. One belt item is a "load": 10 units of sand, or one piece of a product.</summary>
    public enum Item : byte { None, Sand, Glass, Crystal, Spice, Mirror, Chip, Rocket, Dates }

    public enum BKind : byte { Belt, Splitter, TradePad, Hopper, Digger, Solar, Turbine, Furnace, Grower, Sifter, Silo, Thumper, WormDock, DronePort, Outpost, Battery, Lamp, Sonic, Intake, Polisher, ChipFab, RocketWorks, LaunchPad, MassDriver, Filter, Station, Well, Garden, RobotHub, Harpoon, Cannon, Drum, Count }
    public enum VKind : byte { Buggy, Dozer, Count }

    public enum Up : byte { Tool, Pack, Boots, Digger, Furnace, Grower, Sifter, Worm, Power, Deals, Shop, Count }

    public class BDef
    {
        public BKind kind; public string en, el, infoEn, infoEl;
        public int w, d, cost, licence, power, buffer;   // power: negative = produces
        public bool output;
    }

    /// <summary>What a machine turns into what.</summary>
    public class Recipe { public Item a, b, c, o; public int na, nb, nc; public float secs; public Up up; public int Need(Item i) => i == Item.None ? 0 : i == a ? na : i == b ? nb : i == c ? nc : 0; }

    public static class Rules
    {
        public const int Items = 9; public const float LastPart = .12f, GrowTime = 360, DateTime_ = 6, OasisBonus = .06f, BotSpeed = 6.5f, BotReach = 55, BotDig = 22, HarpoonReach = 45, CannonReach = 60, HarpoonTime = 1.6f, CannonTime = 2.6f, MotherTime = 480; public const int BotsPerHub = 3, BotLoad = 5, DrumSpice = 40, MotherFill = 24, MotherHp = 1600, MotherPay = 1500000, HarpoonHit = 2, CannonHit = 8;
        static readonly Recipe furnace = new Recipe { a = Item.Sand, na = 2, o = Item.Glass, secs = 4, up = Up.Furnace }, sifter = new Recipe { a = Item.Sand, na = 5, o = Item.Spice, secs = 10, up = Up.Sifter }, grower = new Recipe { a = Item.Sand, na = 1, b = Item.Glass, nb = 2, o = Item.Crystal, secs = 8, up = Up.Grower },
            polisher = new Recipe { a = Item.Glass, na = 3, o = Item.Mirror, secs = 9, up = Up.Shop }, chip = new Recipe { a = Item.Crystal, na = 2, b = Item.Glass, nb = 1, o = Item.Chip, secs = 12, up = Up.Shop }, rocket = new Recipe { a = Item.Chip, na = 2, b = Item.Mirror, nb = 2, c = Item.Spice, nc = 2, o = Item.Rocket, secs = 20, up = Up.Shop };
        public static Recipe Of(BKind k) => k == BKind.Furnace ? furnace : k == BKind.Sifter ? sifter : k == BKind.Grower ? grower : k == BKind.Polisher ? polisher : k == BKind.ChipFab ? chip : k == BKind.RocketWorks ? rocket : null;
        public static readonly string[] ItemEn = { "", "sand", "glass", "crystal", "spice", "mirror", "chip", "rocket part", "dates" }, ItemEl = { "", "άμμος", "γυαλί", "κρύσταλλος", "μπαχαρικό", "καθρέφτης", "τσιπ", "κομμάτι πυραύλου", "χουρμάδες" };
        // a day is 20 minutes, the night a good five of them
        public const float DayLength = 1200, SunRise = .15f, SunSet = .88f, BatteryStore = 1200, LampReach = 14, SonicReach = 38, DriverReach = 42;
        /// <summary>How high the sun stands, 0 at the horizon and below, 1 at noon.</summary>
        public static float SunUp(float day) => day <= SunRise || day >= SunSet ? 0 : (float)Math.Sin(Math.PI * (day - SunRise) / (SunSet - SunRise));
        public const int RocketParts = 12, RocketPay = 150000;
        public static readonly int[] VCost = { 900, 6500 }, VLicence = { 2, 3 }; public static readonly float[] VSpeed = { 17f, 6.5f }, VRadius = { 1.25f, 1.8f };
        public static readonly string[] VEn = { "Dune buggy", "Bulldozer" }, VEl = { "Μπάγκι", "Μπουλντόζα" }, VInfoEn = { "Three times as fast as your legs. E gets in and out.", "Hold left mouse to lower the blade and push sand, best into a sand intake." }, VInfoEl = { "Τρεις φορές πιο γρήγορο από τα πόδια σου. E για μέσα και έξω.", "Κράτα αριστερό κλικ: κατεβαίνει η λεπίδα και σπρώχνει άμμο, ιδανικά σε υποδοχή άμμου." };
        public static readonly int[] WormXp = { 0, 800, 4000, 16000, 60000 };
        public static readonly string[] WormNames = { "Shai", "Goldie", "Noodle", "Vesta", "Crumb", "Tremor", "Pasha", "Biscuit", "Ozzy", "Granita", "Moby", "Duchess" };
        public static readonly string[] RegionEn = { "Home basin", "Crystal rift", "Buried city", "Red deeps", "Glass flats" }, RegionEl = { "Η λεκάνη", "Ρήγμα των κρυστάλλων", "Θαμμένη πόλη", "Κόκκινα βάθη", "Γυάλινη πεδιάδα" };
        public const int UnitsPerLoad = 10;
        public const float UnitVolume = 0.01f;           // m3 of sand in one unit
        public const float BeltStep = 0.14f;             // seconds for an item to move one slot (4 slots per metre)
        public const int BeltSlots = 4;
        public const float DiggerReach = 8f, OutpostReach = 42f;
        public const int SpiceToCall = 12, SpicePerTrip = 3, WormTripLoads = 220, MaxPlayers = 4;

        static readonly int[] price = { 0, 10, 45, 230, 130, 190, 760, 3400, 90 };
        public static int Price(Item i) => price[(int)i];
        /// <summary>Total earned needed for each licence level.</summary>
        public static readonly int[] Licence = { 0, 300, 5000, 40000, 300000, 2500000 };
        public static readonly string[] LicenceEn = { "Drifter", "Digger", "Trader", "Industrialist", "Sand Baron", "Emperor of Sand" };
        public static readonly string[] LicenceEl = { "Περιπλανώμενος", "Σκαφτιάς", "Έμπορος", "Βιομήχανος", "Βαρόνος της Άμμου", "Αυτοκράτορας της Άμμου" };

        public static readonly BDef[] B =
        {
            D(BKind.Belt, "Conveyor belt", "Ιμάντας", "Moves loads in the direction of the arrow.", "Μεταφέρει φορτία προς τη φορά του βέλους.", 1,1, 4, 1, 0, 0, true),
            D(BKind.Splitter, "Splitter", "Διαχωριστής", "Put it on a belt: it shares what comes between front, left and right.", "Βάλ' τον πάνω σε ιμάντα: μοιράζει ό,τι έρχεται μπροστά, αριστερά και δεξιά.", 1,1, 40, 2, 0, 2, true),
            D(BKind.TradePad, "Trade pad", "Πίστα εμπορίου", "Buys everything that reaches it.", "Αγοράζει ό,τι φτάσει πάνω της.", 5,5, 1200, 2, 0, 0, false),
            D(BKind.Hopper, "Hopper", "Χοάνη", "Empty your pack in it. It feeds a belt.", "Αδειάζεις μέσα το σακίδιό σου και τροφοδοτεί έναν ιμάντα.", 2,2, 60, 1, 0, 60, true),
            D(BKind.Digger, "Auto digger", "Αυτόματος εκσκαφέας", "Digs the sand around it, 8 m reach. When it is all gone it drives on by itself and lays the belt behind it.", "Σκάβει μόνος του την άμμο γύρω του, ως 8 μ. Όταν τελειώσει, προχωράει μόνος του και στρώνει ιμάντα πίσω του.", 3,3, 320, 1, 3, 8, true),
            D(BKind.Solar, "Solar panel", "Ηλιακό πάνελ", "Makes 6 kW at noon, nothing at night, little in a storm.", "Βγάζει 6 kW το μεσημέρι, τίποτα τη νύχτα, λίγο στη θύελλα.", 2,2, 140, 1, -6, 0, false),
            D(BKind.Turbine, "Wind turbine", "Ανεμογεννήτρια", "Makes 30 kW day and night, twice that in a storm.", "Βγάζει 30 kW μέρα νύχτα, διπλάσια στη θύελλα.", 2,2, 1100, 3, -30, 0, false),
            D(BKind.Furnace, "Glass furnace", "Φούρνος γυαλιού", "2 sand become 1 glass.", "2 άμμος γίνονται 1 γυαλί.", 3,3, 700, 2, 4, 12, true),
            D(BKind.Grower, "Crystal grower", "Θάλαμος κρυστάλλων", "2 glass and 1 sand become 1 silicon crystal.", "2 γυαλιά και 1 άμμος γίνονται 1 κρύσταλλος πυριτίου.", 3,4, 4200, 3, 10, 12, true),
            D(BKind.Sifter, "Spice sifter", "Κόσκινο μπαχαρικού", "5 sand become 1 spice.", "5 άμμος γίνονται 1 μπαχαρικό.", 3,3, 1900, 3, 6, 15, true),
            D(BKind.Silo, "Silo", "Σιλό", "Keeps up to 400 loads.", "Κρατάει ως 400 φορτία.", 3,3, 600, 2, 0, 400, true),
            D(BKind.Thumper, "Thumper", "Σφυροκόπος", "Feed it 12 spice and a sandworm comes. It needs a free worm dock.", "Με 12 μπαχαρικά φωνάζει ένα σκουλήκι. Θέλει ελεύθερη αποβάθρα.", 2,2, 5000, 4, 5, 12, false),
            D(BKind.WormDock, "Worm dock", "Αποβάθρα σκουληκιού", "Home of one tamed worm. 3 spice for each trip, 220 loads back, more as the worm grows.", "Σπίτι για ένα ήμερο σκουλήκι. 3 μπαχαρικά κάθε βόλτα, 220 φορτία πίσω, περισσότερα όσο μεγαλώνει.", 6,6, 7500, 4, 4, 9000, true),
            D(BKind.DronePort, "Drone port", "Βάση drone", "Flies 30 loads at a time to the nearest trade pad.", "Πετάει 30 φορτία τη φορά ως την πιο κοντινή πίστα εμπορίου.", 3,3, 2600, 3, 5, 60, false),
            D(BKind.Outpost, "Outpost", "Φυλάκιο", "You can build within 42 m of it.", "Χτίζεις ως 42 μ. γύρω του.", 3,3, 3000, 3, 0, 0, false),
            D(BKind.Battery, "Battery", "Μπαταρία", "Keeps spare power for the night.", "Κρατάει το ρεύμα που περισσεύει για τη νύχτα.", 2,2, 160, 1, 0, 0, false),
            D(BKind.Lamp, "Flood light", "Προβολέας", "Lights up 14 m at night.", "Φωτίζει 14 μ. τη νύχτα.", 1,1, 45, 1, 1, 0, false),
            D(BKind.Sonic, "Sonic tower", "Ηχητικός πύργος", "Keeps wild worms 38 m away.", "Κρατάει τα άγρια σκουλήκια 38 μ. μακριά.", 2,2, 3800, 3, 6, 0, false),
            D(BKind.Intake, "Sand intake", "Υποδοχή άμμου", "Swallows the sand that lies against it. Push it there with a bulldozer.", "Καταπίνει την άμμο που ακουμπάει πάνω της. Σπρώξ' την εκεί με μπουλντόζα.", 3,3, 900, 3, 3, 30, true),
            D(BKind.Polisher, "Mirror polisher", "Στιλβωτήριο", "3 glass become 1 mirror.", "3 γυαλιά γίνονται 1 καθρέφτης.", 3,3, 9000, 4, 8, 12, true),
            D(BKind.ChipFab, "Chip factory", "Εργοστάσιο τσιπ", "2 crystals and 1 glass become 1 chip.", "2 κρύσταλλοι και 1 γυαλί γίνονται 1 τσιπ.", 4,3, 26000, 4, 14, 12, true),
            D(BKind.RocketWorks, "Rocket works", "Ναυπηγείο πυραύλων", "2 chips, 2 mirrors and 2 spice become 1 rocket part.", "2 τσιπ, 2 καθρέφτες και 2 μπαχαρικά γίνονται 1 κομμάτι πυραύλου.", 4,4, 90000, 5, 25, 12, true),
            D(BKind.LaunchPad, "Launch pad", "Εξέδρα εκτόξευσης", "12 rocket parts and it flies: $150,000, and everything sells 5% higher for good.", "Με 12 κομμάτια ο πύραυλος φεύγει: $150.000, και όλα πουλιούνται 5% ακριβότερα για πάντα.", 6,6, 120000, 5, 10, 12, false),
            D(BKind.MassDriver, "Mass driver", "Εκτοξευτής άμμου", "Shoots the sand of worm docks within 42 m into orbit, at half price.", "Πετάει σε τροχιά την άμμο από αποβάθρες ως 42 μ., στη μισή τιμή.", 4,4, 60000, 4, 25, 0, false),
            D(BKind.Filter, "Filter", "Φίλτρο", "Put it on a belt and choose a material with E: it goes straight on, the rest goes left and right.", "Βάλ' το πάνω σε ιμάντα και διάλεξε υλικό με E: αυτό πάει ίσια, τα υπόλοιπα αριστερά και δεξιά.", 1,1, 120, 2, 0, 2, true),
            D(BKind.Station, "Train station", "Σταθμός τρένου", "Build two: the rails lay themselves ($15 a metre) and the train carries 120 loads each way.", "Χτίσε δύο: οι ράγες στρώνονται μόνες τους ($15 το μέτρο) και το τρένο κουβαλάει 120 φορτία σε κάθε διαδρομή.", 8,4, 4500, 3, 0, 240, true),
            D(BKind.Well, "Water pump", "Αντλία νερού", "Clear the sand down to the rock and build it there: 15 m around it turn green, and everything sells up to 6% higher.", "Καθάρισε την άμμο ως τον βράχο και χτίσ' την εκεί: 15 μ. γύρω πρασινίζουν και όλα πουλιούνται ως 6% ακριβότερα.", 4,4, 6000, 3, 6, 0, false),
            D(BKind.Garden, "Date garden", "Φοινικόκηπος", "Grows dates near a water pump. No power.", "Βγάζει χουρμάδες κοντά σε αντλία νερού. Χωρίς ρεύμα.", 4,4, 9000, 3, 0, 6, true),
            D(BKind.RobotHub, "Robot base", "Βάση ρομπότ", "3 flying robots repair, carry what has no belt and dig around. Choose with E.", "3 ιπτάμενα ρομπότ επισκευάζουν, κουβαλάνε ό,τι δεν έχει ιμάντα και σκάβουν τριγύρω. Διάλεξε με E.", 3,3, 8000, 3, 8, 60, true),
            D(BKind.Harpoon, "Harpoon tower", "Πύργος με καμάκι", "Shoots wild worms within 45 m.", "Χτυπάει άγρια σκουλήκια ως 45 μ.", 2,2, 6500, 3, 6, 0, false),
            D(BKind.Cannon, "Glass cannon", "Κανόνι γυαλιού", "Fires molten glass 60 m far. Needs glass by belt or robot.", "Εκτοξεύει λιωμένο γυαλί ως 60 μ. Θέλει γυαλί με ιμάντα ή ρομπότ.", 3,3, 32000, 4, 12, 30, false),
            D(BKind.Drum, "Great drum", "Μεγάλο τύμπανο", "40 spice and one beat wake the mother of the worms. Have harpoons and cannons ready.", "Με 40 μπαχαρικά κι ένα χτύπημα ξυπνάει η μάνα των σκουληκιών. Να έχεις έτοιμα καμάκια και κανόνια.", 4,4, 150000, 5, 0, 40, false),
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

        public static readonly string[] UpEn = { "Tool", "Backpack", "Boots", "Diggers", "Furnaces", "Crystal growers", "Sifters", "Worm appetite", "Power plants", "Trade deals", "Workshops" };
        public static readonly string[] UpEl = { "Εργαλείο", "Σακίδιο", "Μπότες", "Εκσκαφείς", "Φούρνοι", "Θάλαμοι κρυστάλλων", "Κόσκινα", "Όρεξη σκουληκιών", "Ρεύμα", "Συμφωνίες", "Εργαστήρια" };
        static readonly int[][] upCost =
        {
            new[]{ 45, 220, 2400, 18000 }, new[]{ 60, 300, 2200, 15000 }, new[]{ 120, 900, 6000 },
            new[]{ 500, 2000, 8000, 30000 }, new[]{ 900, 4000, 16000, 50000 }, new[]{ 6000, 20000, 60000, 150000 }, new[]{ 2500, 9000, 30000, 90000 },
            new[]{ 12000, 40000, 120000, 300000 }, new[]{ 700, 3500, 14000, 45000 }, new[]{ 1500, 8000, 35000, 120000 }, new[]{ 15000, 50000, 150000, 400000 },
        };
        public static int UpMax(Up u) => upCost[(int)u].Length;
        public static int UpCost(Up u, int level) => level < UpMax(u) ? upCost[(int)u][level] : -1;
        public static float Speed(int level) => 1f + 0.4f * level;
        public static float WalkSpeed(int boots) => 4.6f + 0.9f * boots;
    }
}

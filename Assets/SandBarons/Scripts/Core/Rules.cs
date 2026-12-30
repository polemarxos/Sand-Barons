using System;
namespace SandBarons
{
    /// <summary>What travels on belts. One belt item is a "load": 10 units of sand, or one piece of a product.</summary>
    public enum Item : byte { None, Sand, Red, Black }

    public enum BKind : byte { Belt, Splitter, TradePad, Hopper, Digger, Solar, Turbine, Wall, Tree, Blower, Silo, Thumper, WormDock, DronePort, Outpost, Battery, Lamp, Sonic, Intake, MassDriver, Filter, Station, Well, RobotHub, Harpoon, Cannon, Drum, Pump, Outlet, Crane, Charge, Cable, Funnel, Tunnel, Fire, Count }
    public enum VKind : byte { Buggy, Dozer, Truck, Titan, Airship, Sweeper, Boat, Count }

    public enum Up : byte { Tool, Pack, Boots, Digger, Worm, Power, Deals, Seal, Engine, Tyres, Blade, Cargo, Hose, Belts, Count }

    public class BDef
    {
        public BKind kind; public string en, el, infoEn, infoEl;
        public int w, d, cost, licence, power, buffer;   // power: negative = produces
        public bool output;
    }

    public static class Rules
    {
        public const int Items = 4; public const float LastPart = .03f, GrowTime = 360, OasisBonus = .06f, BotSpeed = 6.5f, BotReach = 55, BotDig = 22, HarpoonReach = 45, CannonReach = 60, HarpoonTime = 1.6f, CannonTime = 2.6f, MotherTime = 480; public const int BotsPerHub = 3, BotLoad = 5, DrumFeed = 40, MotherFill = 24, MotherHp = 1600, MotherPay = 1500000, HarpoonHit = 2, CannonHit = 8;
        public static readonly string[] ItemEn = { "", "light sand", "red sand", "black sand" }, ItemEl = { "", "ανοιχτή άμμος", "κόκκινη άμμος", "μαύρη άμμος" };
        /// <summary>Storms blow this way. A wall shelters 14 m behind it, a grown tree 7 m, a blower everything within 10 m.</summary>
        public const float WindX = .8f, WindZ = .6f, WallTop = 2.7f, WallReach = 14, TreeReach = 7, BlowReach = 10, TreeTime = 150, StormTime = 85, LandDone = .03f; public static readonly long[] LandPay = { 100000, 150000, 150000, 200000, 150000 };
        // a day is 20 minutes, the night a good five of them
        public const float DayLength = 1200, SunRise = .15f, SunSet = .88f, BatteryStore = 1200, LampReach = 14, SonicReach = 38, DriverReach = 42;
        /// <summary>How high the sun stands, 0 at the horizon and below, 1 at noon.</summary>
        public static float SunUp(float day) => day <= SunRise || day >= SunSet ? 0 : (float)Math.Sin(Math.PI * (day - SunRise) / (SunSet - SunRise));
        public static readonly int[] VCost = { 900, 6500, 14000, 20000000, 450000, 60000, 0 }, VLicence = { 2, 3, 3, 5, 4, 4, 0 }; public static readonly float[] VSpeed = { 17f, 6.5f, 13f, 1.5f, 11f, 10f, 4.2f }, VRadius = { 1.25f, 1.8f, 1.6f, 6f, 1.5f, 1.7f, 1.2f };
        public static readonly string[] VEn = { "Dune buggy", "Bulldozer", "Truck", "Giant digger", "Airship", "Sweeper", "Boat" }, VEl = { "Μπάγκι", "Μπουλντόζα", "Φορτηγό", "Γιγάντιος εκσκαφέας", "Αερόπλοιο", "Σκούπα", "Βάρκα" }, VInfoEn = { "Three times as fast as your legs, with room for two. E gets in and out.", "Hold left mouse to lower the blade and push sand, best into a sand intake.", "Carries 300 loads, with room for two. Park it by a digger, silo or worm dock and it fills up; by a trade pad it sells.", "20 m long, works alone. It drives to the deepest sand, digs 14 m3 a second and sells it on the spot.", "Flies by itself to far sand, sucks up 2,000 loads and brings them to a trade pad. Or stand under it, press E and fly it yourself.", "For the last thin sand: hold left mouse and it takes 4 m clean to the rock. 800 loads, sells at a trade pad. R at the wheel: it goes on alone.", "W and S row, A and D turn." }, VInfoEl = { "Τρεις φορές πιο γρήγορο από τα πόδια σου, χωράει δύο. E για μέσα και έξω.", "Κράτα αριστερό κλικ: κατεβαίνει η λεπίδα και σπρώχνει άμμο, ιδανικά σε υποδοχή άμμου.", "Κουβαλάει 300 φορτία, χωράει δύο. Πάρκαρέ το δίπλα σε εκσκαφέα, σιλό ή αποβάθρα και γεμίζει. Δίπλα σε πίστα εμπορίου πουλάει.", "20 μ. μακρύς, δουλεύει μόνος. Πάει στην πιο βαθιά άμμο, σκάβει 14 κ.μ. το δευτερόλεπτο και την πουλάει επί τόπου.", "Πετάει μόνο του σε μακρινή άμμο, ρουφάει 2.000 φορτία και τα φέρνει σε πίστα εμπορίου. Ή στάσου από κάτω, πάτα E και οδήγησέ το εσύ.", "Για το τελευταίο λεπτό στρώμα: κράτα αριστερό κλικ και καθαρίζει 4 μ. ως τον βράχο. 800 φορτία, πουλάει σε πίστα. Με R στο τιμόνι συνεχίζει μόνη της.", "Με W και S κωπηλατείς, με A και D στρίβεις." };
        public static readonly int[] WormXp = { 0, 800, 4000, 16000, 60000 };
        public static readonly string[] WormNames = { "Shai", "Goldie", "Noodle", "Vesta", "Crumb", "Tremor", "Pasha", "Biscuit", "Ozzy", "Granita", "Moby", "Duchess" };
        public static readonly string[] RegionEn = { "Home basin", "Crystal rift", "Buried city", "Red deeps", "Glass flats" }, RegionEl = { "Η λεκάνη", "Ρήγμα των κρυστάλλων", "Θαμμένη πόλη", "Κόκκινα βάθη", "Γυάλινη πεδιάδα" };
        public const int UnitsPerLoad = 10;
        public const float UnitVolume = 0.01f;           // m3 of sand in one unit
        public const float BeltStep = 0.14f;             // seconds for an item to move one slot (4 slots per metre)
        public const int BeltSlots = 4;
        public const float DiggerReach = 8f, OutpostReach = 42f;
        public const int CallFeed = 12, TripFeed = 3, WormTripLoads = 220, MaxPlayers = 4;

        static readonly int[] price = { 0, 10, 25, 60 };
        public static int Price(Item i) => price[(int)i];
        /// <summary>Total earned needed for each licence level.</summary>
        public static readonly int[] Licence = { 0, 300, 5000, 40000, 300000, 2500000 };
        public static readonly string[] LicenceEn = { "Drifter", "Digger", "Trader", "Industrialist", "Sand Baron", "Emperor of Sand" };
        public static readonly string[] LicenceEl = { "Περιπλανώμενος", "Σκαφτιάς", "Έμπορος", "Βιομήχανος", "Βαρόνος της Άμμου", "Αυτοκράτορας της Άμμου" };

        public static readonly BDef[] B =
        {
            D(BKind.Belt, "Conveyor belt", "Ιμάντας", "Moves loads in the direction of the arrow.", "Μεταφέρει φορτία προς τη φορά του βέλους.", 1,1, 4, 1, 0, 0, true),
            D(BKind.Splitter, "Splitter", "Διαχωριστής", "Put it on a belt, or just drag a belt out of the middle of a line: it shares what comes between front, left and right.", "Βάλ' τον πάνω σε ιμάντα, ή τράβα έναν ιμάντα από τη μέση μιας γραμμής: μοιράζει ό,τι έρχεται μπροστά, αριστερά και δεξιά.", 1,1, 40, 1, 0, 2, true),
            D(BKind.TradePad, "Trade pad", "Πίστα εμπορίου", "Buys everything that reaches it.", "Αγοράζει ό,τι φτάσει πάνω της.", 5,5, 1200, 2, 0, 0, false),
            D(BKind.Hopper, "Hopper", "Χοάνη", "Empty your pack in it. It feeds a belt.", "Αδειάζεις μέσα το σακίδιό σου και τροφοδοτεί έναν ιμάντα.", 2,2, 60, 1, 0, 60, true),
            D(BKind.Digger, "Auto digger", "Αυτόματος εκσκαφέας", "Digs the sand around it, 8 m reach. When it is all gone it drives on by itself and lays the belt behind it.", "Σκάβει μόνος του την άμμο γύρω του, ως 8 μ. Όταν τελειώσει, προχωράει μόνος του και στρώνει ιμάντα πίσω του.", 3,3, 320, 1, 3, 8, true),
            D(BKind.Solar, "Solar panel", "Ηλιακό πάνελ", "Makes 6 kW at noon, nothing at night, little in a storm.", "Βγάζει 6 kW το μεσημέρι, τίποτα τη νύχτα, λίγο στη θύελλα.", 2,2, 140, 1, -6, 0, false),
            D(BKind.Turbine, "Wind turbine", "Ανεμογεννήτρια", "Makes 30 kW day and night, twice that in a storm.", "Βγάζει 30 kW μέρα νύχτα, διπλάσια στη θύελλα.", 2,2, 1100, 3, -30, 0, false),
            D(BKind.Wall, "Sand wall", "Τοίχος άμμου", "3 m high. Storm sand piles up against it and 14 m behind it stay clean. Put it across the wind, and take the pile away before it reaches the top.", "3 μ. ψηλός. Η άμμος της θύελλας μαζεύεται πάνω του και 14 μ. πίσω του μένουν καθαρά. Βάλ' τον κόντρα στον άνεμο και παίρνε τον σωρό πριν φτάσει την κορυφή.", 4,1, 120, 1, 0, 0, false),
            D(BKind.Tree, "Desert tree", "Δέντρο της ερήμου", "Grows in two and a half minutes. Then it holds storm sand and shelters 7 m behind it.", "Μεγαλώνει σε δυόμισι λεπτά. Μετά κρατάει την άμμο της θύελλας και προστατεύει 7 μ. πίσω του.", 1,1, 35, 1, 0, 0, false),
            D(BKind.Blower, "Blower", "Φυσητήρας", "No storm sand settles within 10 m, and it blows dirty machines clean.", "Ως 10 μ. γύρω δεν κάθεται άμμος θύελλας, και ξεσκονίζει τις μηχανές που γέμισαν.", 2,2, 900, 2, 5, 0, false),
            D(BKind.Silo, "Silo", "Σιλό", "Keeps up to 400 loads.", "Κρατάει ως 400 φορτία.", 3,3, 600, 2, 0, 400, true),
            D(BKind.Thumper, "Thumper", "Σφυροκόπος", "Feed it 12 black sand and a sandworm comes. It needs a free worm dock.", "Με 12 μαύρη άμμο φωνάζει ένα σκουλήκι. Θέλει ελεύθερη αποβάθρα.", 2,2, 5000, 4, 5, 12, false),
            D(BKind.WormDock, "Worm dock", "Αποβάθρα σκουληκιού", "Home of one tamed worm. 3 black sand for each trip, 220 loads back, more as the worm grows.", "Σπίτι για ένα ήμερο σκουλήκι. 3 μαύρη άμμο κάθε βόλτα, 220 φορτία πίσω, περισσότερα όσο μεγαλώνει.", 6,6, 7500, 4, 4, 9000, true),
            D(BKind.DronePort, "Drone port", "Βάση drone", "Flies 30 loads at a time to the nearest trade pad.", "Πετάει 30 φορτία τη φορά ως την πιο κοντινή πίστα εμπορίου.", 3,3, 2600, 3, 5, 60, false),
            D(BKind.Outpost, "Outpost", "Φυλάκιο", "You can build within 42 m of it.", "Χτίζεις ως 42 μ. γύρω του.", 3,3, 3000, 3, 0, 0, false),
            D(BKind.Battery, "Battery", "Μπαταρία", "Keeps spare power for the night.", "Κρατάει το ρεύμα που περισσεύει για τη νύχτα.", 2,2, 160, 1, 0, 0, false),
            D(BKind.Lamp, "Flood light", "Προβολέας", "Lights up 14 m at night.", "Φωτίζει 14 μ. τη νύχτα.", 1,1, 45, 1, 1, 0, false),
            D(BKind.Sonic, "Sonic tower", "Ηχητικός πύργος", "Keeps wild worms 38 m away.", "Κρατάει τα άγρια σκουλήκια 38 μ. μακριά.", 2,2, 3800, 3, 6, 0, false),
            D(BKind.Intake, "Sand intake", "Υποδοχή άμμου", "Swallows the sand that lies against it. Push it there with a bulldozer.", "Καταπίνει την άμμο που ακουμπάει πάνω της. Σπρώξ' την εκεί με μπουλντόζα.", 3,3, 900, 3, 3, 30, true),
            D(BKind.MassDriver, "Mass driver", "Εκτοξευτής άμμου", "Shoots the sand of worm docks within 42 m into orbit, at half price.", "Πετάει σε τροχιά την άμμο από αποβάθρες ως 42 μ., στη μισή τιμή.", 4,4, 60000, 4, 25, 0, false),
            D(BKind.Filter, "Filter", "Φίλτρο", "Put it on a belt and choose a colour of sand with E: it goes straight on, the rest goes left and right.", "Βάλ' το πάνω σε ιμάντα και διάλεξε χρώμα άμμου με E: αυτό πάει ίσια, τα υπόλοιπα αριστερά και δεξιά.", 1,1, 120, 2, 0, 2, true),
            D(BKind.Station, "Train station", "Σταθμός τρένου", "Build two: the rails lay themselves ($15 a metre) and the train carries 120 loads each way.", "Χτίσε δύο: οι ράγες στρώνονται μόνες τους ($15 το μέτρο) και το τρένο κουβαλάει 120 φορτία σε κάθε διαδρομή.", 8,4, 4500, 3, 0, 240, true),
            D(BKind.Well, "Water pump", "Αντλία νερού", "Clear the sand down to the rock and build it there: 15 m around it turn green, and everything sells up to 6% higher.", "Καθάρισε την άμμο ως τον βράχο και χτίσ' την εκεί: 15 μ. γύρω πρασινίζουν και όλα πουλιούνται ως 6% ακριβότερα.", 4,4, 6000, 3, 6, 0, false),
            D(BKind.RobotHub, "Robot base", "Βάση ρομπότ", "3 flying robots repair, carry what has no belt and dig around. Choose with E.", "3 ιπτάμενα ρομπότ επισκευάζουν, κουβαλάνε ό,τι δεν έχει ιμάντα και σκάβουν τριγύρω. Διάλεξε με E.", 3,3, 8000, 3, 8, 60, true),
            D(BKind.Harpoon, "Harpoon tower", "Πύργος με καμάκι", "Shoots wild worms within 45 m.", "Χτυπάει άγρια σκουλήκια ως 45 μ.", 2,2, 6500, 3, 6, 0, false),
            D(BKind.Cannon, "Sand cannon", "Κανόνι άμμου", "Fires molten sand 60 m far. Needs sand by belt or robot.", "Εκτοξεύει λιωμένη άμμο ως 60 μ. Θέλει άμμο με ιμάντα ή ρομπότ.", 3,3, 32000, 4, 12, 30, false),
            D(BKind.Drum, "Great drum", "Μεγάλο τύμπανο", "40 black sand and one beat wake the mother of the worms. Have harpoons and cannons ready.", "Με 40 μαύρη άμμο κι ένα χτύπημα ξυπνάει η μάνα των σκουληκιών. Να έχεις έτοιμα καμάκια και κανόνια.", 4,4, 150000, 5, 0, 40, false),
            D(BKind.Pump, "Sand pump", "Αντλία άμμου", "Sucks up the sand within 13 m, six diggers' worth, and sends it through a pipe to a pipe end up to 120 m away.", "Ρουφάει την άμμο ως 13 μ. γύρω, όσο έξι εκσκαφείς, και τη στέλνει με σωλήνα σε έξοδο ως 120 μ. μακριά.", 3,3, 14000, 3, 14, 0, false),
            D(BKind.Outlet, "Pipe end", "Έξοδος σωλήνα", "What the pumps send comes out here. Put it before a belt or right by a trade pad.", "Εδώ βγαίνει ό,τι στέλνουν οι αντλίες. Βάλ' την μπροστά σε ιμάντα ή κολλητά σε πίστα εμπορίου.", 2,2, 2500, 3, 0, 120, true),
            D(BKind.Crane, "Crane", "Γερανός", "Takes 40 loads at a time from what stands 6 m behind it and sets them down 6 m in front: trucks, trains, silos, trade pads.", "Παίρνει 40 φορτία τη φορά από ό,τι στέκεται 6 μ. πίσω του και τα αφήνει 6 μ. μπροστά: φορτηγά, τρένα, σιλό, πίστες.", 2,2, 5500, 3, 8, 0, false),
            D(BKind.Charge, "Dynamite", "Δυναμίτης", "E lights the fuse, then you have 5 seconds. Blows a dune apart. It also breaks machines within 5 m. Works far from the base too.", "Με E ανάβει το φιτίλι και έχεις 5 δευτερόλεπτα. Διαλύει έναν αμμόλοφο. Χαλάει και μηχανές ως 5 μ. Μπαίνει και μακριά από τη βάση.", 1,1, 250, 2, 0, 0, false),
            D(BKind.Cable, "Cableway", "Τελεφερίκ", "Build two, up to 150 m apart: buckets carry sand both ways over dunes, pits and machines ($14 a metre).", "Χτίσε δύο, ως 150 μ. μακριά: κουβάδες κουβαλάνε άμμο και προς τις δύο μεριές, πάνω από λόφους, λάκκους και μηχανές ($14 το μέτρο).", 3,3, 2800, 2, 5, 120, true),
            D(BKind.Funnel, "Underground funnel", "Υπόγεια χοάνη", "Its drill crawls under the sand, up to 45 m away, and opens a hole in the floor: the dune sinks away like in an hourglass, sixty diggers' worth. When it is dry there, the drill moves on by itself. Belts can leave from its front and both sides.", "Το τρυπάνι της προχωράει κάτω από την άμμο, ως 45 μ. μακριά, και ανοίγει τρύπα στον πάτο: ο αμμόλοφος βουλιάζει σαν κλεψύδρα, πάνω από εξήντα εκσκαφείς μαζί. Όταν στεγνώσει εκεί, προχωράει μόνο του. Ιμάντες φεύγουν από μπροστά και από τα δύο πλάγια.", 4,4, 180000, 4, 60, 600, true),
            D(BKind.Tunnel, "Tunnel mouth", "Στόμιο σήραγγας", "Build two, up to 140 m apart: a worm of yours of level 3 digs the tunnel between them ($22 a metre). Belts go in and out on both sides, without power, and you can walk through with E.", "Χτίσε δύο, ως 140 μ. μακριά: ένα σκουλήκι σου από επίπεδο 3 σκάβει τη σήραγγα ανάμεσα ($22 το μέτρο). Ιμάντες μπαίνουν και βγαίνουν κι από τις δύο μεριές χωρίς ρεύμα, και με E περνάς κι εσύ.", 3,3, 4000, 4, 0, 120, true),
            D(BKind.Fire, "Campfire", "Φωτιά", "Keeps you warm 6 m around on cold nights. A storm blows it out until it is over.", "Σε ζεσταίνει 6 μ. γύρω τις κρύες νύχτες. Η θύελλα τη σβήνει ώσπου να περάσει.", 1,1, 25, 0, 0, 0, false),
        };
        static BDef D(BKind k, string en, string el, string ie, string il, int w, int d, int cost, int lic, int pow, int buf, bool o) =>
            new BDef { kind = k, en = en, el = el, infoEn = ie, infoEl = il, w = w, d = d, cost = cost, licence = lic, power = pow, buffer = buf, output = o };

        public static BDef Def(BKind k) => B[(int)k];

        // tools: spoon, trowel, spade, sand vacuum, twin vacuum
        public static readonly string[] ToolEn = { "Tiny spoon", "Trowel", "Spade", "Sand vacuum", "Turbo vacuum", "Storm vacuum" };
        public static readonly string[] ToolEl = { "Κουταλάκι", "Μυστρί", "Φτυάρι", "Ρουφηχτήρας άμμου", "Τούρμπο ρουφηχτήρας", "Σκούπα θύελλας" };
        public static readonly int[] ToolScoop = { 1, 4, 14, 9, 24, 60 };
        public static readonly float[] ToolTime = { 0.42f, 0.5f, 0.75f, 0.12f, 0.12f, 0.12f };
        public static readonly float[] ToolRadius = { 0.45f, 0.6f, 0.8f, 1.1f, 1.6f, 2.5f };
        public static readonly int[] PackSize = { 20, 60, 200, 600, 2000 };

        public static readonly string[] UpEn = { "Tool", "Backpack", "Boots", "Diggers", "Worm appetite", "Power plants", "Trade deals", "Storm seals", "Vehicles: engine", "Vehicles: tyres and tracks", "Bulldozer blade", "Truck box", "Vacuum hose", "Conveyor belts" };
        public static readonly string[] UpEl = { "Εργαλείο", "Σακίδιο", "Μπότες", "Εκσκαφείς", "Όρεξη σκουληκιών", "Ρεύμα", "Συμφωνίες", "Στεγανά για θύελλα", "Οχήματα: μηχανή", "Οχήματα: λάστιχα", "Λεπίδα μπουλντόζας", "Καρότσα φορτηγού", "Λάστιχο ρουφηχτήρα", "Ιμάντες" };
        static readonly int[][] upCost =
        {
            new[]{ 45, 220, 2400, 18000, 160000 }, new[]{ 60, 300, 2200, 15000 }, new[]{ 120, 900, 6000 },
            new[]{ 500, 2000, 8000, 30000 }, new[]{ 12000, 40000, 120000, 300000 }, new[]{ 700, 3500, 14000, 45000 }, new[]{ 1500, 8000, 35000, 120000 }, new[]{ 600, 3000, 12000, 40000 },
            new[]{ 1500, 9000, 45000 }, new[]{ 1200, 7000, 35000 }, new[]{ 4000, 18000, 70000 }, new[]{ 6000, 25000, 90000 }, new[]{ 3000, 16000, 60000 }, new[]{ 800, 9000, 60000 },
        };
        public static int UpMax(Up u) => upCost[(int)u].Length;
        public static int UpCost(Up u, int level) => level < UpMax(u) ? upCost[(int)u][level] : -1;
        public static float Speed(int level) => 1f + 0.4f * level;
        public static float WalkSpeed(int boots) => 4.6f + 0.9f * boots;
    }
}

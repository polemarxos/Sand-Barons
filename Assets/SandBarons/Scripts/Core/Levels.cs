using System;
namespace SandBarons
{
    /// <summary>0.12: every machine can be made better where it stands, or be picked up and set down somewhere else; belts run faster.</summary>
    public partial class World
    {
        public const int Levels = 3; static readonly float[] pace = { 1, 1.75f, 3f }, room = { 1, 2.5f, 6f }, belts = { 1, 1.4f, 1.9f, 2.5f };
        /// <summary>What a level changes: 0 nothing, 1 it works faster, 2 it holds more, 3 it makes more power, 4 it keeps more power, 5 it carries more at a time, 6 it shoots faster.</summary>
        public static int Better(BKind k) => k == BKind.Digger || k == BKind.Pump || k == BKind.Funnel ? 1 : k == BKind.Silo || k == BKind.Outlet ? 2 : k == BKind.Solar || k == BKind.Turbine ? 3 : k == BKind.Battery ? 4 : k == BKind.Cable ? 5 : k == BKind.Harpoon ? 6 : 0;
        /// <summary>How much better it is than a new one.</summary>
        public static float Times(BKind k, int lv) { int b = Better(k); return b == 0 ? 1 : b == 2 || b == 4 ? room[lv] : pace[lv]; }
        static float Pace(Building b) { int k = Better(b.kind); return k == 1 || k == 3 || k == 5 || k == 6 ? pace[b.lv] : 1; }
        public static int Cap(Building b) => (int)(b.Def.buffer * (b.kind == BKind.Digger || b.kind == BKind.Funnel || Better(b.kind) == 2 ? room[b.lv] : 1));
        /// <summary>What the next one of these costs: the first few are cheap.</summary>
        public int CostOf(BKind k) { int few = Rules.Few(k); if (few == 0) return Rules.Def(k).cost; foreach (var b in list) if (b.kind == k && --few <= 0) return Rules.Def(k).cost; return Rules.Low(k); }
        /// <summary>The price of the next level, or -1.</summary>
        public static int LevelCost(Building b) => Better(b.kind) == 0 || b.lv >= Levels - 1 ? -1 : (int)(Rules.Def(b.kind).cost * (b.lv == 0 ? 1.5f : 4.5f)) / 10 * 10;
        public static int LevelLicence(Building b) => Math.Max(b.Def.licence, b.lv + 2);
        /// <summary>What was paid for it in all.</summary>
        public static int Worth(Building b) { int c = Rules.Low(b.kind); for (int i = 0; i < b.lv; i++) c += (int)(b.Def.cost * (i == 0 ? 1.5f : 4.5f)) / 10 * 10; return b.old ? c / 10 : c; }
        public bool Improve(int id)
        {
            if (!byId.TryGetValue(id, out var b)) return false; int c = LevelCost(b); if (c < 0) return false; int e = LicenceLevel < LevelLicence(b) ? 1 : money < c ? 2 : 0; if (e != 0) { E(EvKind.Denied, b.CX, b.y, b.CZ, e); return false; }
            money -= c; Thrift(c); b.lv++; b.old = false; b.made = b.wash = time; b.sent = -1; E(EvKind.Improved, b.CX, b.y, b.CZ, b.id, b.lv); return true;
        }

        // ---------------- belts
        public float BeltPace => belts[up[(int)Up.Belts]]; public float BeltStep => Rules.BeltStep / BeltPace; public static float BeltPaceAt(int l) => belts[l];

        // ---------------- picking up and setting down
        public static bool Movable(Building b) => b.kind != BKind.Belt && b.kind != BKind.Station && !Roped(b.kind) && !(b.kind == BKind.Charge && b.on);
        /// <summary>Why it cannot stand there, or 0. It does not stand in its own way.</summary>
        public int CheckMove(int id, int x, int z, int rot)
        {
            if (!byId.TryGetValue(id, out var b) || !Movable(b)) return 22; if (b.x == x && b.z == z && b.rot == (rot & 3)) return 0; for (int i = 0; i < b.W; i++) for (int j = 0; j < b.D; j++) at.Remove(Key(b.x + i, b.z + j)); int was = b.x; var k = b.kind; bool post = k == BKind.Outpost; if (post) b.x = 9999;
            int e = Check(k, x, z, rot, false); b.x = was; for (int i = 0; i < b.W; i++) for (int j = 0; j < b.D; j++) at[Key(b.x + i, b.z + j)] = b; return e;
        }
        /// <summary>Costs nothing, and everything in it comes along.</summary>
        public int Move(int id, int x, int z, int rot)
        {
            int e = CheckMove(id, x, z, rot); if (e != 0) { E(EvKind.Denied, x, 0, z, e); return e; } var b = byId[id]; rot &= 3; if (b.x == x && b.z == z && b.rot == rot) return 0; int ox = b.x, oz = b.z, or = b.rot; bool split = Split(b.kind);
            if (split && At(x, z) is Building under && under != b) Remove(under.id); Drop(b); b.x = x; b.z = z; b.rot = rot; if (b.kind == BKind.Funnel) { b.turn = b.cargo = 0; b.work = b.fly = 0; } if (b.kind == BKind.Digger || b.kind == BKind.Pump) { b.fed = 0; b.turn = 0; b.work = 0; if (b.kind == BKind.Digger) b.cargo = 0; } Add(b); Settle(b, true); b.sent = -1; E(EvKind.Moved, b.CX, b.y, b.CZ, b.id, 1);
            if (split && At(ox, oz) == null) { var n = Put(BKind.Belt, ox, oz, or); E(EvKind.Built, n.CX, n.y, n.CZ, n.id, (int)BKind.Belt); } return 0;   // the line it stood on stays whole
        }
    }
}

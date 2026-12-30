using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>The table in the tent: backgammon (the Greek "portes") for two, or dice for up to four. One who is alone plays against the old man of the city.</summary>
    public class Table
    {
        public const int None = 0, Tavli = 1, Dice = 2, Old = 255;
        /// <summary>phase: 0 waits for somebody, 1 to throw, 2 to move, 3 over.</summary>
        public int game, phase, turn, win = -1, round, ver; public readonly int[] who = new int[4]; public readonly sbyte[] pt = new sbyte[24]; public readonly int[] bar = new int[2], off = new int[2], sum = new int[4]; public readonly List<int> dice = new List<int>(); public int d1, d2; public float wait; public bool twice; Random rng = new Random();
        public Table() { } public Table(int seed) { rng = new Random(seed); }
        public int Seats { get { int n = 0; foreach (int w in who) if (w != 0) n++; return n; } } public int SeatOf(int id) { for (int i = 0; i < 4; i++) if (who[i] == id && id != 0) return i; return -1; }
        public void Clear() { game = phase = turn = round = d1 = d2 = 0; win = -1; twice = false; Array.Clear(who, 0, 4); Array.Clear(sum, 0, 4); dice.Clear(); Array.Clear(pt, 0, 24); bar[0] = bar[1] = off[0] = off[1] = 0; ver++; }

        // ---------------- sitting down
        public bool Sit(int id, int g)
        {
            if (g != Tavli && g != Dice || SeatOf(id) >= 0) return false; if (game != 0 && game != g) { if (phase != 3 && Seats > 0) return false; Clear(); } if (phase == 3) Clear(); game = g; int max = g == Tavli ? 2 : 4; if (g == Dice && phase != 0 && round > 0) return false; for (int i = 0; i < max; i++) if (who[i] == 0) { who[i] = id; ver++; if (g == Tavli && Seats == 2) Start(); return true; } return false;
        }
        /// <summary>Begin: with the old man if there is nobody else.</summary>
        public bool Begin(int id) { if (SeatOf(id) < 0 || phase == 1 || phase == 2) return false; if (phase == 3) { sum[0] = sum[1] = sum[2] = sum[3] = 0; } if (Seats == 1) { for (int i = 0; i < 2; i++) if (who[i] == 0) { who[i] = Old; break; } } Start(); return true; }
        void Start()
        {
            win = -1; twice = false; dice.Clear(); d1 = d2 = 0; phase = 1; ver++; if (game == Dice) { round = 1; Array.Clear(sum, 0, 4); turn = Next(3); return; }
            Array.Clear(pt, 0, 24); bar[0] = bar[1] = off[0] = off[1] = 0; pt[23] = 2; pt[12] = 5; pt[7] = 3; pt[5] = 5; pt[0] = -2; pt[11] = -5; pt[16] = -3; pt[18] = -5; turn = rng.Next(2);
        }
        int Next(int t) { for (int k = 1; k <= 4; k++) { int i = (t + k) % 4; if (who[i] != 0) return i; } return 0; }
        public void Leave(int id)
        {
            int s = SeatOf(id); if (s < 0) return; who[s] = 0; ver++; bool people = false; foreach (int w in who) if (w != 0 && w != Old) people = true; if (!people) { Clear(); return; } if (phase == 0 || phase == 3) return;
            if (game == Tavli) { win = 1 - s; phase = 3; } else if (Seats == 1) { win = Next(s); phase = 3; } else if (turn == s) { turn = Next(s); d1 = d2 = 0; if (turn <= s) Round(); }
        }

        // ---------------- throwing
        public bool Throw(int id) { if (phase != 1 || SeatOf(id) != turn && !(id == Old && who[turn] == Old)) return false; Set(1 + rng.Next(6), 1 + rng.Next(6)); return true; }
        public void Set(int a, int b)
        {
            d1 = a; d2 = b; ver++; wait = 0; if (game == Dice) { sum[turn] += (a + b) * (a == b ? 2 : 1); int was = turn; turn = Next(turn); if (turn <= was) Round(); return; }
            dice.Clear(); dice.Add(a); dice.Add(b); if (a == b) { dice.Add(a); dice.Add(a); } phase = 2; if (Most() == 0) Pass();
        }
        void Round() { if (++round <= 3) return; int b = -1; bool tie = false; for (int i = 0; i < 4; i++) if (who[i] != 0) { if (b < 0 || sum[i] > sum[b]) { b = i; tie = false; } else if (sum[i] == sum[b]) tie = true; } if (tie) { round = 3; return; } win = b; phase = 3; }
        void Pass() { dice.Clear(); turn = 1 - turn; phase = 1; ver++; }

        // ---------------- backgammon. Seat 0 goes from 23 down to 0, seat 1 from 0 up to 23. From the bar: 24 and -1
        int Sign => turn == 0 ? 1 : -1; int Goal(int from, int d) => turn == 0 ? from - d : from + d; public int BarAt => turn == 0 ? 24 : -1;
        bool Home() { if (bar[turn] > 0) return false; for (int i = 0; i < 24; i++) if (pt[i] * Sign > 0 && (turn == 0 ? i > 5 : i < 18)) return false; return true; }
        bool Can(int from, int d)
        {
            if (bar[turn] > 0 ? from != BarAt : from < 0 || from > 23 || pt[from] * Sign <= 0) return false; int to = Goal(from, d); if (to >= 0 && to < 24) return pt[to] * Sign >= -1; if (!Home()) return false; if (to == -1 || to == 24) return true;
            if (turn == 0) { for (int i = from + 1; i < 6; i++) if (pt[i] > 0) return false; } else for (int i = from - 1; i > 17; i--) if (pt[i] < 0) return false; return true;
        }
        struct Back { public int from, to, d, at; public bool hit; }
        Back Do(int from, int d) { var b = new Back { from = from, d = d, to = Goal(from, d), at = dice.IndexOf(d) }; dice.RemoveAt(b.at); if (from == BarAt) bar[turn]--; else pt[from] -= (sbyte)Sign; if (b.to < 0 || b.to > 23) off[turn]++; else { if (pt[b.to] * Sign < 0) { pt[b.to] = 0; bar[1 - turn]++; b.hit = true; } pt[b.to] += (sbyte)Sign; } return b; }
        void Undo(Back b) { if (b.to < 0 || b.to > 23) off[turn]--; else { pt[b.to] -= (sbyte)Sign; if (b.hit) { pt[b.to] = (sbyte)-Sign; bar[1 - turn]--; } } if (b.from == BarAt) bar[turn]++; else pt[b.from] += (sbyte)Sign; dice.Insert(b.at, b.d); }
        /// <summary>How many of the dice can still be played.</summary>
        int Most() { if (dice.Count == 0) return 0; int best = 0; for (int k = 0; k < dice.Count; k++) { int d = dice[k]; if (dice.IndexOf(d) < k) continue; for (int from = -1; from < 25; from++) { if (from == -1 && turn == 0 || from == 24 && turn == 1 || !Can(from, d)) continue; var b = Do(from, d); int n = 1 + Most(); Undo(b); if (n > best) best = n; if (best == dice.Count) return best; } } return best; }
        /// <summary>May this one go that far? As many dice as possible have to be played, and of two that exclude each other the bigger one.</summary>
        public bool Legal(int from, int d)
        {
            if (phase != 2 || !dice.Contains(d) || !Can(from, d)) return false; int most = Most(); var b = Do(from, d); int n = 1 + Most(); Undo(b); if (n < most) return false; if (most == 1 && dice.Count == 2 && dice[0] != dice[1]) { int big = Math.Max(dice[0], dice[1]); if (d != big) for (int q = -1; q < 25; q++) if (!(q == -1 && turn == 0) && !(q == 24 && turn == 1) && Can(q, big)) return false; } return true;
        }
        public bool Step(int id, int from, int d) { if (SeatOf(id) != turn && !(id == Old && who[turn] == Old) || !Legal(from, d)) return false; Do(from, d); ver++; wait = 0; if (off[turn] >= 15) { win = turn; twice = off[1 - turn] == 0; phase = 3; dice.Clear(); return true; } if (dice.Count == 0 || Most() == 0) Pass(); return true; }

        // ---------------- the old man
        double Worth()
        {
            int s = Sign, me = turn; double v = off[me] * 14 + bar[1 - me] * 22 - bar[me] * 25; bool race = true; int mine = -1, his = 99; for (int i = 0; i < 24; i++) { int p = turn == 0 ? i : 23 - i; int q = pt[i] * s; if (q > 0) mine = Math.Max(mine, p); if (q < 0) his = Math.Min(his, p); } if (bar[0] + bar[1] > 0 || his < mine) race = false;
            for (int i = 0; i < 24; i++) { int p = turn == 0 ? i : 23 - i, q = pt[i] * s; if (q <= 0) continue; v -= q * p * .55; if (race) continue; if (q == 1) { double hit = bar[1 - me] > 0 ? 3 : 0; for (int k = 1; k <= 11; k++) { int o = turn == 0 ? i - k : i + k; if (o >= 0 && o < 24 && pt[o] * s < 0) hit += k <= 6 ? 11 + k : 13 - k; } v -= hit * (24 - p) * .035; } else { v += p < 6 ? 5 : p < 9 ? 4 : p > 17 ? 2.5 : 1; if (q > 3) v -= (q - 3) * 1.2; } }
            return v;
        }
        void Think()
        {
            double best = -1e9; var line = new List<(int, int)>(); var now = new List<(int, int)>(); int most = Most(), left = 4000; void Go() { if (left-- < 0) return; bool any = false; for (int k = 0; k < dice.Count; k++) { int d = dice[k]; if (dice.IndexOf(d) < k) continue; for (int from = -1; from < 25; from++) { if (from == -1 && turn == 0 || from == 24 && turn == 1 || !Can(from, d)) continue; any = true; var b = Do(from, d); now.Add((from, d)); Go(); now.RemoveAt(now.Count - 1); Undo(b); } } if (!any && now.Count == most) { double v = Worth(); if (v > best) { best = v; line.Clear(); line.AddRange(now); } } } Go();
            foreach (var (from, d) in line) if (Legal(from, d)) { Step(Old, from, d); return; } for (int from = -1; from < 25; from++) foreach (int d in dice.ToArray()) if (Legal(from, d)) { Step(Old, from, d); return; } Pass();
        }
        public void Run(float dt) { if (phase != 1 && phase != 2 || who[turn] != Old) { wait = 0; return; } wait += dt; if (wait < (phase == 1 ? 1.1f : .9f)) return; wait = 0; if (phase == 1) Throw(Old); else Think(); }

        public void Write(BinaryWriter o) { o.Write((byte)game); o.Write((byte)phase); o.Write((byte)turn); o.Write((sbyte)win); o.Write((byte)round); o.Write(twice); o.Write((byte)d1); o.Write((byte)d2); foreach (int w in who) o.Write((byte)w); foreach (int s in sum) o.Write((ushort)s); foreach (var p in pt) o.Write(p); for (int i = 0; i < 2; i++) { o.Write((byte)bar[i]); o.Write((byte)off[i]); } o.Write((byte)dice.Count); foreach (int d in dice) o.Write((byte)d); }
        public void Read(BinaryReader r) { game = r.ReadByte(); phase = r.ReadByte(); turn = r.ReadByte(); win = r.ReadSByte(); round = r.ReadByte(); twice = r.ReadBoolean(); d1 = r.ReadByte(); d2 = r.ReadByte(); for (int i = 0; i < 4; i++) who[i] = r.ReadByte(); for (int i = 0; i < 4; i++) sum[i] = r.ReadUInt16(); for (int i = 0; i < 24; i++) pt[i] = r.ReadSByte(); for (int i = 0; i < 2; i++) { bar[i] = r.ReadByte(); off[i] = r.ReadByte(); } dice.Clear(); for (int n = r.ReadByte(); n > 0; n--) dice.Add(r.ReadByte()); ver++; }
    }

    public partial class World
    {
        public readonly Table table = new Table(); readonly Dictionary<int, float> awayT = new Dictionary<int, float>();
        /// <summary>What somebody does at the table. a: 0 sit down, 1 begin, 2 throw, 3 move, 4 get up.</summary>
        public bool Play(Player p, int a, int x, int y) { if (a == 4) { table.Leave(p.id); return true; } if (!InTent(p.x, p.z)) return false; int win = table.win; bool ok = a == 0 ? table.Sit(p.id, x) : a == 1 ? table.Begin(p.id) : a == 2 ? table.Throw(p.id) : a == 3 && table.Step(p.id, x, y); if (ok && a == 2) E(EvKind.Dice, TentX, f.Height(TentX, TentZ), TentZ, p.id, table.d1 * 10 + table.d2); return ok; }
        int wonVer = -1;
        void RunTable(float dt)
        {
            if (table.game == 0) return; int v = table.ver, was = table.d1 * 10 + table.d2; table.Run(dt); if (table.ver != v && table.phase == 2 && table.who[table.turn] == Table.Old && table.dice.Count >= 2 && was != table.d1 * 10 + table.d2) E(EvKind.Dice, TentX, f.Height(TentX, TentZ), TentZ, Table.Old, table.d1 * 10 + table.d2);
            for (int i = 0; i < 4; i++) { int id = table.who[i]; if (id == 0 || id == Table.Old) continue; if (!players.TryGetValue(id, out var p)) { table.Leave(id); continue; } awayT.TryGetValue(id, out float t); t = InTent(p.x, p.z) && !Below(p.y) ? 0 : t + dt; awayT[id] = t; if (t > 12) { table.Leave(id); awayT[id] = 0; } }
            if (table.phase == 3 && wonVer != table.ver) { wonVer = table.ver; int w = table.win >= 0 ? table.who[table.win] : 0; if (w != 0) E(EvKind.Won, TentX, f.Height(TentX, TentZ), TentZ, w, table.game); }
        }
    }
}

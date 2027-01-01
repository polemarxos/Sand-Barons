using System; using System.IO; using System.Linq; using SandBarons;
/// <summary>Version 0.18: tracks in the sand and what is buried at their end.</summary>
static class New18
{
    static World Real(int seed) { World.Tent = true; var w = new World(); w.New(seed); w.money = 9000; w.earned = 40000; w.stormIn = w.wildIn = w.misIn = 1e9f; w.step = World.Steps; return w; }
    static World Copy(World w) { var ms = new MemoryStream(); using (var o = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) w.Write(o); ms.Position = 0; var v = new World(); if (!v.Read(new BinaryReader(ms)) || ms.Position != ms.Length) return null; return v; }
    static int DigFree(World w) { int n = 0; while (!w.SecretFree && n < 4000) { double a = n * 2.4, d = Math.Sqrt(n % 60) * .28; w.f.Dig(w.trX + (float)(Math.Cos(a) * d), w.trZ + (float)(Math.Sin(a) * d), 1f, .20f); n++; if (n % 5 == 0) w.f.Relax(12000); } return n; }
    public static void All(Action<bool, string> Ok)
    {
        World.Wilds = true; foreach (int seed in new[] { 1, 5, 77, 1234 })
        {
            var w = Real(seed); var p = new Player { id = 1, x = 12, z = -9 }; p.y = w.f.Height(p.x, p.z); w.players[1] = p; w.trIn = 1e9f; int done = 0, digs = 0; double far = 0, lo = 1e9, hi = 0, off = 0; bool all = true; for (int n = 0; n < 10; n++)
            {
                if (!w.LayTrail(n % World.TKinds)) { all = false; continue; } double l = 0; w.TrailAt(0, out float ax, out float az); far = Math.Max(far, Math.Sqrt(Math.Pow(ax - p.x, 2) + Math.Pow(az - p.z, 2))); for (int i = 1; i <= 200; i++) { w.TrailAt(i / 200f, out float x, out float z); l += Math.Sqrt((x - ax) * (x - ax) + (z - az) * (z - az)); ax = x; az = z; off = Math.Max(off, Math.Max(Math.Abs(x), Math.Abs(z))); } if (Math.Abs(ax - w.trX) + Math.Abs(az - w.trZ) > .1) all = false; lo = Math.Min(lo, l); hi = Math.Max(hi, l);
                long m = w.money; if (w.OpenSecret(p)) all = false; p.x = w.trX + 2; p.z = w.trZ; if (w.SecretFree || w.OpenSecret(p)) all = false; int d = DigFree(w); digs = Math.Max(digs, d); if (w.OpenSecret(p) && w.money > m && w.trOn == 0) done++; p.x = 12; p.z = -9;
            }
            Ok(all && done == 10 && w.SecretsFound == 10, $"desert {seed}: {done} of 10 places dug free and opened, {lo:0}-{hi:0} m of tracks, they begin {far:0} m away or nearer, at most {digs} shovels"); Ok(off < 160, $"inside the desert ({off:0})"); Ok(w.ev.Count(e => e.k == EvKind.AllSecrets) == 1, "the big prize comes once"); long b = w.money; w.LayTrail(0); p.x = w.trX; p.z = w.trZ; DigFree(w); w.OpenSecret(p); Ok(w.money > b && w.money - b < w.SecretPay(true), "later ones pay less"); w.ev.Clear();
        }
        {   // by itself, wiped by a storm, kept when somebody is there
            var w = Real(5); var p = new Player { id = 1, x = 12, z = -9, y = 3 }; w.players[1] = p; w.trIn = 2; w.earned = 0; for (int i = 0; i < 100; i++) w.Tick(.05f); Ok(w.trOn == 0, "nothing before the first licence"); w.earned = 40000; for (int i = 0; i < 1400 && w.trOn == 0; i++) w.Tick(.05f); Ok(w.trOn == 1 && w.ev.Exists(e => e.k == EvKind.TrailNew), "tracks appear"); var k = Copy(w); k.TrailAt(.4f, out float x, out float z); w.TrailAt(.4f, out float x2, out float z2); Ok(k != null && k.trOn == 1 && k.trWhat == w.trWhat && x == x2 && z == z2 && k.trY == w.trY, "the same after loading");
            w.storm = 50; w.ev.Clear(); for (int i = 0; i < 20 * 48; i++) { w.storm = Math.Max(w.storm, 5); w.Tick(.05f); } Ok(w.trOn == 0 && w.ev.Exists(e => e.k == EvKind.TrailGone && e.a == 1), "a storm wipes them out"); k.players[1] = p; p.x = k.trX + 5; p.z = k.trZ; for (int i = 0; i < 20 * 60; i++) { k.storm = Math.Max(k.storm, 5); k.Tick(.05f); } Ok(k.trOn == 1 && k.trFade >= 1, "but the place stays for whoever has come close"); k.storm = 0; k.stormIn = 1e9f; for (int i = 0; i < 20 * 2400; i++) k.Tick(.05f); Ok(k.trOn == 0 || k.trT < 900, "not for ever");
        }
        { string f = new[] { "data/v13.sav", "Tools/CoreTest/data/v13.sav", "../../../data/v13.sav" }.First(File.Exists); var w = new World(); using var r = new BinaryReader(File.OpenRead(f)); bool ok = w.Read(r); Ok(ok && r.BaseStream.Position == r.BaseStream.Length && w.cars.Count == 2 && w.decos.Count == 2 && w.misOn == 2 && w.secrets == 0, $"a desert of 0.17 opens: {w.list.Count} machines"); w.LayTrail(1); var k = Copy(w); Ok(k != null && k.trOn == 1 && k.decos.Count == 2, "and is saved again"); }
        World.Wilds = false;
    }
}

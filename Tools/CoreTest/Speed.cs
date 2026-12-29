using System; using System.Diagnostics; using System.IO; using System.Linq; using SandBarons;
/// <summary>How long the rules take in a big, late game. "dotnet run -c Release speed"</summary>
static class Speed
{
    public static void Run()
    {
        var w = new World(); w.New(5); w.money = 1L << 40; w.earned = 50000000; w.step = World.Steps; World.Wilds = true; w.players[1] = new Player { id = 1, x = 0, z = 0 }; var r = new Random(3); int b = 0; for (int i = 0; i < 6000 && b < 900; i++) { var k = new[] { BKind.Digger, BKind.Belt, BKind.Belt, BKind.Belt, BKind.Solar, BKind.TradePad, BKind.Silo, BKind.Outpost, BKind.Turbine, BKind.Blower, BKind.Lamp, BKind.RobotHub, BKind.Pump, BKind.Outlet }[r.Next(14)]; if (w.Build(k, r.Next(-130, 130), r.Next(-130, 130), r.Next(4)) == 0) b++; }
        for (int i = 0; i < 4; i++) w.BuyCar(VKind.Airship, -40 + i * 30, 40, 0); w.BuyCar(VKind.Titan, 100, 100, 0); w.folk = 0xfff; for (int i = 0; i < 12; i++) w.Hire(); w.ev.Clear(); for (int i = 0; i < 1200; i++) { w.Tick(.05f); w.ev.Clear(); }
        void T(string n, Action a, int k) { double worst = 0, sum = 0; var s = new Stopwatch(); for (int i = 0; i < k; i++) { s.Restart(); a(); s.Stop(); double ms = s.Elapsed.TotalMilliseconds; sum += ms; worst = Math.Max(worst, ms); } Console.WriteLine($"  {n,-34} {sum / k,8:0.000} ms, at most {worst,8:0.00}"); }
        Console.WriteLine($"{w.list.Count} machines, {w.bots.Count} robots, {w.Workers} workers, {w.cars.Count} vehicles"); T("one step of the rules", () => { w.Tick(.05f); w.ev.Clear(); }, 4000); w.ForceStorm(); w.Tick(.05f); T("one step in a storm", () => { w.Tick(.05f); w.ev.Clear(); }, 1500); T("saving, the part in the game", () => { var m = new MemoryStream(); w.Write(new BinaryWriter(m)); }, 12); var ms = new MemoryStream(); w.Write(new BinaryWriter(ms)); T("loading", () => { ms.Position = 0; new World().Read(new BinaryReader(ms)); }, 5); T("a new desert", () => new World().New(r.Next()), 5);
    }
}

using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.16: the small worm, the brooms of the sweeper, the table and the nest in the tent.</summary>
    public partial class Views
    {
        // ---------------- the small worm: the same body as a big one, only smaller
        void PupMove(BeastView v, Vector3 cam, float dt)
        {
            var o = v.o; var p = v.pup; if (o.target != v.ate) { v.ate = o.target; v.eatT = .7f; } v.eatT -= dt; var to = new Vector3(o.x, 0, o.z); float far = new Vector2(o.x - v.pos.x, o.z - v.pos.z).magnitude; v.pos = far > 12 ? to : Vector3.Lerp(v.pos, to, 1 - Mathf.Exp(-dt * 6)); p.little = World.PupSize(o); float s = p.little; p.x = v.pos.x; p.z = v.pos.z; p.yaw = o.yaw;
            p.st = v.eatT > 0 ? WormState.Eating : WormState.Back; float dive = v.eatT > 0 ? Mathf.Sin(Time.time * 2.6f + o.id) * .55f : .15f * Mathf.Sin(Time.time * 1.3f + o.id); p.y = w.f.Height(p.x, p.z) + s * (.75f + dive); v.pos.y = p.y; if ((v.pos - cam).sqrMagnitude > 90 * 90) return; v.worm.Tick(p, dt, w.f);
            if (v.eatT > 0 && Random.value < dt * 20) dust.Grains(v.pos + Vector3.up * s * .4f, 6, 1.1f + s * 2, Vector3.up + Random.insideUnitSphere * .7f, .05f + s * .3f); v.bark -= dt; if (v.bark < 0) { v.bark = Random.Range(7f, 16f); if ((v.pos - cam).sqrMagnitude < 200) Game.I.sfx.At("pup", v.pos, .35f); }
        }

        // ---------------- the sweeper
        void Brooms(Vehicle c, CarView v, float sp, float dt, bool near)
        {
            var m = v.m; float k = v.broom = Mathf.MoveTowards(v.broom, c.blade ? 1 : 0, dt * 1.8f); m.P("front").localRotation = Quaternion.Euler(-13 * (1 - k), 0, 0); if (v.turn == null) { v.turn = new[] { m.P("brushL"), m.P("brushR"), m.P("roller") }; foreach (var t in new[] { v.turn[0], v.turn[1] }) t.SetParent(m.P("front"), true); }
            float r = dt * 420 * k; v.turn[0].Rotate(0, r, 0, Space.Self); v.turn[1].Rotate(0, -r, 0, Space.Self); v.turn[2].Rotate(-r * 1.4f, 0, 0, Space.Self); int load = World.Loaded(c); float f = load / (float)World.SweepCap; var fl = m.P("fill"); fl.gameObject.SetActive(load > 0); fl.localScale = new Vector3(1, Mathf.Clamp(f, .03f, 1), 1); var mt = m.transform;
            if (near && k > .5f && Mathf.Abs(sp) > .3f && c.busy == 1) { for (int i = 0; i < 2; i++) if (Random.value < dt * 26) { var p = mt.TransformPoint(new Vector3(Random.Range(-2.1f, 2.1f), .1f, 3.4f)); dust.Grains(p, 7, 1.6f, (mt.TransformPoint(new Vector3(0, .3f, 1.5f)) - p).normalized + Vector3.up * .5f, .15f); } if (Random.value < dt * 9) dust.Puff(mt.TransformPoint(new Vector3(Random.Range(-2f, 2f), .2f, 3.6f)), .7f, 1, .4f); }
            if (near && c.busy == 2 && Random.value < dt * 16) dust.Puff(mt.TransformPoint(new Vector3(Random.Range(-.9f, .9f), 1.2f, -3.3f)), .7f, 1, .3f); if ((c.driver != 0 || c.auto && Mathf.Abs(sp) > .1f) && Random.value < dt * 5) dust.Smoke(mt.TransformPoint(new Vector3(1.05f, 2.8f, .25f)));
            if (c.auto) { var b = m.P("beacon"); b.gameObject.SetActive(Time.time % 1 < .55f); } else m.P("beacon").gameObject.SetActive(false);
        }

        // ---------------- what stands in the tent
        public static readonly Vector3 TableAt = new Vector3(0, .62f, -.35f), TableFoot = Vector3.zero; Model table, nest; readonly List<Transform> men = new List<Transform>(); int menVer = -1; float diceT; Transform die1, die2; int lastDice;
        static Vector3 On(int i, int n) { int col = i < 12 ? 11 - i : i - 12; float x = (col - 5.5f) * .044f + (col > 5 ? .014f : -.014f), z = i < 12 ? -.205f + Mathf.Min(n, 5) * .036f + (n > 5 ? .01f : 0) : .205f - Mathf.Min(n, 5) * .036f; return new Vector3(x, .603f + (n > 5 ? .012f : 0), z); }
        void Tick12(Vector3 cam, float dt)
        {
            if (!tentAt) return; if (!table) { table = Model.Make("gametable", tentAt); table.transform.localPosition = new Vector3(TableAt.x, 0, TableAt.z); die1 = table.P("die1"); die2 = table.P("die2"); nest = Model.Make("nest", tentAt); nest.transform.localPosition = new Vector3(NestAt.x, 0, NestAt.z); menVer = -1; men.Clear(); foreach (var q in new[] { table, nest }) { q.gameObject.name = "city"; scenery.Add(q.gameObject); tentThings.Add(q.gameObject); } }
            bool egg = w.eggs > 0; var e = nest.P("egg"); if (e.gameObject.activeSelf != egg) e.gameObject.SetActive(egg); if (egg) e.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 9) * 4 * Mathf.Clamp01(Mathf.Sin(Time.time * .7f) * 4 - 3)); if ((tentAt.position - cam).sqrMagnitude > 200) return;
            var t = w.table; int two = t.d1 * 10 + t.d2; if (two != lastDice) { lastDice = two; diceT = .8f; } diceT -= dt; bool show = t.game != 0 && t.d1 > 0; die1.gameObject.SetActive(show); die2.gameObject.SetActive(show); if (show) for (int i = 0; i < 2; i++) { var d = i == 0 ? die1 : die2; float k = Mathf.Clamp01(diceT / .8f); var at = new Vector3(.10f + i * .06f, .620f + Mathf.Abs(Mathf.Sin(k * 9)) * .10f * k, .01f + i * .03f - k * .25f); d.localPosition = at; d.localRotation = k > 0 ? Quaternion.Euler(k * 900, k * 700 + i * 90, 0) : Quaternion.Euler(0, 20 + i * 55, 0) * Face(i == 0 ? t.d1 : t.d2); }
            if (menVer == t.ver) return; menVer = t.ver; int used = 0; void Man(Vector3 p, bool white) { if (used == men.Count) { var g = new GameObject("man"); g.transform.SetParent(table.transform, false); g.AddComponent<MeshFilter>().sharedMesh = table.P("man").GetComponentInChildren<MeshFilter>(true).sharedMesh; g.AddComponent<MeshRenderer>(); men.Add(g.transform); } var q = men[used++]; q.gameObject.SetActive(true); q.localPosition = p; q.GetComponent<MeshRenderer>().sharedMaterial = Mats.Get(white ? "white" : "dark"); }
            if (t.game != Table.Dice) { bool on = t.game == Table.Tavli && t.phase > 0; for (int i = 0; i < 24; i++) { int n = on ? t.pt[i] : i == 23 ? 2 : i == 12 ? 5 : i == 7 ? 3 : i == 5 ? 5 : i == 0 ? -2 : i == 11 ? -5 : i == 16 ? -3 : i == 18 ? -5 : 0; for (int k = 0; k < Mathf.Abs(n); k++) Man(On(i, k), n > 0); } if (on) for (int s = 0; s < 2; s++) for (int k = 0; k < t.bar[s]; k++) Man(new Vector3(0, .615f + k * .012f, s == 0 ? -.05f : .05f), s == 0); } for (int i = used; i < men.Count; i++) men[i].gameObject.SetActive(false);
        }
        /// <summary>Turns a die so that this number lies on top. In the model 1 is up, 2 in front, 3 to the right.</summary>
        static Quaternion Face(int n) => n == 1 ? Quaternion.identity : n == 2 ? Quaternion.Euler(-90, 0, 0) : n == 3 ? Quaternion.Euler(0, 0, 90) : n == 4 ? Quaternion.Euler(0, 0, -90) : n == 5 ? Quaternion.Euler(90, 0, 0) : Quaternion.Euler(180, 0, 0);
        void End12() { table = nest = null; men.Clear(); menVer = -1; }
    }
}

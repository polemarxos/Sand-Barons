using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.15: the funnel under the dunes and the fox.</summary>
    public partial class Views
    {
        // ---------------- the funnel. Its head crawls through the sand; where it stops the dune runs down into it
        class Head { public Model m; public Vector3 at; public float puff, spin; } readonly Dictionary<int, Head> heads = new Dictionary<int, Head>(); public int Swirls;
        void Funnels(Vector3 cam, float dt)
        {
            foreach (var v in b.Values)
            {
                var o = v.b; if (o.kind != BKind.Funnel) continue; if (!heads.TryGetValue(o.id, out var h)) heads[o.id] = h = new Head { m = Model.Make("funnelhead", transform), at = o.turn == 2 ? new Vector3(o.work, 0, o.fly) : new Vector3(o.CX, 0, o.CZ) };
                var to = o.turn > 0 ? new Vector3(o.work, 0, o.fly) : new Vector3(o.CX, 0, o.CZ); bool crawl = o.turn == 1; h.at = crawl ? Vector3.MoveTowards(h.at, to, World.FunnelHead * dt * v.pow) : o.turn == 2 ? Vector3.MoveTowards(h.at, to, 8 * dt) : to;
                float gy = w.f.Height(h.at.x, h.at.z), rock = w.f.Rock(h.at.x, h.at.z); var p = new Vector3(h.at.x, gy, h.at.z); bool far = (p - cam).sqrMagnitude > 9000 || World.Below(cam.y); bool bare = o.turn == 2 && !far && gy - rock < 1.6f; if (h.m.gameObject.activeSelf != bare) h.m.gameObject.SetActive(bare);
                if (bare) { h.m.transform.position = new Vector3(h.at.x, rock + .40f, h.at.z); h.m.P("drill").Rotate(0, dt * 170 * v.pow, 0, Space.Self); } if (far || v.pow < .1f || o.broken) continue; h.puff -= dt; h.spin += dt;
                if (crawl) { if (h.puff < 0) { h.puff = .09f; var r = Random.insideUnitSphere; dust.Puff(p + new Vector3(r.x, .15f, r.z), .8f, 1, .5f); dust.Grains(p + new Vector3(r.z, .05f, r.x) * .6f, 9, 2.1f, Vector3.up + r * .5f, .3f); } continue; }
                if (o.turn != 2) continue;
                for (int i = 0; i < 3; i++) if (Random.value < dt * 34)   // sand runs in from all sides, turning a little like water in a drain
                {
                    float a = Random.value * 6.283f, r = 1.7f + 4.8f * Mathf.Sqrt(Random.value); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var q = new Vector3(h.at.x + d.x * r, 0, h.at.z + d.z * r); q.y = w.f.Height(q.x, q.z); if (q.y - w.f.Rock(q.x, q.z) < .1f) continue; var n = new Vector3(h.at.x + d.x * (r - .8f), 0, h.at.z + d.z * (r - .8f)); n.y = w.f.Height(n.x, n.z); dust.Run(q, (n - q).normalized * (1.1f + 1.6f / r) + new Vector3(-d.z, 0, d.x) * .7f, .5f); Swirls++;
                }
                if (h.puff < 0) { h.puff = .13f; var r = Random.insideUnitSphere; dust.Puff(new Vector3(h.at.x + r.x * 1.5f, gy + .25f, h.at.z + r.z * 1.5f), .9f, 1, .55f); }
            }
            gone.Clear(); foreach (int k in heads.Keys) if (!b.TryGetValue(k, out var v) || v.b.kind != BKind.Funnel) gone.Add(k); foreach (int k in gone) { Destroy(heads[k].m.gameObject); heads.Remove(k); }
        }
        public Vector3 HeadAt(int id) => heads.TryGetValue(id, out var h) ? h.at : Vector3.zero;
        /// <summary>The exits at the sides, each before the belt that leaves there.</summary>
        public static void Sides(Building o, Model m) { foreach (var (n, side) in new[] { ("outR", 1), ("outL", 3) }) { World.SideCell(o, side, out int x, out int z, out _); var e = Quaternion.Euler(0, -o.rot * 90, 0) * new Vector3(x + .5f - o.CX, 0, z + .5f - o.CZ); m.P(n).localPosition = new Vector3(0, 0, e.z); } }
        void Derrick(BView v, float dt)
        {
            var o = v.b; var m = v.m; m.P("drill").Rotate(0, dt * (o.turn == 1 ? 330 : 140) * v.pow * (1 + .3f * o.lv), 0, Space.Self); float k = Mathf.Clamp01(o.Total / (float)World.Cap(o)); var f = m.P("fill"); f.gameObject.SetActive(k > .01f); f.localScale = new Vector3(.8f + .2f * k, .4f + 1.4f * k, .8f + .2f * k);
            Sides(o, m);
            if (v.pow < .2f) return; if (v.exhaust > 0) v.exhaust -= dt; else { v.exhaust = .12f; dust.Fume(m.transform.TransformPoint(new Vector3(Random.value < .5f ? -1 : 1, 1.35f, -1.62f)), .7f); }
            if (o.turn == 2 && Random.value < dt * 8) dust.Puff(m.transform.TransformPoint(new Vector3(0, 1.75f, 0)), .35f, 1, .5f); if (o.turn == 1 && Random.value < dt * 10) dust.Puff(m.transform.TransformPoint(new Vector3(Random.Range(-1.8f, 1.8f), .2f, Random.Range(-1.8f, 1.8f))), .5f, 1, .3f);
        }

        // ---------------- the fox
        static readonly string[] FoxLegs = { "FL", "BL", "FR", "BR" }; public string FoxPose = "";
        void MakeFox(BeastView v)
        {
            v.m = Model.Make("fox", transform); var bd = v.m.P("body"); v.leg = new Transform[4]; v.shin = new Transform[4]; for (int i = 0; i < 4; i++) { v.leg[i] = v.m.P("leg" + FoxLegs[i]); v.shin[i] = v.m.P("shin" + FoxLegs[i]); v.shin[i].SetParent(v.leg[i], true); v.leg[i].SetParent(bd, true); }
            v.m.P("earL").SetParent(v.m.P("head"), true); v.m.P("earR").SetParent(v.m.P("head"), true); v.m.P("head").SetParent(bd, true); v.m.P("tail").SetParent(bd, true); v.m.transform.localScale = Vector3.one * 1.25f;
        }
        static float Ease(float a) => Mathf.SmoothStep(0, 1, a); static float To(ref float a, bool on, float dt, float sec) => a = Mathf.MoveTowards(a, on ? 1 : 0, dt / sec);
        /// <summary>It trots with the legs crosswise and gallops when it is in a hurry, sits like a dog, digs with both front paws and rolls up in a storm.</summary>
        void FoxMove(BeastView v, float sp, float dt)
        {
            var o = v.o; var m = v.m; var bd = m.P("body"); float T = Time.time, k = Mathf.Clamp01(sp / 1.1f), run = Mathf.Clamp01((sp - 4.6f) / 2.5f); bool still = sp < .25f; v.still = still ? v.still + dt : 0;
            bool digs = o.st == 4, curl = w.storm > 0 && still, sits = still && !digs && !curl && (o.st == 2 || o.st == 5 || v.still > 1.6f && (o.st == 1 || Mathf.Repeat(T * .05f + o.id, 1) < .5f)); FoxPose = digs ? "digs" : curl ? "curls" : sits ? "sits" : still ? "stands" : run > .5f ? "runs" : "walks";
            float S = Ease(To(ref v.sit, sits, dt, .45f)), D = Ease(To(ref v.bite, digs, dt, .3f)), C = Ease(To(ref v.lie, curl, dt, 1.1f)); v.ph += dt * (still ? 0 : 5.5f + sp * 1.75f);
            m.transform.SetPositionAndRotation(v.pos, Lie(w.f, v.pos.x, v.pos.z, v.yaw, .22f, .12f)); float hop = Mathf.Abs(Mathf.Sin(v.ph)) * .014f * k * (1 - run) + Mathf.Max(0, Mathf.Sin(v.ph)) * .07f * run, breath = Mathf.Sin(T * (run > 0 ? 9 : 2.6f)) * .002f;
            bd.localPosition = new Vector3(0, .30f + hop + breath - S * .093f - D * .035f - C * .215f, D * Mathf.Sin(T * 11) * .012f); float pitch = -40 * S + 17 * D + Mathf.Sin(v.ph + .7f) * 9 * run; bd.localRotation = Quaternion.Euler(pitch, D * Mathf.Sin(T * 1.7f) * 7, Mathf.Sin(v.ph) * 2 * k * (1 - run) + C * 8);
            for (int i = 0; i < 4; i++)
            {
                bool back = (i & 1) == 1, left = i < 2; float trot = left ^ back ? 0 : Mathf.PI, gal = (back ? Mathf.PI * .9f : 0) + (left ? .5f : 0), p = v.ph + Mathf.Lerp(trot, gal, run), sw = Mathf.Sin(p) * (24 + 20 * run) * k, lift = Mathf.Max(0, Mathf.Cos(p)) * (38 + 22 * run) * k, leg = -sw - lift * .3f, shin = back ? lift * .7f : lift;
                if (back) { leg = Mathf.Lerp(leg, -66 - pitch, S); shin = Mathf.Lerp(shin, -20, S); leg = Mathf.Lerp(leg, -14 - pitch, D); shin = Mathf.Lerp(shin, 14, D); leg = Mathf.Lerp(leg, -82, C); shin = Mathf.Lerp(shin, -6, C); }
                else { leg = Mathf.Lerp(leg, -pitch, S); shin = Mathf.Lerp(shin, 0, S); float q = Mathf.Repeat(T * 3.1f + (left ? 0 : .5f), 1), st = q < .55f ? Mathf.Lerp(-58, 34, q / .55f) : Mathf.Lerp(34, -58, (q - .55f) / .45f); leg = Mathf.Lerp(leg, st, D); shin = Mathf.Lerp(shin, q < .55f ? 8 : 62, D); leg = Mathf.Lerp(leg, -80, C); shin = Mathf.Lerp(shin, 4, C); }
                v.leg[i].localRotation = Quaternion.Euler(leg, 0, 0); v.shin[i].localRotation = Quaternion.Euler(shin, 0, 0);
            }
            // it looks at the one it follows, and at the ground when it has found something
            var hd = m.P("head"); float yaw = Mathf.Sin(T * .37f + o.id) * 24 * (1 - k), nod = 0; if (o.st > 0 && !digs && w.players.TryGetValue(o.owner, out var pl)) { var d = new Vector3(pl.x, pl.y + 1.4f, pl.z) - (v.pos + Vector3.up * .45f); float a = Mathf.DeltaAngle(v.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), dist = new Vector2(d.x, d.z).magnitude; bool down = o.st == 5 && Mathf.Repeat(T, 5) > 3.4f; if (dist < 14 && Mathf.Abs(a) < 120 && still && !down) { yaw = Mathf.Clamp(a, -65, 65); nod = -Mathf.Clamp(Mathf.Atan2(d.y, dist) * Mathf.Rad2Deg, -20, 38); } else if (down) { yaw = 0; nod = 42; } }
            v.look = new Vector2(Mathf.Lerp(v.look.x, yaw, 1 - Mathf.Exp(-dt * 7)), Mathf.Lerp(v.look.y, nod, 1 - Mathf.Exp(-dt * 7))); float bark = Mathf.Max(0, v.bark -= dt); hd.localRotation = Quaternion.Euler(-pitch * (1 - D) + D * 14, 0, 0) * Quaternion.Euler(v.look.y - bark * 60 + Mathf.Sin(v.ph * 2) * 3 * k + D * Mathf.Sin(T * 19) * 4, v.look.x + C * 50, D * Mathf.Sin(T * 9) * 5);
            float tw = Mathf.Repeat(T * .43f + o.id * .3f, 1); m.P("earL").localRotation = Quaternion.Euler(-run * 38 - C * 30, 0, (tw < .05f ? Mathf.Sin(tw * 126) * 12 : 0) + 5 * Mathf.Sin(T * .8f)); m.P("earR").localRotation = Quaternion.Euler(-run * 38 - C * 30, 0, (tw > .5f && tw < .55f ? Mathf.Sin(tw * 126) * 12 : 0) - 5 * Mathf.Sin(T * .7f));
            bool glad = o.st > 0 && (still && o.st != 2 || o.st == 5); m.P("tail").localRotation = Quaternion.Euler(-pitch * .8f - run * 12 + S * 12 + Mathf.Sin(v.ph * 2 + 1) * 6 * k, (glad ? Mathf.Sin(T * 11) * 26 : Mathf.Sin(T * 1.3f) * 9) * (1 - C) + C * 105, 0);
            if (digs) { var f = m.transform; if (Random.value < dt * 26) dust.Grains(v.pos + f.forward * .22f + Vector3.up * .06f, 10, 2.6f, -f.forward + Vector3.up * .9f + Random.insideUnitSphere * .3f, .10f); if (Random.value < dt * 5) dust.Puff(v.pos + f.forward * .2f, .4f, 1, .3f); } else if (sp > 4 && Random.value < dt * 9) dust.Puff(v.pos, .25f, 1, .2f);
            if (o.st == 5 && (v.yap -= dt) < 0) { v.yap = Random.Range(3.2f, 6.5f); Bark(o.id); }
        }
        public void Bark(int id) { if (!beasts.TryGetValue(id, out var v)) return; v.bark = .28f; Game.I.sfx.At("fox", v.pos + Vector3.up * .5f, .6f); }
        void Tick11(Vector3 cam, float dt) { Funnels(cam, dt); Tick12(cam, dt); } void End11() { FinStop(); End12(); End14(); foreach (var h in heads.Values) if (h.m) Destroy(h.m.gameObject); heads.Clear(); }
    }
}

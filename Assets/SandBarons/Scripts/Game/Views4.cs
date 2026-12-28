using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>The green round the pumps, the robots, what the guns fire.</summary>
    public partial class Views
    {
        // ---------------- the oasis
        class Sort { public (Mesh m, Material mat)[] parts; public readonly List<Matrix4x4> at = new List<Matrix4x4>(); public bool shade; }
        Sort[] plants; Texture2D greenT; public readonly byte[] green = new byte[320 * 320]; float greenWait; bool wasGreen;
        static Sort Kind(string n, bool shade, params string[] mats) { var l = new List<(Mesh, Material)>(); foreach (var q in mats) { var m = Mats.Get(q); m.enableInstancing = true; l.Add((Model.MeshOf(n, q), m)); } return new Sort { parts = l.ToArray(), shade = shade }; }
        void Oasis(Vector3 cam, float dt)
        {
            greenWait -= dt; if (greenWait < 0) { greenWait = 1; Grow(cam); } if (plants == null) return;
            foreach (var s in plants) for (int k = 0; k < s.at.Count; k += 1023) { int n = Mathf.Min(1023, s.at.Count - k); s.at.CopyTo(k, buf, 0, n); foreach (var p in s.parts) if (p.m) Graphics.DrawMeshInstanced(p.m, 0, p.mat, buf, n, null, s.shade ? ShadowCastingMode.On : ShadowCastingMode.Off, true); }
        }
        void Grow(Vector3 cam)
        {
            var wells = w.list.FindAll(b => b.kind == BKind.Well); if (!greenT) { greenT = new Texture2D(320, 320, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp }; Shader.SetGlobalTexture("_Green", greenT); greenT.LoadRawTextureData(green); greenT.Apply(); } if (wells.Count == 0 && !wasGreen) return; wasGreen = wells.Count > 0;
            System.Array.Clear(green, 0, green.Length); if (plants == null) plants = new[] { Kind("grasstuft", false, "leaf"), Kind("bush", true, "leaf", "leafstem", "flower"), Kind("palm", true, "leaf", "leafstem", "trunk", "date") }; foreach (var s in plants) s.at.Clear();
            foreach (var b in wells)
            {
                float r = World.WaterReach * (.15f + .85f * b.cargo / 100f); int x0 = Mathf.FloorToInt(b.CX), z0 = Mathf.FloorToInt(b.CZ); for (int j = -16; j <= 16; j++) for (int i = -16; i <= 16; i++) { int X = x0 + i + 160, Z = z0 + j + 160; if (X < 0 || Z < 0 || X > 319 || Z > 319) continue; float d = Mathf.Sqrt((x0 + i + .5f - b.CX) * (x0 + i + .5f - b.CX) + (z0 + j + .5f - b.CZ) * (z0 + j + .5f - b.CZ)); if (d < r) green[Z * 320 + X] = (byte)Mathf.Max(green[Z * 320 + X], 255 * Mathf.Min(1, (r - d) / 3)); }
                if ((new Vector2(b.CX - cam.x, b.CZ - cam.z)).sqrMagnitude > 15000) continue; var g = new System.Random(b.x * 971 + b.z * 13 + 5); for (int k = 0; k < 960; k++)
                {
                    float a = (float)g.NextDouble() * 6.283f, d = 2.4f + 12.2f * Mathf.Sqrt((float)g.NextDouble()), x = b.CX + Mathf.Cos(a) * d, z = b.CZ + Mathf.Sin(a) * d, yaw = (float)g.NextDouble() * 360, sz = .75f + .6f * (float)g.NextDouble(); int kind = k < 905 ? 0 : k < 946 ? 1 : 2; float grown = Mathf.Clamp01((r - d) / (kind == 2 ? 5 : 2.2f)); if (grown <= .02f) continue; float h = w.f.Height(x, z); if (h - w.f.Rock(x, z) > .16f) continue; float m = kind == 2 ? 1.1f : .1f; if (w.At(Mathf.FloorToInt(x), Mathf.FloorToInt(z)) != null || kind == 2 && (w.At(Mathf.FloorToInt(x + m), Mathf.FloorToInt(z)) != null || w.At(Mathf.FloorToInt(x - m), Mathf.FloorToInt(z)) != null || w.At(Mathf.FloorToInt(x), Mathf.FloorToInt(z + m)) != null || w.At(Mathf.FloorToInt(x), Mathf.FloorToInt(z - m)) != null)) continue;
                    plants[kind].at.Add(Matrix4x4.TRS(new Vector3(x, h - .02f, z), Quaternion.Euler(0, yaw, 0), Vector3.one * (sz * grown * (kind == 0 ? 1.05f : 1))));
                }
            }
            greenT.LoadRawTextureData(green); greenT.Apply();
        }

        // ---------------- robots
        class BotView { public Model m; public Vector3 p; public float yaw, t; } readonly Dictionary<int, BotView> botV = new Dictionary<int, BotView>();
        void Robots(float dt)
        {
            gone.Clear(); foreach (var k in botV.Keys) if (!w.bots.Exists(o => o.id == k)) gone.Add(k); foreach (int k in gone) { Destroy(botV[k].m.gameObject); botV.Remove(k); }
            foreach (var o in w.bots)
            {
                w.byId.TryGetValue(o.hub, out var h); if (h == null) continue; bool rest = o.job == BotJob.Idle && Mathf.Abs(o.x - h.CX) + Mathf.Abs(o.z - h.CZ) < 2.2f; if (!botV.TryGetValue(o.id, out var v)) botV[o.id] = v = new BotView { m = Model.Make("bot", transform), p = new Vector3(o.x, h.y + .6f, o.z) }; Vector3 to; if (rest) to = new Vector3(h.CX, h.y + .55f, h.CZ) + Quaternion.Euler(0, h.rot * 90, 0) * new Vector3((o.n - 1) * .92f, 0, .52f);
                else { float g = w.f.Height(o.x, o.z); var b = w.At(Mathf.FloorToInt(o.x), Mathf.FloorToInt(o.z)); if (b != null) g = Mathf.Max(g, b.y + Solid[(int)b.kind]); bool near = o.t > .05f && o.job != BotJob.Idle; to = new Vector3(o.x, g + (o.job == BotJob.Dig && near ? .62f : near ? .75f : 1.9f), o.z); }
                var was = v.p; v.p = (to - v.p).sqrMagnitude > 400 ? to : new Vector3(Mathf.Lerp(v.p.x, to.x, 1 - Mathf.Exp(-dt * 7)), Mathf.Lerp(v.p.y, to.y, 1 - Mathf.Exp(-dt * 2.6f)), Mathf.Lerp(v.p.z, to.z, 1 - Mathf.Exp(-dt * 7))); var mv = (v.p - was) / Mathf.Max(dt, 1e-3f); mv.y = 0; float sp = mv.magnitude; if (sp > .5f) v.yaw = Mathf.LerpAngle(v.yaw, Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg, dt * 6); else if (rest) v.yaw = Mathf.LerpAngle(v.yaw, h.rot * 90, dt * 3); v.t += dt; bool on = h.on; v.m.transform.SetPositionAndRotation(v.p + Vector3.up * (on && !rest ? Mathf.Sin(v.t * 3 + o.n) * .05f : 0), Quaternion.Euler(Mathf.Min(sp, 7) * 2.6f, v.yaw, Mathf.Sin(v.t * 2.2f + o.n * 2) * 2)); if (on) for (int i = 0; i < 4; i++) v.m.P("fan" + i).Rotate(0, dt * (rest ? 300 : 1900), 0, Space.Self);
                bool work = o.t > .1f && (o.job == BotJob.Dig || o.job == BotJob.Repair) && sp < 1; float w1 = work ? Mathf.Sin(v.t * 11) * 22 : 0; v.m.P("armL").localRotation = Quaternion.Euler(w1, 0, 0); v.m.P("armR").localRotation = Quaternion.Euler(-w1, 0, 0);
                if (work && o.job == BotJob.Dig) { var gp = new Vector3(v.p.x, w.f.Height(v.p.x, v.p.z), v.p.z); if (Random.value < dt * 14) dust.Grains(gp, 9, 1.4f, Vector3.up, .15f); if (Random.value < dt * 5) dust.Puff(gp, .5f, 1, .4f); } if (work && o.job == BotJob.Repair && Random.value < dt * 26) dust.Spark(v.p + v.m.transform.rotation * new Vector3(0, -.35f, .2f));
                if (o.load > 0 && (int)o.item < inst.Length) inst[(int)o.item].Add(Matrix4x4.TRS(v.p + Vector3.down * .52f, Quaternion.Euler(0, v.yaw, 0), Vector3.one * (o.item == Item.Crystal ? .4f : .95f)));
            }
        }

        // ---------------- guns
        class Bolt { public GameObject g; public Vector3 a, b; public float t, len, arc; public bool hot; } readonly List<Bolt> bolts = new List<Bolt>();
        public void Fire(int id, Vector3 to)
        {
            if (!b.TryGetValue(id, out var v)) return; v.aim = to; v.shot = 1; var gun = v.m.P("gun"); if (!gun) return; bool hot = v.b.kind == BKind.Cannon; var from = gun.TransformPoint(new Vector3(0, 0, hot ? 1.9f : 1.6f)); GameObject g; if (hot) { g = Model.Make("shell", transform).gameObject; var l = g.AddComponent<Light>(); l.range = 9; l.intensity = 2.2f; l.color = new Color(1, .5f, .15f); }
            else { g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(transform, false); g.transform.localScale = new Vector3(.07f, .07f, 1.6f); g.GetComponent<MeshRenderer>().sharedMaterial = Mats.Get("steel"); } float d = Vector3.Distance(from, to); bolts.Add(new Bolt { g = g, a = from, b = to, len = d / (hot ? 48 : 85), arc = hot ? d * .12f : 0, hot = hot }); g.transform.position = from; if (hot) for (int i = 0; i < 5; i++) dust.Smoke(from + Random.insideUnitSphere * .3f); dust.Puff(from, hot ? 1.2f : .4f, hot ? 4 : 2, .4f);
        }
        void Bolts(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--) { var q = bolts[i]; q.t += dt / q.len; float t = Mathf.Min(1, q.t); var p = Vector3.Lerp(q.a, q.b, t) + Vector3.up * (4 * t * (1 - t) * q.arc); var d = p - q.g.transform.position; if (d.sqrMagnitude > 1e-4f) q.g.transform.rotation = Quaternion.LookRotation(d); q.g.transform.position = p; if (q.hot && Random.value < dt * 40) dust.Spark(p); if (q.t < 1) continue; if (q.hot) { dust.Puff(p, 2.4f, 8, 1.2f); for (int k = 0; k < 14; k++) dust.Spark(p + Random.insideUnitSphere * 1.2f); Game.I.sfx.At("burst", p, .7f); } else { dust.Puff(p, .8f, 3, .6f); Game.I.sfx.At("thump", p, .6f); } Destroy(q.g); bolts.RemoveAt(i); }
        }
        void Guns(BView v, float dt)
        {
            var o = v.b; var m = v.m; var tu = m.P("turret"); var gun = m.P("gun"); if (gun.parent != tu) { gun.SetParent(tu, true); if (m.P("bolt")) m.P("bolt").SetParent(gun, true); } v.shot = Mathf.Max(0, v.shot - dt / (o.kind == BKind.Cannon ? .5f : 1.2f)); Worm t = null; float bd = 1e9f; foreach (var q in w.worms) if (q.wild && q.st == WormState.Raid) { float d = new Vector2(q.x - o.CX, q.z - o.CZ).sqrMagnitude; if (d < bd) { bd = d; t = q; } } float yaw = o.rot * 90 + Mathf.Sin(Time.time * .25f + o.id) * 30, pitch = -8; if (t != null && bd < 5000) { var d = new Vector3(t.x, t.y + 1, t.z) - gun.position; yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg - (o.kind == BKind.Cannon ? 14 : 0), -50, 20); }
            tu.rotation = Quaternion.RotateTowards(tu.rotation, Quaternion.Euler(0, yaw, 0), dt * (t != null ? 120 : 20)); gun.localRotation = Quaternion.RotateTowards(gun.localRotation, Quaternion.Euler(pitch, 0, 0), dt * 60); if (m.P("bolt")) m.P("bolt").gameObject.SetActive(v.shot < .25f); if (o.kind == BKind.Cannon) { if (!v.set) { v.set = true; v.rest = gun.localPosition; } gun.localPosition = v.rest - gun.localRotation * Vector3.forward * (.38f * v.shot * v.shot); }
        }
        float drumT; public void Beat() { drumT = 3.2f; }
        void Drums(BView v, float dt) { float a = 0; if (drumT > 0) { float t = drumT % 1.05f / 1.05f; a = t > .3f ? -(1 - t) / .7f * 48 : -48 * (t / .3f); } v.m.P("beater").localRotation = Quaternion.Euler(a, 0, 0); }
        float beatAt; void DrumTick(float dt) { if (drumT <= 0) return; float was = drumT; drumT -= dt; if (Mathf.Floor(was / 1.05f) != Mathf.Floor(drumT / 1.05f)) { foreach (var v in b.Values) if (v.b.kind == BKind.Drum) { Game.I.sfx.At("thunder", v.m.transform.position, 1); dust.Puff(v.m.transform.position + Vector3.up * 1.5f, 3f, 10, .8f); } } }
        void End4() { foreach (var v in botV.Values) Destroy(v.m.gameObject); botV.Clear(); foreach (var q in bolts) Destroy(q.g); bolts.Clear(); if (plants != null) foreach (var s in plants) s.at.Clear(); System.Array.Clear(green, 0, green.Length); wasGreen = true; greenWait = 0; drumT = 0; }
    }
}

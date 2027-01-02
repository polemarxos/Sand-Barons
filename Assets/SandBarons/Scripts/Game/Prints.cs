using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.18: whoever walks or drives leaves marks with real depth in the sand. They live in a map that moves along with the camera; wind and time wipe them out.</summary>
    public partial class Views
    {
        public const int Boot = 0, Pad2 = 1, Paw = 2, Tyre = 3, Bars = 4, Prick = 5, Dent = 6, Drag = 7; static readonly float[] Wide = { 30, 150 }; const int Most = 7000; const float Life = 260;
        struct Stamp { public float x, z, y, yaw, w, l, power, t, life; public byte kind; public ushort phase; }
        readonly List<Stamp> prints = new List<Stamp>(); int printAt; readonly RenderTexture[] press = new RenderTexture[2]; Material pressM; Mesh pressQ; readonly Vector2[] pressC = new Vector2[2]; readonly bool[] pressAll = new bool[2]; float pressT; int pressNew; readonly List<Vector3> pv = new List<Vector3>(); readonly List<Vector4> pu = new List<Vector4>(); readonly List<Color> pc = new List<Color>(); readonly List<int> pt = new List<int>(); public int Prints => prints.Count;
        /// <summary>Presses one mark. w, l: half of its width and length in metres.</summary>
        /// <summary>On the canvas floor of the tent: no prints, no dust, soft steps.</summary>
        public bool OnCloth(float x, float z) { if (!tentAt) return false; World.TentLocal(x, z, out float a, out float b); return Mathf.Abs(a) < 3.4f && b > -2.8f && b < 2.8f || Mathf.Abs(a) < 1.4f && b > 0 && b < 3.7f; }
        public void Press(int kind, float x, float z, float yaw, float wide, float len, float power, float phase = 0, float life = Life)
        {
            if (w == null || PostFx.quality == 0 || OnCloth(x, z)) return; float y = w.f.Height(x, z); if (y - w.f.Rock(x, z) < .04f) return; var s = new Stamp { kind = (byte)kind, x = x, z = z, y = y, yaw = yaw * Mathf.Deg2Rad, w = wide, l = len, power = power, t = Time.time, life = life, phase = (ushort)(Mathf.Repeat(phase, 64) * 1000) };
            if (prints.Count < Most) prints.Add(s); else { prints[printAt] = s; printAt = (printAt + 1) % Most; pressAll[0] = pressAll[1] = true; } pressNew++;
        }
        void Quad(in Stamp s, float a, int c)
        {
            float sw = c == 0 ? s.w : Mathf.Sign(s.w) * Mathf.Max(Mathf.Abs(s.w), .13f), sl = c == 0 ? s.l : Mathf.Max(s.l, .19f), W = Wide[c], u = (s.x - pressC[c].x) / W + .5f, v = (s.z - pressC[c].y) / W + .5f, m = Mathf.Max(Mathf.Abs(sw), sl) / W; if (u < -m || v < -m || u > 1 + m || v > 1 + m) return; float sn = Mathf.Sin(s.yaw) / W, cs = Mathf.Cos(s.yaw) / W; int o = pv.Count;
            for (int i = 0; i < 4; i++) { float x = (i & 1) == 0 ? -1 : 1, y = i < 2 ? -1 : 1; pv.Add(new Vector3(u + cs * x * sw + sn * y * sl, v - sn * x * sw + cs * y * sl, 0)); pu.Add(new Vector4(x, y, s.kind, s.kind == Tyre || s.kind == Bars ? s.l * 2 : a)); pc.Add(new Color(s.phase / 64000f, a, 0, 1)); } pt.Add(o); pt.Add(o + 1); pt.Add(o + 2); pt.Add(o + 2); pt.Add(o + 1); pt.Add(o + 3);
        }
        float Fresh(in Stamp s) { float a = s.power * Mathf.Clamp01((s.life - (Time.time - s.t)) / (s.life * .5f)); return a <= 0 ? 0 : a * Mathf.Clamp01(1.4f - Mathf.Abs(w.f.Height(s.x, s.z) - s.y) * 12); }
        void PrintsTick(Vector3 cam, float dt)
        {
            TrailTick(dt);
            if (PostFx.quality == 0 || World.Below(cam.y)) { Shader.SetGlobalVector("_PrintAt", Vector4.zero); Shader.SetGlobalVector("_PrintFar", Vector4.zero); return; } if (!pressM) pressM = new Material(Resources.Load<Shader>("Shaders/Print")); if (!pressQ) { pressQ = new Mesh { name = "prints", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; pressQ.MarkDynamic(); }
            pressT -= dt; if (w.storm > 0 && Time.frameCount % 20 == 0) for (int i = 0; i < prints.Count; i++) { var s = prints[i]; s.t -= dt * 200; prints[i] = s; }   // a storm wipes ten times as fast
            if (pressT <= 0) { pressT = 2.5f; pressAll[0] = pressAll[1] = true; prints.RemoveAll(s => Time.time - s.t > s.life); if (printAt >= prints.Count) printAt = 0; } var fwd = Game.I.cam.transform.forward; var was = RenderTexture.active;
            for (int c = 0; c < 2; c++)
            {
                int size = c == 1 ? 1024 : PostFx.quality > 2 ? 2048 : PostFx.quality > 1 ? 1536 : 1024; var p = press[c]; if (!p || p.width != size) { if (p) p.Release(); p = press[c] = new RenderTexture(size, size, 0, RenderTextureFormat.RG16, RenderTextureReadWrite.Linear) { name = "prints", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; } if (!p.IsCreated()) { p.Create(); pressAll[c] = true; }
                float ahead = c == 0 ? 6 : 0; var want = new Vector2(cam.x + fwd.x * ahead, cam.z + fwd.z * ahead); float slack = c == 0 ? 4 : 20; if ((want - pressC[c]).sqrMagnitude > slack * slack) { float g = Wide[c] / size * 8; pressC[c] = new Vector2(Mathf.Round(want.x / g) * g, Mathf.Round(want.y / g) * g); pressAll[c] = true; }
                if (!pressAll[c] && pressNew == 0) continue; pv.Clear(); pu.Clear(); pc.Clear(); pt.Clear(); int from = pressAll[c] ? 0 : Mathf.Max(0, prints.Count - pressNew); for (int i = from; i < prints.Count; i++) { var s = prints[i]; float a = Fresh(s); if (a > .03f) Quad(s, a, c); } if (pressAll[c]) foreach (var s in old) { float a = Fresh(s) * (1 - w.trFade); if (a > .03f) Quad(s, a, c); }
                Graphics.SetRenderTarget(p); if (pressAll[c]) GL.Clear(false, true, Color.clear); if (pt.Count > 0) { pressQ.Clear(); pressQ.SetVertices(pv); pressQ.SetUVs(0, pu); pressQ.SetColors(pc); pressQ.SetTriangles(pt, 0, false); pressM.SetPass(0); Graphics.DrawMeshNow(pressQ, Matrix4x4.identity); } p.GenerateMips(); pressAll[c] = false;
                Shader.SetGlobalTexture(c == 0 ? "_PrintT" : "_PrintF", p); Shader.SetGlobalVector(c == 0 ? "_PrintAt" : "_PrintFar", new Vector4(pressC[c].x, pressC[c].y, Wide[c], 1f / size));
            }
            RenderTexture.active = was; pressNew = 0;
        }
        // ---------------- wheels, tracks and feet
        class Roll { public Vector3 p; public float len, t; public bool set; } readonly Dictionary<int, Roll> rolls = new Dictionary<int, Roll>();
        void Mark(int key, Vector3 p, Vector3 side, float wide, bool ground, bool bars)
        {
            if (!rolls.TryGetValue(key, out var r)) rolls[key] = r = new Roll(); r.t = Time.time; if (!ground || !r.set) { r.set = ground; r.p = p; return; } var d = p - r.p; d.y = 0; float l = d.magnitude; if (l < .22f) return; if (l > 4) { r.p = p; return; }
            int n = Mathf.CeilToInt(l / .45f); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; for (int i = 0; i < n; i++) { var c = r.p + d * ((i + .5f) / n); Press(bars ? Bars : Tyre, c.x, c.z, yaw, wide * .62f, l / n * .5f * 1.6f, bars ? 1 : .62f, r.len + l * (i + .5f) / n, 150); } r.len = (r.len + l) % 64; r.p = p;
        }
        /// <summary>Feet of whoever walks: left and right in turn, by the way that was gone.</summary>
        void Walk(int key, int kind, Vector3 p, float yaw, float gauge, float stride, float wide, float len, float power)
        {
            if (!rolls.TryGetValue(key, out var r)) rolls[key] = r = new Roll(); r.t = Time.time; if (!r.set) { r.set = true; r.p = p; return; } var d = p - r.p; d.y = 0; float l = d.magnitude; if (l > 5) { r.p = p; return; } if (l < stride) return; r.p = p; r.len = r.len > 0 ? -1 : 1; var s = Quaternion.Euler(0, yaw, 0) * Vector3.right * (gauge * r.len); if (w.At(Mathf.FloorToInt(p.x + s.x), Mathf.FloorToInt(p.z + s.z)) != null) return; Press(kind, p.x + s.x, p.z + s.z, yaw + r.len * 6, wide * -r.len, len, power);
        }
        /// <summary>My own feet: they walk where I go, not where I look.</summary>
        public void Foot(Vector3 p, float look, Vector3 vel) { vel.y = 0; float sp = vel.magnitude, yaw = sp > 1 && Mathf.Abs(Mathf.DeltaAngle(look, Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg)) < 100 ? Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg : look; Walk(-77, Boot, p, yaw, .115f, Mathf.Lerp(.55f, 1.05f, Mathf.Clamp01(sp / 7)), .075f, .16f, .8f); }
        void EndPrints() { EndTrail(); prints.Clear(); rolls.Clear(); printAt = 0; pressAll[0] = pressAll[1] = true; Shader.SetGlobalVector("_PrintAt", Vector4.zero); Shader.SetGlobalVector("_PrintFar", Vector4.zero); }
    }
}

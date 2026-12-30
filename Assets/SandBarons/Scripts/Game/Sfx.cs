using System; using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Real recordings from Resources/Audio (credits there). Where one is missing, a sound made in code steps in.</summary>
    public class Sfx : MonoBehaviour
    {
        const int SR = 44100; readonly Dictionary<string, List<AudioClip>> c = new Dictionary<string, List<AudioClip>>(); AudioSource ui, amb, amb2, music, music2, hand; readonly AudioSource[] pool = new AudioSource[18]; int next; readonly System.Random r = new System.Random(4);
        class Loop { public AudioSource s; public float want, tone = 1; public Vector3 at; } readonly Dictionary<string, Loop> loops = new Dictionary<string, Loop>(); public static float MusicVol = .5f;
        static readonly (string, float)[] Kinds = { ("belt", .35f), ("machine", .45f), ("furnace", .5f), ("digger", .5f), ("turbine", .4f), ("drone", .4f), ("buggy", .6f), ("dozer", .7f), ("worm", .8f), ("vac", .5f), ("train", .75f), ("sand", .55f), ("twist", .9f), ("air", .45f), ("pump", .5f), ("cable", .5f), ("crest", .5f), ("coil", .32f) };
        float Rn() => (float)r.NextDouble() * 2 - 1;
        AudioClip Make(float len, Func<float, float> f, bool loop = false) { int n = (int)(len * SR); var d = new float[n]; float pk = 0; for (int i = 0; i < n; i++) { d[i] = f(i / (float)SR); pk = Mathf.Max(pk, Mathf.Abs(d[i])); } if (loop) { int x = SR / 5; for (int i = 0; i < x; i++) { float k = i / (float)x; d[i] = d[i] * k + d[n - x + i] * (1 - k); } Array.Resize(ref d, n - x); n -= x; } for (int i = 0; i < n; i++) d[i] *= .7f / pk; var a = AudioClip.Create("s", n, 1, SR, false); a.SetData(d, 0); return a; }
        AudioClip Hiss(float len, float lo, float hi, float att, float dec, bool loop = false) { float a = 0, b = 0; return Make(len, t => { float n = Rn(); a += (n - a) * (1 - Mathf.Exp(-6.283f * hi / SR)); b += (a - b) * (1 - Mathf.Exp(-6.283f * lo / SR)); return (a - b) * (loop ? 1 : Mathf.Clamp01(t / att) * Mathf.Exp(-Mathf.Max(0, t - att) / dec)); }, loop); }
        AudioClip Made(string n)
        {
            float Bell(float t, float f, float d) => t < 0 ? 0 : Mathf.Exp(-t / d) * (Mathf.Sin(6.283f * f * t) + .4f * Mathf.Sin(6.283f * f * 2.76f * t) * Mathf.Exp(-t * 9)); float ph = 0;
            switch (n)
            {
                // a pump: two strokes a second, wet, with a hum under them
                case "loop_pump": { float a = 0; return Make(4, t => { a += (Rn() - a) * .10f; float k = Mathf.Pow(.5f + .5f * Mathf.Sin(6.283f * 2 * t), 3); return a * (.25f + 1.6f * k) + .16f * Mathf.Sin(6.283f * 48 * t) + .08f * Mathf.Sin(6.283f * 97 * t) * (1 + k); }, true); }
                // coils of the big machines: a clean whine over a hum
                case "loop_coil": return Make(4, t => .5f * Mathf.Sin(6.283f * 110 * t) + .22f * Mathf.Sin(6.283f * 220.5f * t) + .10f * Mathf.Sin(6.283f * 880 * t) * (.6f + .4f * Mathf.Sin(6.283f * 3 * t)) + .06f * Rn(), true);
                // wind over the edge of a dune: hissing, with grains in it
                case "loop_crest": { float a = 0, q = 0; return Make(6, t => { float x = Rn(); a += (x - a) * .35f; q += (a - q) * .05f; float g = .55f + .25f * Mathf.Sin(6.283f * t / 3) + .2f * Mathf.Sin(6.283f * t * 1.5f + 1); return (a - q) * g + (r.NextDouble() < .0016 ? Rn() * .5f : 0); }, true); }
                // a camel: a long rattling groan
                case "camel": { float f = 0; return Make(1.7f, t => { f += (96 + 34 * Mathf.Sin(t * 2.4f) - 14 * t) / SR; float s = Mathf.Repeat(f, 1), v = Mathf.Exp(-s * 5) * Mathf.Sin(6.283f * 430 * s * .010f) + Mathf.Exp(-s * 8) * Mathf.Sin(6.283f * s * 6.5f) * .7f; return (v * (.75f + .35f * Mathf.Sin(6.283f * 23 * t)) + Rn() * .05f) * Mathf.Clamp01(t * 7) * Mathf.Clamp01((1.7f - t) * 3); }); }
                // legs of a scorpion on sand
                case "skitter": return Make(.9f, t => { float k = Mathf.Repeat(t * 21, 1); return Rn() * Mathf.Exp(-k * 14) * (.5f + .5f * Mathf.Sin(t * 37)) * Mathf.Clamp01((.9f - t) * 5); });
                // dice on wood
                case "dice": return Make(.8f, t => { float d = 0; foreach (var (at, g, f) in new[] { (0f, 1f, 1900f), (.07f, .8f, 2300f), (.16f, .7f, 1750f), (.22f, .5f, 2500f), (.33f, .42f, 2050f), (.41f, .28f, 2350f), (.52f, .16f, 1900f) }) { float q = t - at; if (q > 0) d += g * (Mathf.Sin(6.283f * f * q) + .6f * Mathf.Sin(6.283f * 310 * q) + Rn() * .5f) * Mathf.Exp(-q * 95); } return d; });
                // a small worm: a creaking purr
                case "pup": { float f = 0; return Make(.9f, t => { f += (170 + 90 * Mathf.Sin(t * 7) + 60 * t) / SR; float s = Mathf.Repeat(f, 1); return (Mathf.Exp(-s * 6) * Mathf.Sin(6.283f * s * 5) + Rn() * .10f) * (.6f + .4f * Mathf.Sin(6.283f * 19 * t)) * Mathf.Clamp01(t * 12) * Mathf.Clamp01((.9f - t) * 4); }); }
                case "chirp": { float f = 0; return Make(.5f, t => { float k = Mathf.Repeat(t, .16f); f += (2100 + 900 * Mathf.Sin(k * 40)) / SR; return k < .1f ? Mathf.Sin(6.283f * f) * Mathf.Sin(k * 31.4f) : 0; }); }
                // an oar or a foot in still water
                case "splash": { float a = 0, b = 0; return Make(.9f, t => { float x = Rn(); a += (x - a) * (.10f + .35f * Mathf.Exp(-t * 7)); b += (a - b) * .03f; float g = Mathf.Clamp01(t * 40) * Mathf.Exp(-t * 6), d = 0; foreach (var (at, f0) in new[] { (.10f, 700f), (.21f, 980f), (.30f, 620f), (.46f, 1150f) }) { float q = t - at; if (q > 0 && q < .07f) d += .16f * Mathf.Sin(6.283f * (f0 + q * 6000) * q) * Mathf.Exp(-q * 50); } return (a - b) * g + d; }); }
                case "drip": { float f = 0; return Make(1.6f, t => { float d = 0; foreach (var (at, g) in new[] { (0f, 1f), (.19f, .42f), (.37f, .24f), (.58f, .13f), (.85f, .06f) }) { float q = t - at; if (q > 0 && q < .09f) { f = 850 + q * 9000; d += g * Mathf.Sin(6.283f * f * q) * Mathf.Exp(-q * 48); } } return d; }); } case "sonic": return Make(2.4f, t => { ph += (900 - 260 * t) / SR; return Mathf.Sin(6.283f * ph) * Mathf.Exp(-t * 2.2f) * (.6f + .4f * Mathf.Sin(6.283f * 11 * t)); }); case "loop_vac": { float a = 0; return Make(3, t => { a += (Rn() - a) * .22f; return a * .9f + .12f * Mathf.Sin(6.283f * 230 * t) + .07f * Mathf.Sin(6.283f * 461 * t); }, true); } case "find": case "up": case "rank": return Make(1.8f, t => Bell(t, 660, .5f) + Bell(t - .12f, 990, .5f) + Bell(t - .24f, 1485, .6f)); case "no": return Make(.25f, t => Mathf.Sin(6.283f * 150 * t) * Mathf.Exp(-t * 14)); case "click": return Make(.06f, t => Mathf.Sin(6.283f * 1800 * t) * Mathf.Exp(-t * 90)); }
            return n.StartsWith("loop_") || n.StartsWith("amb_") ? Hiss(5, 60, 700, 0, 0, true) : Hiss(.5f, 300, 3500, .06f, .12f);
        }
        List<AudioClip> Get(string n) { if (c.TryGetValue(n, out var l)) return l; if (n == "loop_train") return c[n] = Get("loop_dozer"); if (n == "loop_twist") return c[n] = Get("amb_storm"); if (n == "loop_air") return c[n] = Get("loop_drone"); if (n == "metalstep") return c[n] = Get("clang"); l = c[n] = new List<AudioClip>(); for (int i = 1; i < 10; i++) { var a = Resources.Load<AudioClip>("Audio/" + n + "_" + i); if (a) l.Add(a); } if (l.Count == 0 && !n.StartsWith("music")) l.Add(Made(n)); return l; }
        public int Count(string n) => Get(n).Count; readonly Dictionary<string, int> last = new Dictionary<string, int>();
        AudioClip Pick(string n) { var l = Get(n); if (l.Count == 0) return null; int i = UnityEngine.Random.Range(0, l.Count); if (l.Count > 1 && last.TryGetValue(n, out int o) && o == i) i = (i + 1) % l.Count; last[n] = i; return l[i]; }
        void Awake()
        {
            MusicVol = PlayerPrefs.GetFloat("music", .5f); AudioSource S(bool lp) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = lp; return s; } ui = S(false); amb = S(true); amb2 = S(true); music = S(false); music2 = S(false); hand = S(true);
            for (int i = 0; i < pool.Length; i++) { pool[i] = new GameObject("snd").AddComponent<AudioSource>(); pool[i].transform.SetParent(transform); pool[i].spatialBlend = 1; pool[i].dopplerLevel = 0; pool[i].maxDistance = 160; } foreach (var k in Kinds) { var s = new GameObject("loop " + k.Item1).AddComponent<AudioSource>(); s.transform.SetParent(transform); s.loop = true; s.spatialBlend = .92f; s.minDistance = 3.5f; s.maxDistance = 90; s.dopplerLevel = 0; s.volume = 0; s.playOnAwake = false; loops[k.Item1] = new Loop { s = s }; }
        }
        public void Play(string n, float v) { ui.pitch = UnityEngine.Random.Range(.94f, 1.06f); var a = Pick(n); if (a) ui.PlayOneShot(a, v); }
        public void At(string n, Vector3 p, float v) { var s = pool[next = (next + 1) % pool.Length]; s.transform.position = p; s.clip = Pick(n); s.volume = v; s.pitch = UnityEngine.Random.Range(.92f, 1.08f); s.minDistance = n == "launch" ? 45 : n == "roar" || n == "slide" || n == "burst" || n == "rumble" ? 16 : 4; s.Play(); }
        float vacT, dripT; public void Vacuum() => vacT = .2f; float slow, gapT = 3; string mood = ""; int track; bool flip;
        readonly float[] rev = { .8f, .8f }; /// <summary>The engine climbs in each gear and drops at the change.</summary>
        static float Gears(float v) { float a = 0; foreach (float b in new[] { 4.5f, 9f, 14f, 30f }) { if (v < b) return (a == 0 ? .72f : .98f) + (v - a) / (Mathf.Min(b, 22) - a) * (a == 0 ? .85f : .5f); a = b; } return 1.6f; }
        void Want(string k, Vector3 p, Vector3 cam, float pow, float tone = 0) { var l = loops[k]; float v = pow / (1 + (p - cam).sqrMagnitude * .002f); if (v > l.want) { l.want = v; l.at = p; if (tone > 0) l.tone = tone; } }
        /// <summary>A better machine runs faster and cleaner: a tone higher with each level.</summary>
        static float Tone(Building b) => 1 + .13f * b.lv;
        void Work(World w, Building b, Vector3 p, Vector3 cam)
        {
            switch (b.kind)
            {
                case BKind.Lamp: case BKind.WormDock: case BKind.Solar: case BKind.Battery: case BKind.Silo: case BKind.Outlet: case BKind.TradePad: case BKind.Station: case BKind.Tree: case BKind.Outpost: case BKind.Charge: return;
                case BKind.Digger: Want("digger", p, cam, 1, Tone(b)); break; case BKind.Funnel: { Want("machine", p, cam, 1, .72f * Tone(b)); var h = Game.I.views.HeadAt(b.id); if (b.turn > 0 && h != Vector3.zero) { h.y = w.f.Height(h.x, h.z) + .3f; if (b.turn == 1) Want("digger", h, cam, .7f, .8f); else Want("crest", h, cam, 1, .8f); } break; } case BKind.Blower: Want("turbine", p, cam, 1, 1.25f); break; case BKind.Pump: Want("pump", p, cam, 1, Tone(b)); break; case BKind.Cable: Want("cable", p + Vector3.up * 2.4f, cam, 1, Tone(b)); break;
                case BKind.Harpoon: Want("coil", p, cam, .5f, 1.3f); break; default: Want("machine", p, cam, 1, Tone(b)); break;
            }
        }
        /// <summary>The wind sings where a sharp crest stands near.</summary>
        void Crest(World w, Vector3 cam) { if (Env.Wind < .3f || World.Below(cam.y)) return; var f = w.f; float best = 0; Vector3 at = cam; for (int i = 0; i < 12; i++) { float a = i * .5236f, d = 4 + i % 3 * 7, x = cam.x + Mathf.Cos(a) * d, z = cam.z + Mathf.Sin(a) * d; if (Mathf.Abs(x) > 150 || Mathf.Abs(z) > 150) continue; float h = f.Height(x, z), k = h * 2 - f.Height(x + 3, z + 2.2f) - f.Height(x - 3, z - 2.2f); if (k > best && f.Height(x, z) - f.Rock(x, z) > .5f) { best = k; at = new Vector3(x, h, z); } } if (best > .5f) Want("crest", at, cam, Mathf.Clamp01(best * .55f) * Env.Wind, .85f + .35f * Env.Gusts); }
        float gustT = 6, beastT = 4; /// <summary>Single sounds of the desert: a gust, a camel, a bird.</summary>
        void Desert(World w, Vector3 cam, float dt)
        {
            if (World.Below(cam.y)) return; gustT -= dt * (.4f + 1.8f * Env.Wind); if (gustT < 0) { gustT = UnityEngine.Random.Range(9f, 22f); if (Env.Wind > .35f) At("gust", cam + new Vector3(-Rules.WindX, .2f, -Rules.WindZ) * 9, .35f * Env.Wind); }
            beastT -= dt; if (beastT > 0) return; beastT = UnityEngine.Random.Range(3f, 8f); foreach (var b in w.beasts) { var p = new Vector3(b.x, w.f.Height(b.x, b.z) + .5f, b.z); float d = (p - cam).sqrMagnitude; if (b.kind == BeastKind.Camel && d < 1200 && UnityEngine.Random.value < (b.speed > 5 ? .9f : .25f)) { At("camel", p + Vector3.up, .55f); break; } if (b.kind == BeastKind.Scorpion && d < 150) { At("skitter", p, .7f); beastT = 1.1f; break; } } if (Env.DayK > .5f && Env.Storm < .1f && UnityEngine.Random.value < .2f) { var q = Game.I.views.FlockAt(UnityEngine.Random.Range(0, 6)); if ((q - cam).sqrMagnitude < 900) At("chirp", q, .3f); }
        }
        public void Tick(World w, Vector3 cam)
        {
            float dt = Time.deltaTime; vacT -= dt; slow -= dt; if (slow < 0)
            {
                slow = .2f; foreach (var l in loops.Values) l.want = 0; foreach (var b in w.list) { if (b.broken) continue; var p = new Vector3(b.CX, b.y + 1, b.CZ); if ((p - cam).sqrMagnitude > 6400) continue; if (b.kind == BKind.Belt) { if (b.moved != 0) Want("belt", p, cam, .8f, 1 + .12f * w.up[(int)Up.Belts]); } else if (b.kind == BKind.Turbine) Want("turbine", p + Vector3.up * 6, cam, .7f + Env.Storm * .5f, Tone(b)); else if (b.on) Work(w, b, p, cam); } Crest(w, cam);
                foreach (var o in w.cars) if (o.driver != 0) { string k = o.kind == VKind.Buggy ? "buggy" : "dozer"; if (o.kind == VKind.Titan || o.kind == VKind.Airship) continue; Want(k, new Vector3(o.x, o.y + 1, o.z), cam, 1); var rg = Game.I.garage.Of(o.id); float sp = Mathf.Abs(o.speed), wh = rg != null && o.kind == VKind.Buggy ? Mathf.Abs(rg.feet[2].om + rg.feet[3].om) * .23f : sp, load = rg != null ? Mathf.Abs(rg.gas) : .5f; rev[o.kind == VKind.Buggy ? 0 : 1] = o.kind == VKind.Buggy ? Gears(wh) + load * .14f : .72f + sp / Rules.VSpeed[1] * .4f + load * .16f - (rg != null ? rg.drag * 2.5e-6f : 0); } foreach (var o in w.cars) if (o.kind == VKind.Titan) { Want("dozer", new Vector3(o.x, o.y + 4, o.z), cam, 1); Want("digger", new Vector3(o.x, o.y + 3, o.z), cam, o.busy == 1 ? 1 : .3f); } foreach (var o in w.cars) if (o.kind == VKind.Airship) { Want("air", new Vector3(o.x, o.y + 1, o.z), cam, .9f); loops["air"].s.pitch = .55f; if (o.busy == 1) Want("digger", new Vector3(o.x, o.y - 6, o.z), cam, .8f); } foreach (var o in w.twists) Want("twist", new Vector3(o.x, w.f.Height(o.x, o.z) + 3, o.z), cam, 1.5f * World.Power(o)); foreach (var o in w.bots) if (o.job != BotJob.Idle) Want("drone", new Vector3(o.x, w.f.Height(o.x, o.z) + 1.5f, o.z), cam, .35f); foreach (var t in w.tracks) { t.At(t.s, out float tx, out float ty, out float tz); Want("train", new Vector3(tx, ty + 1, tz), cam, t.at < 0 ? 1 : .35f); loops["train"].s.pitch = .62f + t.v / Track.Speed * .55f; } foreach (var o in w.worms) if (o.st != WormState.Waiting && o.st != WormState.Unloading) Want("worm", new Vector3(o.x, o.y, o.z), cam, 1.2f);
            }
            for (int i = 0; i < 2; i++) { var q = loops[i == 0 ? "buggy" : "dozer"].s; q.pitch = Mathf.Lerp(q.pitch, rev[i], dt * 7); } { var q = loops["sand"]; float run = Game.I.views.Running; q.want = run > .02f && !Env.Under ? run / (1 + (Game.I.views.RunAt - cam).sqrMagnitude * .012f) : 0; q.at = Game.I.views.RunAt; }
            loops["vac"].want = vacT > 0 ? 1 : 0; loops["vac"].at = cam; for (int i = 0; i < Kinds.Length; i++) { var l = loops[Kinds[i].Item1]; l.s.volume = Mathf.MoveTowards(l.s.volume, Mathf.Clamp01(l.want) * Kinds[i].Item2, dt * 1.6f); if (Kinds[i].Item1 != "buggy" && Kinds[i].Item1 != "dozer") l.s.pitch = Mathf.Lerp(l.s.pitch, l.tone, dt * 3); if (l.want > 0) l.s.transform.position = Vector3.Lerp(l.s.transform.position, l.at, dt * 9); if (l.s.volume > .003f && !l.s.isPlaying) { l.s.clip = Pick("loop_" + Kinds[i].Item1); l.s.transform.position = l.at; l.s.time = UnityEngine.Random.value * l.s.clip.length * .8f; l.s.Play(); } else if (l.s.volume <= .003f && l.s.isPlaying) l.s.Stop(); }
            Desert(w, cam, dt); dripT -= dt; if (Env.Under && dripT < 0) { dripT = UnityEngine.Random.Range(1.2f, 5f); var q = UnityEngine.Random.insideUnitSphere * 6; q.y = 0; At("drip", cam + q, .5f); } if (!amb.clip) { amb.clip = Pick("amb_day"); amb.Play(); } string a2 = Env.Storm > .1f ? "amb_storm" : "amb_night"; float v2 = Env.Storm > .1f ? Env.Storm * .9f : (1 - Env.DayK) * .5f; if (Env.Under) v2 = 0; if (amb2.clip != Get(a2)[0]) { amb2.volume = Mathf.MoveTowards(amb2.volume, 0, dt * .5f); if (amb2.volume < .01f) { amb2.clip = Get(a2)[0]; amb2.Play(); } } else amb2.volume = Mathf.MoveTowards(amb2.volume, v2, dt * (Env.Under ? 1 : .25f)); amb.volume = Mathf.MoveTowards(amb.volume, Env.Under ? .03f : .45f * (.35f + .65f * Env.DayK), dt * (Env.Under ? .6f : .2f)); Music(dt);
        }
        /// <summary>One piece at a time with some quiet between, by hour and weather.</summary>
        void Music(float dt)
        {
            var G = Game.I; string m = !G.playing ? "music_menu" : G.world.ending == 3 ? "music_end" : Env.Storm > .5f ? "music_storm" : Env.DayK < .4f ? "music_night" : "music_day"; var on = flip ? music2 : music; var off = flip ? music : music2; if (off.isPlaying) { off.volume = Mathf.MoveTowards(off.volume, 0, dt * .15f); if (off.volume <= 0) off.Stop(); }
            if (m != mood) { bool urgent = m == "music_storm" || m == "music_end" || mood == "music_menu" || m == "music_menu" || mood == ""; mood = m; if (urgent || !on.isPlaying) { flip = !flip; gapT = 1.5f; return; } }
            if (on.isPlaying) { float end = on.clip.length - on.time; on.volume = Mathf.MoveTowards(on.volume, MusicVol * .55f * Mathf.Clamp01(end / 5), dt * .12f); gapT = G.playing && m != "music_end" ? UnityEngine.Random.Range(35f, 80f) : 4; return; }
            gapT -= dt; if (gapT > 0) return; var l = Get(m); if (l.Count == 0) { gapT = 20; return; } on.clip = l[track++ % l.Count]; on.volume = 0; on.Play();
        }
    }
}

using System; using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Real recordings from Resources/Audio (credits there). Where one is missing, a sound made in code steps in.</summary>
    public class Sfx : MonoBehaviour
    {
        const int SR = 44100; readonly Dictionary<string, List<AudioClip>> c = new Dictionary<string, List<AudioClip>>(); AudioSource ui, amb, amb2, music, music2, hand; readonly AudioSource[] pool = new AudioSource[18]; int next; readonly System.Random r = new System.Random(4);
        class Loop { public AudioSource s; public float want; public Vector3 at; } readonly Dictionary<string, Loop> loops = new Dictionary<string, Loop>(); public static float MusicVol = .5f;
        static readonly (string, float)[] Kinds = { ("belt", .35f), ("machine", .45f), ("furnace", .5f), ("digger", .5f), ("turbine", .4f), ("drone", .4f), ("buggy", .6f), ("dozer", .7f), ("worm", .8f), ("vac", .5f), ("train", .75f) };
        float Rn() => (float)r.NextDouble() * 2 - 1;
        AudioClip Make(float len, Func<float, float> f, bool loop = false) { int n = (int)(len * SR); var d = new float[n]; float pk = 0; for (int i = 0; i < n; i++) { d[i] = f(i / (float)SR); pk = Mathf.Max(pk, Mathf.Abs(d[i])); } if (loop) { int x = SR / 5; for (int i = 0; i < x; i++) { float k = i / (float)x; d[i] = d[i] * k + d[n - x + i] * (1 - k); } Array.Resize(ref d, n - x); n -= x; } for (int i = 0; i < n; i++) d[i] *= .7f / pk; var a = AudioClip.Create("s", n, 1, SR, false); a.SetData(d, 0); return a; }
        AudioClip Hiss(float len, float lo, float hi, float att, float dec, bool loop = false) { float a = 0, b = 0; return Make(len, t => { float n = Rn(); a += (n - a) * (1 - Mathf.Exp(-6.283f * hi / SR)); b += (a - b) * (1 - Mathf.Exp(-6.283f * lo / SR)); return (a - b) * (loop ? 1 : Mathf.Clamp01(t / att) * Mathf.Exp(-Mathf.Max(0, t - att) / dec)); }, loop); }
        AudioClip Made(string n)
        {
            float Bell(float t, float f, float d) => t < 0 ? 0 : Mathf.Exp(-t / d) * (Mathf.Sin(6.283f * f * t) + .4f * Mathf.Sin(6.283f * f * 2.76f * t) * Mathf.Exp(-t * 9)); float ph = 0;
            switch (n) { case "drip": { float f = 0; return Make(1.6f, t => { float d = 0; foreach (var (at, g) in new[] { (0f, 1f), (.19f, .42f), (.37f, .24f), (.58f, .13f), (.85f, .06f) }) { float q = t - at; if (q > 0 && q < .09f) { f = 850 + q * 9000; d += g * Mathf.Sin(6.283f * f * q) * Mathf.Exp(-q * 48); } } return d; }); } case "sonic": return Make(2.4f, t => { ph += (900 - 260 * t) / SR; return Mathf.Sin(6.283f * ph) * Mathf.Exp(-t * 2.2f) * (.6f + .4f * Mathf.Sin(6.283f * 11 * t)); }); case "loop_vac": { float a = 0; return Make(3, t => { a += (Rn() - a) * .22f; return a * .9f + .12f * Mathf.Sin(6.283f * 230 * t) + .07f * Mathf.Sin(6.283f * 461 * t); }, true); } case "find": case "up": case "rank": return Make(1.8f, t => Bell(t, 660, .5f) + Bell(t - .12f, 990, .5f) + Bell(t - .24f, 1485, .6f)); case "no": return Make(.25f, t => Mathf.Sin(6.283f * 150 * t) * Mathf.Exp(-t * 14)); case "click": return Make(.06f, t => Mathf.Sin(6.283f * 1800 * t) * Mathf.Exp(-t * 90)); }
            return n.StartsWith("loop_") || n.StartsWith("amb_") ? Hiss(5, 60, 700, 0, 0, true) : Hiss(.5f, 300, 3500, .06f, .12f);
        }
        List<AudioClip> Get(string n) { if (c.TryGetValue(n, out var l)) return l; if (n == "loop_train") return c[n] = Get("loop_dozer"); l = c[n] = new List<AudioClip>(); for (int i = 1; i < 10; i++) { var a = Resources.Load<AudioClip>("Audio/" + n + "_" + i); if (a) l.Add(a); } if (l.Count == 0 && !n.StartsWith("music")) l.Add(Made(n)); return l; }
        public int Count(string n) => Get(n).Count; readonly Dictionary<string, int> last = new Dictionary<string, int>();
        AudioClip Pick(string n) { var l = Get(n); if (l.Count == 0) return null; int i = UnityEngine.Random.Range(0, l.Count); if (l.Count > 1 && last.TryGetValue(n, out int o) && o == i) i = (i + 1) % l.Count; last[n] = i; return l[i]; }
        void Awake()
        {
            MusicVol = PlayerPrefs.GetFloat("music", .5f); AudioSource S(bool lp) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = lp; return s; } ui = S(false); amb = S(true); amb2 = S(true); music = S(false); music2 = S(false); hand = S(true);
            for (int i = 0; i < pool.Length; i++) { pool[i] = new GameObject("snd").AddComponent<AudioSource>(); pool[i].transform.SetParent(transform); pool[i].spatialBlend = 1; pool[i].dopplerLevel = 0; pool[i].maxDistance = 160; } foreach (var k in Kinds) { var s = new GameObject("loop " + k.Item1).AddComponent<AudioSource>(); s.transform.SetParent(transform); s.loop = true; s.spatialBlend = .92f; s.minDistance = 3.5f; s.maxDistance = 90; s.dopplerLevel = 0; s.volume = 0; s.playOnAwake = false; loops[k.Item1] = new Loop { s = s }; }
        }
        public void Play(string n, float v) { ui.pitch = UnityEngine.Random.Range(.94f, 1.06f); var a = Pick(n); if (a) ui.PlayOneShot(a, v); }
        public void At(string n, Vector3 p, float v) { var s = pool[next = (next + 1) % pool.Length]; s.transform.position = p; s.clip = Pick(n); s.volume = v; s.pitch = UnityEngine.Random.Range(.92f, 1.08f); s.minDistance = n == "launch" ? 45 : n == "roar" || n == "burst" || n == "rumble" ? 16 : 4; s.Play(); }
        float vacT, dripT; public void Vacuum() => vacT = .2f; float slow, gapT = 3; string mood = ""; int track; bool flip;
        void Want(string k, Vector3 p, Vector3 cam, float pow) { var l = loops[k]; float v = pow / (1 + (p - cam).sqrMagnitude * .002f); if (v > l.want) { l.want = v; l.at = p; } }
        public void Tick(World w, Vector3 cam)
        {
            float dt = Time.deltaTime; vacT -= dt; slow -= dt; if (slow < 0)
            {
                slow = .2f; foreach (var l in loops.Values) l.want = 0; foreach (var b in w.list) { if (b.broken) continue; var p = new Vector3(b.CX, b.y + 1, b.CZ); if ((p - cam).sqrMagnitude > 6400) continue; if (b.kind == BKind.Belt) { if (b.moved != 0) Want("belt", p, cam, .8f); } else if (b.kind == BKind.Turbine) Want("turbine", p + Vector3.up * 6, cam, .7f + Env.Storm * .5f); else if (b.kind == BKind.DronePort) { if (b.fly > 0) Want("drone", p + Vector3.up * 5, cam, .8f); } else if (b.on) Want(b.kind == BKind.Digger || b.kind == BKind.Intake ? "digger" : b.kind == BKind.Furnace ? "furnace" : "machine", p, cam, b.kind == BKind.Lamp || b.kind == BKind.WormDock ? 0 : 1); }
                foreach (var o in w.cars) if (o.driver != 0) { string k = o.kind == VKind.Buggy ? "buggy" : "dozer"; Want(k, new Vector3(o.x, o.y + 1, o.z), cam, 1); loops[k].s.pitch = .75f + Mathf.Abs(o.speed) / Rules.VSpeed[(int)o.kind] * (o.kind == VKind.Buggy ? 1.0f : .35f); } foreach (var o in w.bots) if (o.job != BotJob.Idle) Want("drone", new Vector3(o.x, w.f.Height(o.x, o.z) + 1.5f, o.z), cam, .35f); foreach (var t in w.tracks) { t.At(t.s, out float tx, out float ty, out float tz); Want("train", new Vector3(tx, ty + 1, tz), cam, t.at < 0 ? 1 : .35f); loops["train"].s.pitch = .62f + t.v / Track.Speed * .55f; } foreach (var o in w.worms) if (o.st != WormState.Waiting && o.st != WormState.Unloading) Want("worm", new Vector3(o.x, o.y, o.z), cam, 1.2f);
            }
            loops["vac"].want = vacT > 0 ? 1 : 0; loops["vac"].at = cam; for (int i = 0; i < Kinds.Length; i++) { var l = loops[Kinds[i].Item1]; l.s.volume = Mathf.MoveTowards(l.s.volume, Mathf.Clamp01(l.want) * Kinds[i].Item2, dt * 1.6f); if (l.want > 0) l.s.transform.position = Vector3.Lerp(l.s.transform.position, l.at, dt * 9); if (l.s.volume > .003f && !l.s.isPlaying) { l.s.clip = Pick("loop_" + Kinds[i].Item1); l.s.transform.position = l.at; l.s.time = UnityEngine.Random.value * l.s.clip.length * .8f; l.s.Play(); } else if (l.s.volume <= .003f && l.s.isPlaying) l.s.Stop(); }
            dripT -= dt; if (Env.Under && dripT < 0) { dripT = UnityEngine.Random.Range(1.2f, 5f); var q = UnityEngine.Random.insideUnitSphere * 6; q.y = 0; At("drip", cam + q, .5f); } if (!amb.clip) { amb.clip = Pick("amb_day"); amb.Play(); } string a2 = Env.Storm > .1f ? "amb_storm" : "amb_night"; float v2 = Env.Storm > .1f ? Env.Storm * .9f : (1 - Env.DayK) * .5f; if (Env.Under) v2 = 0; if (amb2.clip != Get(a2)[0]) { amb2.volume = Mathf.MoveTowards(amb2.volume, 0, dt * .5f); if (amb2.volume < .01f) { amb2.clip = Get(a2)[0]; amb2.Play(); } } else amb2.volume = Mathf.MoveTowards(amb2.volume, v2, dt * (Env.Under ? 1 : .25f)); amb.volume = Mathf.MoveTowards(amb.volume, Env.Under ? .03f : .45f * (.35f + .65f * Env.DayK), dt * (Env.Under ? .6f : .2f)); Music(dt);
        }
        /// <summary>One piece at a time with some quiet between, by hour and weather.</summary>
        void Music(float dt)
        {
            var G = Game.I; string m = !G.playing ? "music_menu" : G.world.ending == 3 ? "music_end" : Env.Storm > .5f || G.world.Boss != null ? "music_storm" : Env.DayK < .4f ? "music_night" : "music_day"; var on = flip ? music2 : music; var off = flip ? music : music2; if (off.isPlaying) { off.volume = Mathf.MoveTowards(off.volume, 0, dt * .15f); if (off.volume <= 0) off.Stop(); }
            if (m != mood) { bool urgent = m == "music_storm" || m == "music_end" || mood == "music_menu" || m == "music_menu" || mood == ""; mood = m; if (urgent || !on.isPlaying) { flip = !flip; gapT = 1.5f; return; } }
            if (on.isPlaying) { float end = on.clip.length - on.time; on.volume = Mathf.MoveTowards(on.volume, MusicVol * .55f * Mathf.Clamp01(end / 5), dt * .12f); gapT = G.playing && m != "music_end" ? UnityEngine.Random.Range(35f, 80f) : 4; return; }
            gapT -= dt; if (gapT > 0) return; var l = Get(m); if (l.Count == 0) { gapT = 20; return; } on.clip = l[track++ % l.Count]; on.volume = 0; on.Play();
        }
    }
}

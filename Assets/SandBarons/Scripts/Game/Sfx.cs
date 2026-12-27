using System; using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>All sounds are made in code for now.</summary>
    public class Sfx : MonoBehaviour
    {
        const int SR = 44100; readonly Dictionary<string, AudioClip[]> c = new Dictionary<string, AudioClip[]>(); AudioSource ui, wind, hum, belt; readonly AudioSource[] pool = new AudioSource[14]; int next; readonly System.Random r = new System.Random(4);
        float Rn() => (float)r.NextDouble() * 2 - 1;
        AudioClip Make(float len, Func<float, int, float> f, bool loop = false) { int n = (int)(len * SR); var d = new float[n]; float pk = 0; for (int i = 0; i < n; i++) { d[i] = f(i / (float)SR, i); pk = Mathf.Max(pk, Mathf.Abs(d[i])); } if (loop) { int x = SR / 4; for (int i = 0; i < x; i++) { float k = i / (float)x; d[i] = d[i] * k + d[n - x + i] * (1 - k); } Array.Resize(ref d, n - x); n -= x; } for (int i = 0; i < n; i++) d[i] *= .8f / pk; var a = AudioClip.Create("s", n, 1, SR, false); a.SetData(d, 0); return a; }
        /// <summary>Noise through a band: grains of sand are noise whose loudness itself crackles.</summary>
        AudioClip[] Noise(int k, float len, float lo, float hi, float att, float dec, float grain, float thump = 0)
        {
            var a = new AudioClip[k]; for (int q = 0; q < k; q++) { float l1 = 0, l2 = 0, g = 0, gt = 0, H = hi * UnityEngine.Random.Range(.85f, 1.15f); a[q] = Make(len, (t, i) => { if (i % 90 == 0) gt = (float)Math.Pow(r.NextDouble(), 3); g += (gt - g) * .05f; float n = Rn() * Mathf.Lerp(1, g * 2.2f, grain); l1 += (n - l1) * (1 - Mathf.Exp(-6.283f * H / SR)); l2 += (l1 - l2) * (1 - Mathf.Exp(-6.283f * lo / SR)); return (l1 - l2) * Mathf.Clamp01(t / att) * Mathf.Exp(-Mathf.Max(0, t - att) / dec) + thump * Mathf.Sin(6.283f * (62 * t - 40 * t * t)) * Mathf.Exp(-t * 22) * .25f; }); } return a;
        }
        void Awake()
        {
            AudioSource S() { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; return s; } ui = S(); wind = S(); hum = S(); belt = S(); for (int i = 0; i < pool.Length; i++) { pool[i] = new GameObject("snd").AddComponent<AudioSource>(); pool[i].transform.SetParent(transform); pool[i].spatialBlend = 1; pool[i].minDistance = 5; pool[i].maxDistance = 140; pool[i].rolloffMode = AudioRolloffMode.Logarithmic; }
            c["step"] = Noise(6, .32f, 250, 2600, .03f, .07f, .7f, .5f); c["spoon"] = Noise(4, .3f, 1400, 6500, .05f, .06f, .8f); c["dig"] = Noise(5, .6f, 350, 3800, .1f, .12f, .75f, .4f); c["vac"] = Noise(3, .22f, 300, 2400, .04f, .08f, .3f); c["pour"] = Noise(2, 1.5f, 500, 4500, .15f, .5f, .6f); c["burst"] = Noise(2, 3f, 60, 1500, .12f, .7f, .5f, 3f); c["rumble"] = Noise(1, 5f, 18, 90, 1.5f, 1.4f, .1f);
            float Bell(float t, float f, float d) => t < 0 ? 0 : Mathf.Exp(-t / d) * (Mathf.Sin(6.283f * f * t) + .4f * Mathf.Sin(6.283f * f * 2.76f * t) * Mathf.Exp(-t * 9)); c["cash"] = new[] { Make(.7f, (t, i) => Bell(t, 1320, .16f) + Bell(t - .07f, 1980, .22f)) }; c["find"] = new[] { Make(1.8f, (t, i) => Bell(t, 660, .5f) + Bell(t - .12f, 990, .5f) + Bell(t - .24f, 1485, .6f)) }; c["up"] = new[] { Make(1.1f, (t, i) => Bell(t, 523, .25f) + Bell(t - .1f, 784, .4f)) }; c["rank"] = new[] { Make(2.8f, (t, i) => Bell(t, 392, .7f) + Bell(t - .16f, 523, .7f) + Bell(t - .32f, 659, .8f) + Bell(t - .48f, 1046, .9f)) }; c["no"] = new[] { Make(.25f, (t, i) => Mathf.Sin(6.283f * 150 * t) * Mathf.Exp(-t * 14)) }; c["click"] = new[] { Make(.06f, (t, i) => Mathf.Sin(6.283f * 1800 * t) * Mathf.Exp(-t * 90)) };
            c["build"] = new[] { Make(.6f, (t, i) => Mathf.Sin(6.283f * (95 * t - 40 * t * t)) * Mathf.Exp(-t * 13) + .3f * Rn() * Mathf.Exp(-t * 35) + .16f * Bell(t - .05f, 610, .06f) + .1f * Bell(t - .14f, 540, .05f)) }; c["remove"] = new[] { Make(.6f, (t, i) => .5f * Rn() * Mathf.Exp(-t * 10) * (i / 700 % 2) + Mathf.Sin(6.283f * 70 * t) * Mathf.Exp(-t * 9)) };
            float ph = 0, lp = 0; c["roar"] = new[] { Make(3.6f, (t, i) => { float f = 46 + 26 * Mathf.Sin(t * 1.1f) + 8 * Mathf.PerlinNoise(t * 9, 0); ph += f / SR; float s = ph % 1 * 2 - 1 + Rn() * .5f; lp += (s - lp) * .06f; return lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 3.6f)) * (.6f + .4f * Mathf.PerlinNoise(t * 22, 3)); }) };
            float w1 = 0, w2 = 0; var wc = Make(14, (t, i) => { float n = Rn(); w1 += (n - w1) * (.02f + .03f * Mathf.PerlinNoise(t * .35f, 1)); w2 += (w1 - w2) * .004f; return (w1 - w2) * (.35f + Mathf.PerlinNoise(t * .5f, 7)); }, true); Loop(wind, wc, .22f); float h1 = 0; Loop(hum, Make(3, (t, i) => { h1 += (Rn() - h1) * .05f; return Mathf.Sin(6.283f * 50 * t) * .5f + Mathf.Sin(6.283f * 100 * t) * .35f + Mathf.Sin(6.283f * 151 * t) * .12f + h1 * 1.4f; }, true), 0); float b1 = 0; Loop(belt, Make(2, (t, i) => { b1 += (Rn() - b1) * .12f; return b1 * (.5f + .5f * Mathf.Abs(Mathf.Sin(6.283f * 3.5f * t))) + .05f * Mathf.Sin(6.283f * 210 * t); }, true), 0);
        }
        static void Loop(AudioSource s, AudioClip a, float v) { s.clip = a; s.loop = true; s.volume = v; s.Play(); }
        AudioClip Pick(string n) { var a = c[n]; return a[UnityEngine.Random.Range(0, a.Length)]; }
        public void Play(string n, float v) { ui.pitch = UnityEngine.Random.Range(.95f, 1.05f); ui.PlayOneShot(Pick(n), v); }
        public void At(string n, Vector3 p, float v) { var s = pool[next = (next + 1) % pool.Length]; s.transform.position = p; s.clip = Pick(n); s.volume = v; s.pitch = UnityEngine.Random.Range(.94f, 1.06f); s.minDistance = n == "roar" || n == "burst" ? 18 : 4; s.Play(); }
        float t; float hv, bv; public void Tick(World w, Vector3 cam)
        {
            t -= Time.deltaTime; if (t < 0) { t = .3f; hv = bv = 0; foreach (var b in w.list) { float dx = b.CX - cam.x, dz = b.CZ - cam.z, k = 1 / (1 + (dx * dx + dz * dz) * .06f); if (b.kind == BKind.Belt) { if (b.moved != 0) bv = Mathf.Max(bv, k); } else if (b.on && b.Def.power > 0) hv = Mathf.Max(hv, k); } } hum.volume = Mathf.Lerp(hum.volume, hv * .3f, Time.deltaTime * 3); belt.volume = Mathf.Lerp(belt.volume, bv * .16f, Time.deltaTime * 3);
        }
    }
}

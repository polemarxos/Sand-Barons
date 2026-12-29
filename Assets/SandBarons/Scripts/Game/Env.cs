using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>Sky, sun, haze, day and night, storms and the far dunes.</summary>
    public class Env : MonoBehaviour
    {
        public static Light sun; public static Vector3 SunDir = Vector3.up; public static float DayK = 1, Storm; public static bool Dark => DayK < .32f || Storm > .5f || Under; public static bool Under, Giant; Material sky; float probeT; Color fogNow;
        Texture2D land; int gen = 2; GameObject far; ReflectionProbe probe; static readonly Vector3 East = new Vector3(.86f, 0, .30f), Side = new Vector3(-.30f, 0, .86f) * .62f, Moon = new Vector3(-.72f, .52f, .62f).normalized;
        void Awake()
        {
            sky = new Material(Resources.Load<Shader>("Shaders/Sky")); RenderSettings.skybox = sky;
            sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowBias = .04f; sun.shadowNormalBias = .3f; sun.renderMode = LightRenderMode.ForcePixel;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            probe = new GameObject("Probe").AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; probe.size = Vector3.one * 4000; probe.resolution = 128; probe.hdr = true; probe.nearClipPlane = 20; probe.transform.position = new Vector3(0, 9, 0); probe.shadowDistance = 0; probe.cullingMask = 1 << 8; Set(.36f, 0);
        }
        /// <summary>Puts the whole light of the world at an hour of the day.</summary>
        public void Set(float day, float storm)
        {
            Storm = storm; float a = Mathf.PI * (day - Rules.SunRise) / (Rules.SunSet - Rules.SunRise); if (day < Rules.SunRise || day > Rules.SunSet) { float n = Mathf.Repeat(day - Rules.SunSet, 1) / (1 - Rules.SunSet + Rules.SunRise); a = Mathf.PI * (1 + n); }
            SunDir = (East * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a) + Side * Mathf.Max(0, Mathf.Sin(a) + .35f)).normalized; float e = SunDir.y; DayK = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.10f, .24f, e)); float low = Mathf.Clamp01(1 - Mathf.Abs(e - .03f) / .26f) * (1 - storm); bool up = e > -.015f;
            float s = up ? 1.8f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.015f, .13f, e)) : .30f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.015f, -.12f, e)); sun.transform.rotation = Quaternion.LookRotation(-(up ? SunDir : Moon)); sun.intensity = s * (1 - .82f * storm); sun.shadowStrength = up ? Mathf.Lerp(.82f, .35f, storm) : .75f;
            sun.color = up ? Color.Lerp(new Color(1, .56f, .30f), new Color(1, .90f, .77f), Mathf.InverseLerp(.02f, .42f, e)) : new Color(.55f, .68f, 1f);
            Color L(Color n, Color d) => Color.Lerp(n, d, DayK); RenderSettings.ambientSkyColor = L(new Color(.36f, .44f, .66f), new Color(.60f, .66f, .78f)) * (1 - .25f * storm); RenderSettings.ambientEquatorColor = L(new Color(.30f, .34f, .50f), Color.Lerp(new Color(.64f, .54f, .45f), new Color(.66f, .42f, .32f), low)); RenderSettings.ambientGroundColor = L(new Color(.17f, .17f, .23f), new Color(.50f, .36f, .25f));
            var clear = L(new Color(.115f, .14f, .21f), Color.Lerp(new Color(.80f, .645f, .50f), new Color(.86f, .50f, .32f), low)); fogNow = Color.Lerp(clear, L(new Color(.10f, .075f, .055f), new Color(.66f, .44f, .27f)), storm); RenderSettings.fogColor = fogNow; RenderSettings.fogDensity = Mathf.Lerp(.0021f, Giant ? .058f : .034f, storm * storm);
            sky.SetVector("_SunDir", SunDir); sky.SetColor("_FogCol", fogNow.linear); sky.SetFloat("_DayK", DayK); sky.SetFloat("_LowK", low); sky.SetFloat("_Storm", storm);
            RenderSettings.reflectionIntensity = Under ? .07f : 1; if (!Under) return;
            // under the rock: no sun, only lamps and what glows
            sun.intensity = 0; RenderSettings.ambientSkyColor = new Color(.105f, .10f, .13f); RenderSettings.ambientEquatorColor = new Color(.10f, .09f, .11f); RenderSettings.ambientGroundColor = new Color(.09f, .075f, .07f); RenderSettings.fogColor = new Color(.030f, .026f, .034f); RenderSettings.fogDensity = .030f;
        }
        /// <summary>Clouds drift by and grow and shrink; the wind comes and goes. By the clock of the world, so that all see the same sky.</summary>
        void Air(World w) { float t = w.time; float cover = Mathf.Lerp(.30f, .66f, Mathf.PerlinNoise(t / 420, w.f.Seed * .37f)); Shader.SetGlobalFloat("_Cloud", Under ? 0 : cover); Shader.SetGlobalVector("_CloudAt", new Vector4(-t * .0042f + w.f.Seed % 50, -t * .0031f, 0, 0)); Gusts = Mathf.SmoothStep(0, 1, Mathf.PerlinNoise(t * .055f, 7.3f) * 1.5f - .30f); Wind = Mathf.Lerp(.12f + .6f * Gusts, 1, Storm); Shader.SetGlobalFloat("_Wind", Under ? 0 : Wind); }
        public static float Gusts, Wind;
        public void Tick(World w, float dt) { Under = World.Below(Game.I.cam.transform.position.y); Giant = w.giant; Air(w); Set(w.Day, Mathf.MoveTowards(Storm, w.storm > 0 ? 1 : 0, dt / 7)); probeT -= dt; if (probeT < 0 && !Under) { probeT = 6; probe.RenderProbe(); } }
        public void Now(World w, float storm) { Air(w); Set(w.Day, storm); probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; probe.RenderProbe(); probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; }
        public void Build(int seed, int gen = 2)
        {
            this.gen = gen; if (!land) land = new Texture2D(256, 256, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp }; var lc = new Color[] { new Color(.82f, 1.08f, 1.62f, .8f), new Color(1.02f, 1.0f, .90f, 1), new Color(1.16f, .70f, .52f, 1), new Color(.44f, .60f, .86f, .3f) }; for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { float X = (x / 255f - .5f) * 1024, Z = (y / 255f - .5f) * 1024; var c = Color.white; if (gen > 1) for (int k = 0; k < 4; k++) c = Color.Lerp(c, lc[k], Field.Land(X, Z, k)); land.SetPixel(x, y, new Color(c.r / 2, c.g / 2, c.b / 2, c.a)); } land.Apply(); Ground.Mat.SetTexture("_Land", land); Ground.Mat.SetFloat("_Lands", gen > 1 ? 1 : 0);

            if (far) { foreach (var f in far.GetComponentsInChildren<MeshFilter>()) Destroy(f.sharedMesh); Destroy(far); } far = new GameObject("Far dunes");
            Frame(seed, 156, 420, 4, .25f); Frame(seed, 412, 2000, 22, 1.5f); probe.RenderProbe();
        }
        void Frame(int seed, float inner, float outer, float step, float sink)
        {
            int n = Mathf.CeilToInt(outer / step); var id = new Dictionary<long, int>(); var v = new List<Vector3>(); var t = new List<int>(); var c = new List<Color32>();
            int V(int x, int z) { long k = (long)(x + 5000) * 10000 + z + 5000; if (id.TryGetValue(k, out int i)) return i; float X = x * step, Z = z * step; Field.Ground(X, Z, seed, out float s, out _, gen); float e = Mathf.Max(Mathf.Abs(X), Mathf.Abs(Z)); s += Mathf.Clamp01((e - 200) / 900) * 38 * Mathf.Pow(Field.Noise(X / 330, Z / 330, seed + 9), 1.6f) + Mathf.Clamp01((e - 170) / 200) * 5 * Field.Noise(X / 70, Z / 70, seed + 8); if (e < inner + step) s -= sink; i = v.Count; id[k] = i; v.Add(new Vector3(X, s, Z)); c.Add(new Color32(0, 0, 255, 0)); return i; }
            for (int z = -n; z < n; z++) for (int x = -n; x < n; x++)
            {
                float mx = Mathf.Max(Mathf.Abs(x + .5f), Mathf.Abs(z + .5f)) * step; if (mx < inner) continue;
                int a = V(x, z), b = V(x + 1, z), d = V(x, z + 1), e = V(x + 1, z + 1); t.Add(a); t.Add(d); t.Add(b); t.Add(b); t.Add(d); t.Add(e);
            }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            var g = new GameObject("ring"); g.layer = 8; g.transform.SetParent(far.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Ground.Mat; r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    /// <summary>Draws the diggable desert in 16 m squares. Only squares that changed are rebuilt, the nearest first.</summary>
    public class Ground : MonoBehaviour
    {
        /// <summary>The floors of the lands in one texture: old sea, paved city, lava.</summary>
        static Texture2DArray Stack(string kind, bool linear) { var t = new[] { "sea", "city", "lava" }; var a = Mats.Tex(t[0] + kind); var r = new Texture2DArray(a.width, a.height, 3, a.format, true, linear) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, filterMode = FilterMode.Trilinear }; for (int i = 0; i < 3; i++) { var q = Mats.Tex(t[i] + kind); for (int m = 0; m < Mathf.Min(a.mipmapCount, q.mipmapCount); m++) Graphics.CopyTexture(q, 0, m, r, i, m); } return r; }
        static Material mat; public static Material Mat { get { if (!mat) { mat = new Material(Resources.Load<Shader>("Shaders/Sand")); Shader.SetGlobalTexture("_RunT", Texture2D.blackTexture); foreach (var p in new[] { ("_Sand", "sand"), ("_Dune", "dune"), ("_Bed", "bed") }) { mat.SetTexture(p.Item1, Mats.Tex(p.Item2 + "_diff")); mat.SetTexture(p.Item1 + "N", Mats.Tex(p.Item2 + "_nor")); } mat.SetTexture("_Floors", Stack("_diff", false)); mat.SetTexture("_FloorsN", Stack("_nor", true)); } return mat; } }
        const int C = 32, K = Field.Cells / C; Field f; readonly Mesh[] mesh = new Mesh[K * K]; readonly bool[] dirty = new bool[K * K]; readonly int[] lod = new int[K * K]; readonly byte[] dug = new byte[Field.N * Field.N];
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color32> c = new List<Color32>(); readonly List<int> t = new List<int>(); int dirtyCount;
        public void Build(Field field)
        {
            f = field; f.onTile = Mark; System.Array.Clear(dug, 0, dug.Length); f.onTile = null;
            for (int k = 0; k < K * K; k++)
            {
                if (mesh[k] == null) { mesh[k] = new Mesh { name = "sand" }; mesh[k].MarkDynamic(); var g = new GameObject("sand " + k); g.layer = 8; g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh[k]; g.AddComponent<MeshRenderer>().sharedMaterial = Mat; }
                lod[k] = 0; dirty[k] = false; Make(k, Want(k, Vector3.zero));
            }
            dirtyCount = 0; f.onTile = Mark;
        }
        void Mark(int i)
        {
            if (dug[i] < 250) dug[i] += 5; int x = i % Field.N, z = i / Field.N;
            for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) { int X = Mathf.Clamp((x + a) / C, 0, K - 1), Z = Mathf.Clamp((z + b) / C, 0, K - 1), k = Z * K + X; if (!dirty[k]) { dirty[k] = true; dirtyCount++; } }
        }
        int Want(int k, Vector3 cam) { float x = (k % K + .5f) * C * Field.Size - Field.Half - cam.x, z = (k / K + .5f) * C * Field.Size - Field.Half - cam.z, d = Mathf.Sqrt(x * x + z * z); return d < 62 ? 1 : d < 115 ? 2 : 4; }
        float slow;
        public void Tick(Vector3 cam)
        {
            slow -= Time.deltaTime; if (slow < 0) { slow = .3f; for (int k = 0; k < K * K; k++) if (Want(k, cam) != lod[k] && !dirty[k]) { dirty[k] = true; dirtyCount++; } }
            for (int b = 0; b < (Rush ? 14 : 5) && dirtyCount > 0; b++)
            {
                int best = -1; float bd = 1e9f; for (int k = 0; k < K * K; k++) if (dirty[k]) { float x = (k % K + .5f) * 16 - 160 - cam.x, z = (k / K + .5f) * 16 - 160 - cam.z, d = x * x + z * z; if (d < bd) { bd = d; best = k; } }
                if (best < 0) { dirtyCount = 0; break; } dirty[best] = false; dirtyCount--; Make(best, Want(best, cam));
            }
        }
        float Hh(int x, int z) => f.h[Mathf.Clamp(z, 0, Field.Cells) * Field.N + Mathf.Clamp(x, 0, Field.Cells)];
        /// <summary>The height to show: on steep sides the little steps that sliding leaves are evened out.</summary>
        public static bool Rush;
        float Even(int x, int z, int q)
        {
            float h = f.h[q]; if (x < 1 || z < 1 || x >= Field.Cells || z >= Field.Cells) return h; const int N = Field.N; float a = f.h[q - 1], b = f.h[q + 1], c0 = f.h[q - N], d = f.h[q + N], gx = b - a, gz = d - c0, steep = gx * gx + gz * gz; if (steep < .10f || h - f.rock[q] < .1f) return h;
            float m = (a + b + c0 + d) * .125f + (f.h[q - N - 1] + f.h[q - N + 1] + f.h[q + N - 1] + f.h[q + N + 1]) * .125f; return Mathf.Max(f.rock[q], Mathf.Lerp(h, Mathf.Clamp(m, h - .14f, h + .14f), Mathf.Clamp01((steep - .10f) * 5) * .8f));
        }
        void Make(int k, int st)
        {
            lod[k] = st; v.Clear(); n.Clear(); c.Clear(); t.Clear(); int x0 = k % K * C, z0 = k / K * C, w = C / st + 1;
            for (int j = 0; j < w; j++) for (int i = 0; i < w; i++)
            {
                int x = x0 + i * st, z = z0 + j * st, q = z * Field.N + x; float h = Even(x, z, q); v.Add(new Vector3(x * Field.Size - Field.Half, h, z * Field.Size - Field.Half));
                float gx = (Hh(x - 1, z) - Hh(x + 1, z)) * .5f + (Hh(x - 1, z - 1) - Hh(x + 1, z - 1) + Hh(x - 1, z + 1) - Hh(x + 1, z + 1)) * .25f, gz = (Hh(x, z - 1) - Hh(x, z + 1)) * .5f + (Hh(x - 1, z - 1) - Hh(x - 1, z + 1) + Hh(x + 1, z - 1) - Hh(x + 1, z + 1)) * .25f; n.Add(new Vector3(gx, 2 * Field.Size, gz).normalized);
                float round = (Hh(x - 3, z) + Hh(x + 3, z) + Hh(x, z - 3) + Hh(x, z + 3)) * .25f - h; c.Add(new Color32((byte)(255 * Mathf.Clamp01(1 - (h - f.rock[q]) / .12f)), dug[q], (byte)(255 * Mathf.Clamp(1 - round * .30f, .68f, 1)), Field.G(f.Top(q))));
            }
            for (int j = 0; j < w - 1; j++) for (int i = 0; i < w - 1; i++) { int a = j * w + i; if (Mathf.Abs(v[a].y - v[a + w + 1].y) < Mathf.Abs(v[a + 1].y - v[a + w].y)) { t.Add(a); t.Add(a + w); t.Add(a + w + 1); t.Add(a); t.Add(a + w + 1); t.Add(a + 1); } else { t.Add(a); t.Add(a + w); t.Add(a + 1); t.Add(a + 1); t.Add(a + w); t.Add(a + w + 1); } }
            // skirts hide the cracks between squares of different detail
            void Skirt(int a, int b) { int s = v.Count; foreach (int q in new[] { a, b }) { v.Add(v[q] + Vector3.down * (.25f * st)); n.Add(n[q]); c.Add(c[q]); } t.Add(a); t.Add(b); t.Add(s); t.Add(b); t.Add(s + 1); t.Add(s); t.Add(a); t.Add(s); t.Add(b); t.Add(b); t.Add(s); t.Add(s + 1); }
            for (int i = 0; i < w - 1; i++) { Skirt(i, i + 1); Skirt((w - 1) * w + i, (w - 1) * w + i + 1); Skirt(i * w, i * w + w); Skirt(i * w + w - 1, i * w + 2 * w - 1); }
            var m = mesh[k]; m.Clear(); m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
        }
    }

    [RequireComponent(typeof(Camera))]
    public class PostFx : MonoBehaviour
    {
        Material m; Camera cam; public static int quality = 2; readonly RenderTexture[] ch = new RenderTexture[6];
        void Start() { cam = GetComponent<Camera>(); cam.depthTextureMode |= DepthTextureMode.Depth; var s = Resources.Load<Shader>("Shaders/Post"); if (s && s.isSupported) m = new Material(s); else Debug.LogError("post shader unsupported"); }
        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!m) { Graphics.Blit(src, dst); return; }
            RenderTexture ao = null, sh = null; bool hi = quality > 0; m.SetMatrix("_CamToWorld", cam.cameraToWorldMatrix); m.SetFloat("_AOOn", hi ? 1 : 0); m.SetVector("_HFog", Vector4.zero); { float up = Env.SunDir.y; m.SetFloat("_Haze", Env.Under || !hi ? 0 : Env.DayK * Mathf.Clamp01(up * 2.2f) * (1 - Env.Storm)); m.SetFloat("_CloudSh", Env.Under || !hi ? 0 : .42f * Env.DayK * Mathf.Clamp01((up - .08f) * 5) * (1 - Env.Storm)); m.SetVector("_SunAt", Env.SunDir / Mathf.Max(.15f, up)); }
            if (hi) { m.SetFloat("_AORadius", 1f); m.SetFloat("_AOStrength", 1.15f); var a = RenderTexture.GetTemporary(src.width / 2, src.height / 2, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear); ao = RenderTexture.GetTemporary(src.width / 2, src.height / 2, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear); Graphics.Blit(src, a, m, 4); Graphics.Blit(a, ao, m, 5); RenderTexture.ReleaseTemporary(a); m.SetTexture("_AO", ao); }
            float on = 0; if (quality > 1 && !Env.Under) { var sp = cam.WorldToViewportPoint(cam.transform.position + Env.SunDir * 500); if (sp.z > 0) on = Mathf.Clamp01(1 - Mathf.Max(0, Mathf.Max(Mathf.Abs(sp.x - .5f), Mathf.Abs(sp.y - .5f)) - .5f) * 1.5f); if (on > .01f) { m.SetVector("_SunPos", new Vector4(sp.x, sp.y)); m.SetColor("_ShaftColor", new Color(1, .75f, .5f) * (.16f * on * Env.DayK * (1 - Env.Storm))); var s0 = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, src.format); sh = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, src.format); Graphics.Blit(src, s0, m, 6); Graphics.Blit(s0, sh, m, 7); m.SetTexture("_Shafts", sh); RenderTexture.ReleaseTemporary(s0); } }
            m.SetFloat("_ShaftsOn", on > .01f ? 1 : 0); m.SetFloat("_Threshold", 1.25f); m.SetFloat("_Knee", .4f); m.SetFloat("_Intensity", .22f); m.SetFloat("_Exposure", Env.Under ? 1.25f : Mathf.Lerp(1.6f, .80f, Env.DayK)); m.SetFloat("_Saturation", 1.0f); m.SetFloat("_Contrast", 1.06f); m.SetColor("_Tint", Color.white); m.SetFloat("_Vignette", .55f); m.SetColor("_GradeLo", new Color(.95f, .98f, 1.06f)); m.SetColor("_GradeHi", new Color(1.03f, 1f, .95f));
            int w = src.width / 2, h = src.height / 2, n = 0; var cur = RenderTexture.GetTemporary(w, h, 0, src.format); Graphics.Blit(src, cur, m, 0); ch[n++] = cur;
            while (n < 6) { w /= 2; h /= 2; if (h < 8) break; var r = RenderTexture.GetTemporary(w, h, 0, src.format); Graphics.Blit(cur, r, m, 1); ch[n++] = r; cur = r; }
            for (int i = n - 2; i >= 0; i--) { Graphics.Blit(cur, ch[i], m, 2); cur = ch[i]; } m.SetTexture("_Bloom", cur);
            var tmp = RenderTexture.GetTemporary(src.width, src.height, 0, src.format); Graphics.Blit(src, tmp, m, 3); Graphics.Blit(tmp, dst, m, 8); RenderTexture.ReleaseTemporary(tmp);
            for (int i = 0; i < n; i++) RenderTexture.ReleaseTemporary(ch[i]); if (ao) RenderTexture.ReleaseTemporary(ao); if (sh) RenderTexture.ReleaseTemporary(sh);
        }
        public static void Apply()
        {
            Shader.SetGlobalFloat("_Grains", quality == 0 ? 0 : 1); QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = quality == 0 ? 50 : quality == 1 ? 80 : 120; QualitySettings.shadowCascades = quality == 0 ? 2 : 4; QualitySettings.shadowResolution = quality == 0 ? ShadowResolution.Medium : quality == 1 ? ShadowResolution.High : ShadowResolution.VeryHigh; QualitySettings.shadowProjection = ShadowProjection.StableFit; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; QualitySettings.antiAliasing = AutoTest.Running ? 0 : quality == 0 ? 0 : quality == 1 ? 2 : 4; QualitySettings.vSyncCount = AutoTest.Running ? 0 : 1; QualitySettings.pixelLightCount = quality == 0 ? 3 : 7;
        }
    }
}

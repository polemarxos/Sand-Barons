using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>Sky, sun, haze, day and night, storms and the far dunes.</summary>
    public class Env : MonoBehaviour
    {
        public static Color Bare = Color.white; public static float BareK = 1; public static Vector3 MoonDir => Moon; public static Light sun; public static Vector3 SunDir = Vector3.up; public static float DayK = 1, Storm; public static bool Dark => DayK < .32f || Storm > .5f || Under; public static bool Under, Giant; Material sky; float probeT; Color fogNow;
        Texture2D land; int gen = 2; GameObject far; ReflectionProbe probe; static readonly Vector3 East = new Vector3(.86f, 0, .30f), Side = new Vector3(-.30f, 0, .86f) * .62f, Moon = new Vector3(-.72f, .52f, .62f).normalized;
        void Awake()
        {
            sky = new Material(Resources.Load<Shader>("Shaders/Sky")); RenderSettings.skybox = sky;
            sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowBias = .04f; sun.shadowNormalBias = .3f; sun.renderMode = LightRenderMode.ForcePixel;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            probe = new GameObject("Probe").AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; probe.size = Vector3.one * 4000; probe.resolution = 256; probe.hdr = true; probe.nearClipPlane = 20; probe.transform.position = new Vector3(0, 9, 0); probe.shadowDistance = 0; probe.cullingMask = 1 << 8; Set(.36f, 0);
        }
        /// <summary>Puts the whole light of the world at an hour of the day.</summary>
        public void Set(float day, float storm)
        {
            Storm = storm; float a = Mathf.PI * (day - Rules.SunRise) / (Rules.SunSet - Rules.SunRise); if (day < Rules.SunRise || day > Rules.SunSet) { float n = Mathf.Repeat(day - Rules.SunSet, 1) / (1 - Rules.SunSet + Rules.SunRise); a = Mathf.PI * (1 + n); }
            SunDir = (East * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a) + Side * Mathf.Max(0, Mathf.Sin(a) + .35f)).normalized; float e = SunDir.y; DayK = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.10f, .24f, e)); float low = Mathf.Clamp01(1 - Mathf.Abs(e - .03f) / .26f) * (1 - storm); bool up = e > -.015f;
            float s = up ? 1.8f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.02f, .10f, e)) * Mathf.Lerp(1, .92f, low) : .30f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.015f, -.12f, e)); sun.transform.rotation = Quaternion.LookRotation(-(up ? SunDir : Moon)); sun.intensity = s * (1 - .82f * storm); sun.shadowStrength = up ? Mathf.Lerp(.82f, .35f, storm) : .75f;
            sun.color = up ? Warm(e) : new Color(.55f, .68f, 1f);
            Bare = sun.color; BareK = s * .86f;
            Color L(Color n, Color d) => Color.Lerp(n, d, DayK); RenderSettings.ambientSkyColor = L(new Color(.40f, .44f, .535f), Color.Lerp(new Color(.60f, .66f, .78f), new Color(.60f, .55f, .74f), low)) * (1 + .30f * low); RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, L(new Color(.24f, .22f, .22f), new Color(.80f, .67f, .52f)), storm); RenderSettings.ambientEquatorColor = L(new Color(.335f, .35f, .415f), Color.Lerp(new Color(.68f, .605f, .525f), new Color(.70f, .42f, .34f), low)); RenderSettings.ambientGroundColor = L(new Color(.17f, .17f, .23f), Color.Lerp(new Color(.58f, .44f, .32f), new Color(.80f, .635f, .475f), Mathf.InverseLerp(.1f, .6f, e) * (1 - storm)));
            var clear = L(new Color(.115f, .14f, .21f), Color.Lerp(new Color(.775f, .675f, .565f), new Color(.90f, .55f, .36f), low)); fogNow = Color.Lerp(clear, L(new Color(.10f, .075f, .055f), new Color(.69f, .535f, .385f)), storm); RenderSettings.fogColor = fogNow; RenderSettings.fogDensity = Mathf.Lerp(.0021f, Giant ? .020f : .013f, storm * storm); Shader.SetGlobalFloat("_StormK", storm);
            var sd = up ? SunDir : Moon; Shader.SetGlobalVector("_SbSun", sd); Shader.SetGlobalFloat("_SbEdge", up ? Mathf.Lerp(.16f, .055f, Mathf.InverseLerp(.05f, .55f, e)) + .10f * storm : .12f); sky.SetVector("_SunDir", SunDir); sky.SetColor("_FogCol", fogNow.linear); sky.SetFloat("_DayK", DayK); sky.SetFloat("_LowK", low); sky.SetFloat("_Storm", storm);
            Mesa.Air(storm, DayK); RenderSettings.reflectionIntensity = Under ? .07f : Mathf.Lerp(.50f, 1, DayK); Shader.SetGlobalFloat("_SbNight", Under ? 0 : 1 - DayK); if (!Under) return;
            // under the rock: no sun, only lamps and what glows
            sun.intensity = 0; RenderSettings.ambientSkyColor = new Color(.105f, .10f, .13f); RenderSettings.ambientEquatorColor = new Color(.10f, .09f, .11f); RenderSettings.ambientGroundColor = new Color(.09f, .075f, .07f); RenderSettings.fogColor = new Color(.030f, .026f, .034f); RenderSettings.fogDensity = .030f;
        }
        /// <summary>Red on the horizon, then gold, then almost white.</summary>
        static Color Warm(float e) { var a = new Color(1, .43f, .17f); var b = new Color(1, .67f, .38f); var c = new Color(1, .90f, .77f); return e < .16f ? Color.Lerp(a, b, Mathf.InverseLerp(-.01f, .16f, e)) : Color.Lerp(b, c, Mathf.InverseLerp(.16f, .46f, e)); }
        /// <summary>Clouds drift by and grow and shrink; the wind comes and goes. By the clock of the world, so that all see the same sky.</summary>
        void Air(World w) { float t = w.time; float cover = Mathf.Lerp(.30f, .66f, Mathf.PerlinNoise(t / 420, w.f.Seed * .37f)); Shader.SetGlobalFloat("_Cloud", Under ? 0 : cover); Shader.SetGlobalVector("_CloudAt", new Vector4(-t * .0042f + w.f.Seed % 50, -t * .0031f, 0, 0)); Gusts = Mathf.SmoothStep(0, 1, Mathf.PerlinNoise(t * .055f, 7.3f) * 1.5f - .30f); Wind = Mathf.Lerp(.12f + .6f * Gusts, 1, Storm); Shader.SetGlobalFloat("_Wind", Under ? 0 : Wind); }
        public static float Gusts, Wind;
        public void Tick(World w, float dt) { Under = World.Below(Game.I.cam.transform.position.y); Giant = w.giant; Air(w); Set(w.Day, Mathf.MoveTowards(Storm, w.storm > 0 ? 1 : 0, dt / 7)); probeT -= dt; if (probeT < 0 && !Under) { probeT = 6; probe.RenderProbe(); } }
        public void Now(World w, float storm) { Air(w); Set(w.Day, storm); probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; probe.RenderProbe(); probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; }
        public void Build(int seed, int gen = 2)
        {
            this.gen = gen; if (!land) land = new Texture2D(256, 256, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp }; var lc = new Color[] { new Color(.82f, 1.08f, 1.62f, .8f), new Color(1.02f, 1.0f, .90f, 1), new Color(1.16f, .70f, .52f, 1), new Color(.44f, .60f, .86f, .3f) }; for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { float X = (x / 255f - .5f) * 1024, Z = (y / 255f - .5f) * 1024; var c = Color.white; if (gen > 1) for (int k = 0; k < 4; k++) c = Color.Lerp(c, lc[k], Field.Land(X, Z, k)); land.SetPixel(x, y, new Color(c.r / 2, c.g / 2, c.b / 2, c.a)); } land.Apply(); Ground.Mat.SetTexture("_Land", land); Ground.Mat.SetFloat("_Lands", gen > 1 ? 1 : 0);

            if (far) { foreach (var f in far.GetComponentsInChildren<MeshFilter>()) Destroy(f.sharedMesh); Destroy(far); } far = new GameObject("Far dunes");
            Frame(seed, 156, 420, 4, .25f); Frame(seed, 412, 2000, 22, 1.5f); Mesa.Raise(far.transform, seed); probe.RenderProbe();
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
        static Material mat; public static Material Mat { get { if (!mat) { mat = new Material(Resources.Load<Shader>("Shaders/Sand")); Shader.SetGlobalTexture("_RunT", Texture2D.blackTexture); foreach (var p in new[] { ("_Sand", "sand"), ("_Dune", "dune"), ("_Bed", "bed"), ("_Grav", "gravel") }) { mat.SetTexture(p.Item1, Mats.Tex(p.Item2 + "_diff")); mat.SetTexture(p.Item1 + "N", Mats.Tex(p.Item2 + "_nor")); } mat.SetTexture("_Floors", Stack("_diff", false)); mat.SetTexture("_FloorsN", Stack("_nor", true)); } return mat; } }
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
        int Want(int k, Vector3 cam) { float x = (k % K + .5f) * C * Field.Size - Field.Half - cam.x, z = (k / K + .5f) * C * Field.Size - Field.Half - cam.z, d = Mathf.Sqrt(x * x + z * z); bool u = PostFx.quality > 2; return d < (u ? 105 : 62) ? 1 : d < (u ? 190 : 115) ? 2 : 4; }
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
        public static bool Rush; const int E = 4, B = C + 1 + 2 * E; readonly float[] raw = new float[B * B], half = new float[B * B], soft = new float[B * B], tone = new float[B * B], line = new float[B * B];
        /// <summary>The heights to show for one square and a rim round it. Sand that slid lies in little steps, row by row; where it is steep or was dug they are evened out, or the light draws a net on every slope.</summary>
        void Even(int x0, int z0)
        {
            const int N = Field.N; for (int j = 0; j < B; j++) { int z = Mathf.Clamp(z0 + j - E, 0, Field.Cells) * N; for (int i = 0; i < B; i++) raw[j * B + i] = f.h[z + Mathf.Clamp(x0 + i - E, 0, Field.Cells)]; }
            // where people dug: the marks run in rows like the sand did, so they are spread out before they colour it
            for (int j = 0; j < B; j++) { int z = Mathf.Clamp(z0 + j - E, 0, Field.Cells) * N; for (int i = 0; i < B; i++) { float s = 0; for (int e = -E; e <= E; e++) s += dug[z + Mathf.Clamp(x0 + i - E + e, 0, Field.Cells)] * (E + 1 - Mathf.Abs(e)); line[j * B + i] = s * .04f; } }
            for (int j = E; j < B - E; j++) for (int i = E; i < B - E; i++) { float s = 0; for (int e = -E; e <= E; e++) s += line[(j + e) * B + i] * (E + 1 - Mathf.Abs(e)); tone[j * B + i] = s * .04f; }
            for (int j = 0; j < B; j++) for (int i = 0; i < B; i++) { int q = j * B + i; half[q] = i < 2 || i > B - 3 ? raw[q] : (raw[q - 2] + 4 * raw[q - 1] + 6 * raw[q] + 4 * raw[q + 1] + raw[q + 2]) * .0625f; }
            for (int j = 0; j < B; j++) for (int i = 0; i < B; i++)
            {
                int q = j * B + i; float h = raw[q]; if (j < 2 || j > B - 3) { soft[q] = h; continue; } float m = (half[q - 2 * B] + 4 * half[q - B] + 6 * half[q] + 4 * half[q + B] + half[q + 2 * B]) * .0625f; int X = Mathf.Clamp(x0 + i - E, 0, Field.Cells), Z = Mathf.Clamp(z0 + j - E, 0, Field.Cells), g = Z * N + X;
                float a = i > 0 && i < B - 1 ? raw[q + 1] - raw[q - 1] : 0, b = raw[q + B] - raw[q - B], k = Mathf.Max(Mathf.Clamp01((a * a + b * b - .03f) * 7), dug[g] / 160f), deep = h - f.rock[g]; k = Mathf.Min(k, 1) * Mathf.Clamp01((deep - .06f) * 5); soft[q] = k <= 0 ? h : Mathf.Max(f.rock[g] + .02f, h + Mathf.Clamp(m - h, -Rim(a, b), Rim(a, b)) * k);
            }
        }
        /// <summary>A steep edge runs across the squares of the ground in teeth: there it may be evened out much more.</summary>
        static float Rim(float a, float b) => Mathf.Lerp(.16f, .70f, Mathf.Clamp01((a * a + b * b - .8f) * .5f));
        void Make(int k, int st)
        {
            lod[k] = st; v.Clear(); n.Clear(); c.Clear(); t.Clear(); int x0 = k % K * C, z0 = k / K * C, w = C / st + 1; Even(x0, z0);
            for (int j = 0; j < w; j++) for (int i = 0; i < w; i++)
            {
                int x = x0 + i * st, z = z0 + j * st, q = z * Field.N + x, o = (j * st + E) * B + i * st + E; float h = soft[o]; v.Add(new Vector3(x * Field.Size - Field.Half, h, z * Field.Size - Field.Half));
                float gx = (soft[o - 1] - soft[o + 1]) * .5f + (soft[o - B - 1] - soft[o - B + 1] + soft[o + B - 1] - soft[o + B + 1]) * .25f, gz = (soft[o - B] - soft[o + B]) * .5f + (soft[o - B - 1] - soft[o + B - 1] + soft[o - B + 1] - soft[o + B + 1]) * .25f; n.Add(new Vector3(gx, 2 * Field.Size, gz).normalized);
                float round = (raw[o - 3] + raw[o + 3] + raw[o - 3 * B] + raw[o + 3 * B]) * .25f - h; c.Add(new Color32((byte)(255 * Mathf.Clamp01(1 - (raw[o] - f.rock[q]) / .12f)), (byte)Mathf.Clamp(tone[o], 0, 250), (byte)(255 * Mathf.Clamp(1 - round * .30f, .68f, 1)), Field.G(f.Top(q))));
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
        // steadying of the picture over time
        RenderTexture hist; Matrix4x4 vpWas, vpNow; int frame; bool Steady => m && quality > 0; static float Halton(int i, int b) { float f = 1, r = 0; while (i > 0) { f /= b; r += f * (i % b); i /= b; } return r; }
        void OnPreCull() { if (!cam) return; cam.ResetProjectionMatrix(); if (!Steady) return; vpNow = cam.projectionMatrix * cam.worldToCameraMatrix; frame = (frame + 1) % 8; var p = cam.projectionMatrix; cam.nonJitteredProjectionMatrix = p; p.m02 += (Halton(frame + 1, 2) - .5f) * 2 / cam.pixelWidth; p.m12 += (Halton(frame + 1, 3) - .5f) * 2 / cam.pixelHeight; cam.projectionMatrix = p; }
        void OnPostRender() { if (cam) cam.ResetProjectionMatrix(); }
        void OnDisable() { if (hist) { hist.Release(); Destroy(hist); hist = null; } }
        void OnRenderImage(RenderTexture src0, RenderTexture dst)
        {
            if (!m) { Graphics.Blit(src0, dst); return; } var src = src0; m.SetMatrix("_CamToWorld", cam.cameraToWorldMatrix);
            RenderTexture dusty = null; if (StormFx.On) { dusty = RenderTexture.GetTemporary(src0.width, src0.height, 0, src0.format); if (StormFx.Draw(cam, src0, dusty)) src = dusty; }
            if (Steady)
            {
                var was = src0; src0 = src; bool fresh = !hist || hist.width != src0.width || hist.height != src0.height; if (fresh) { OnDisable(); hist = new RenderTexture(src0.width, src0.height, 0, src0.format) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; Graphics.Blit(src0, hist); }
                src = RenderTexture.GetTemporary(src0.width, src0.height, 0, src0.format); m.SetTexture("_Hist", hist); m.SetMatrix("_TaaVP", vpWas); m.SetFloat("_TaaKeep", fresh ? 0 : 1); Graphics.Blit(src0, src, m, 11); Graphics.Blit(src, hist); vpWas = vpNow; src0 = was;
            }
            RenderTexture ao = null, sh = null; bool hi = quality > 0; int aw = quality > 2 ? 1 : 2; m.SetMatrix("_CamToWorld", cam.cameraToWorldMatrix); m.SetFloat("_AOOn", hi ? 1 : 0); m.SetVector("_HFog", Vector4.zero); { float up = Env.SunDir.y; m.SetFloat("_Haze", Env.Under || !hi ? 0 : Env.DayK * Mathf.Clamp01(up * 2.2f) * (1 - Env.Storm)); m.SetFloat("_CloudSh", Env.Under || !hi ? 0 : .42f * Env.DayK * Mathf.Clamp01((up - .08f) * 5) * (1 - Env.Storm)); m.SetVector("_SunAt", Env.SunDir / Mathf.Max(.15f, up)); }
            if (hi) { m.SetFloat("_AORadius", 1f); m.SetFloat("_AOStrength", 1.15f * (1 - .7f * Env.Storm)); var a = RenderTexture.GetTemporary(src.width / aw, src.height / aw, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear); ao = RenderTexture.GetTemporary(src.width / aw, src.height / aw, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear); Graphics.Blit(src, a, m, 4); Graphics.Blit(a, ao, m, 5); RenderTexture.ReleaseTemporary(a); m.SetTexture("_AO", ao); }
            float on = 0; if (quality > 1 && !Env.Under) { var sp = cam.WorldToViewportPoint(cam.transform.position + Env.SunDir * 500); if (sp.z > 0) on = Mathf.Clamp01(1 - Mathf.Max(0, Mathf.Max(Mathf.Abs(sp.x - .5f), Mathf.Abs(sp.y - .5f)) - .5f) * 1.5f); if (on > .01f) { m.SetVector("_SunPos", new Vector4(sp.x, sp.y)); m.SetColor("_ShaftColor", new Color(1, .75f, .5f) * (.16f * on * Env.DayK * (1 - Env.Storm))); var s0 = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, src.format); sh = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, src.format); Graphics.Blit(src, s0, m, 6); Graphics.Blit(s0, sh, m, 7); m.SetTexture("_Shafts", sh); RenderTexture.ReleaseTemporary(s0); } }
            m.SetFloat("_ShaftsOn", on > .01f ? 1 : 0); m.SetFloat("_Threshold", Mathf.Lerp(1.25f, 1.5f, Env.DayK)); m.SetFloat("_Knee", .4f); m.SetFloat("_Intensity", .22f); m.SetFloat("_Exposure", Env.Under ? 1.25f : Mathf.Lerp(1.6f, .80f, Env.DayK)); m.SetFloat("_Saturation", .95f); m.SetFloat("_GrainK", Time.time * 60 % 97); m.SetFloat("_Contrast", 1.06f); m.SetColor("_Tint", Color.white); m.SetFloat("_Vignette", .55f); m.SetColor("_GradeLo", new Color(.95f, .98f, 1.06f)); m.SetColor("_GradeHi", new Color(1.03f, 1f, .95f));
            int w = src.width / 2, h = src.height / 2, n = 0; var cur = RenderTexture.GetTemporary(w, h, 0, src.format); Graphics.Blit(src, cur, m, 0); ch[n++] = cur;
            while (n < 6) { w /= 2; h /= 2; if (h < 8) break; var r = RenderTexture.GetTemporary(w, h, 0, src.format); Graphics.Blit(cur, r, m, 1); ch[n++] = r; cur = r; }
            for (int i = n - 2; i >= 0; i--) { Graphics.Blit(cur, ch[i], m, 2); cur = ch[i]; } m.SetTexture("_Bloom", cur);
            var tmp = RenderTexture.GetTemporary(src.width, src.height, 0, src.format); Graphics.Blit(src, tmp, m, 3); if (Steady) { m.SetFloat("_Sharp", .16f); Graphics.Blit(tmp, dst, m, 12); } else Graphics.Blit(tmp, dst, m, 8); RenderTexture.ReleaseTemporary(tmp); if (src != src0 && src != dusty) RenderTexture.ReleaseTemporary(src); if (dusty) RenderTexture.ReleaseTemporary(dusty);
            for (int i = 0; i < n; i++) RenderTexture.ReleaseTemporary(ch[i]); if (ao) RenderTexture.ReleaseTemporary(ao); if (sh) RenderTexture.ReleaseTemporary(sh);
        }
        public static void Apply()
        {
            if (Game.I && Game.I.cam) Model.Reach(Game.I.cam, Env.sun, Mathf.Clamp(quality, 0, 3)); Shader.SetGlobalFloat("_Grains", quality == 0 ? 0 : 1); Shader.SetGlobalFloat("_Ultra", quality > 2 ? 1 : 0); Shader.SetGlobalFloat("_Rich", quality == 0 ? 0 : 1); Shader.SetGlobalFloat("_Fine", quality > 2 ? 1 : 0); Soft(quality > 0); QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = quality == 0 ? 50 : quality == 1 ? 80 : quality == 2 ? 120 : 210; Shader.SetGlobalFloat("_SbReach", QualitySettings.shadowDistance); QualitySettings.shadowCascades = quality == 0 ? 2 : 4; QualitySettings.shadowResolution = quality == 0 ? ShadowResolution.Medium : quality == 1 ? ShadowResolution.High : ShadowResolution.VeryHigh; QualitySettings.shadowProjection = ShadowProjection.StableFit; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; QualitySettings.antiAliasing = AutoTest.Running ? 0 : quality == 0 ? 0 : quality == 1 ? 2 : quality == 2 ? 4 : 8; QualitySettings.vSyncCount = AutoTest.Running ? 0 : 1; QualitySettings.pixelLightCount = quality == 0 ? 3 : quality == 3 ? 12 : 7;
        }
        static Shader soft; static void Soft(bool on)
        {
            if (!soft) soft = Resources.Load<Shader>("Shaders/SoftShadow"); on &= soft && soft.isSupported; if (on) GraphicsSettings.SetCustomShader(BuiltinShaderType.ScreenSpaceShadows, soft); GraphicsSettings.SetShaderMode(BuiltinShaderType.ScreenSpaceShadows, on ? BuiltinShaderMode.UseCustom : BuiltinShaderMode.UseBuiltin);
        }
    }
}

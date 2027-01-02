using System.Collections.Generic; using System.IO; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>Materials by name (as used in Tools/Art/models.py) and the loader for the .bytes models.</summary>
    public static class Mats
    {
        static readonly Dictionary<string, Material> all = new Dictionary<string, Material>();
        public static Texture2D Tex(string n) => Resources.Load<Texture2D>("Tex/" + n);
        static Color H(int h) => new Color((h >> 16) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);
        static Material M(string n, string tex, int col, float metal, float smooth, float detail = .6f, float wear = 1, float dust = .6f, float scale = .6f, float texCol = 0)
        {
            var m = new Material(Resources.Load<Material>("Mats/Machine")) { name = n };
            m.SetTexture("_Tex", Tex(tex + "_diff")); m.SetTexture("_Nor", Tex(tex + "_nor")); m.SetTexture("_Rgh", Tex(tex + "_rough"));
            m.SetColor("_Color", H(col)); m.SetFloat("_Metal", metal); m.SetFloat("_Smooth", smooth); m.SetFloat("_Detail", detail); m.SetFloat("_Wear", wear); m.SetFloat("_Dust", dust); m.SetFloat("_Scale", scale); m.SetFloat("_TexCol", texCol); m.SetFloat("_Mean", Mean(tex)); all[n] = m; return m;
        }
        static float Mean(string t) => t == "metal" ? 0.049f : t == "rust" ? 0.280f : t == "concrete" ? 0.227f : t == "sand" ? 0.096f : t == "stone" ? 0.072f : t == "rock" ? 0.155f : t == "enamel" ? .053f : t == "linen" ? .437f : t == "hessian" ? .195f : t == "denim" ? .181f : t == "fleece" ? .657f : t == "leather" ? .039f : t == "bark" ? .293f : t == "planks" ? .127f : t == "tank" ? .52f : t == "tyre" ? .086f : t == "tread" ? .032f : t == "gravel" ? .176f : t == "cliff" ? .113f : .3f;
        /// <summary>What years do to a thing: metres between the seams of its plates, folds, light in the fibres, grease and runs, brushed metal, how deep the texture is.</summary>
        static void Life(string names, float seam = 0, float fold = 0, float fuzz = 0, float oil = 0, float brush = 0, float bump = -1) { foreach (var n in names.Split(' ')) { var m = all[n]; m.SetFloat("_Seam", seam); m.SetFloat("_Fold", fold); m.SetFloat("_Fuzz", fuzz); m.SetFloat("_Oil", oil); m.SetFloat("_Brush", brush); if (bump >= 0) m.SetFloat("_Bump", bump); } }
        static void Glow(string n, int col, float power) { var m = M(n, "metal", col, 0, .6f, .1f, 0, .1f); var c = H(col).linear; m.SetColor("_Emit", new Color(c.r, c.g, c.b, power)); }
        static void Glass(string n, Color c, Color emit) { var m = new Material(Resources.Load<Shader>("Shaders/Glass")) { name = n }; m.SetColor("_Color", c); m.SetColor("_Emit", emit); all[n] = m; }
        static void Stone(string n, int col, int deep, float glow, float size, float smooth = .93f) { var m = new Material(Resources.Load<Shader>("Shaders/Crystal")) { name = n }; m.SetColor("_Color", H(col)); m.SetColor("_Deep", H(deep)); m.SetFloat("_Glow", glow); m.SetFloat("_Size", size); m.SetFloat("_Smooth", smooth); all[n] = m; }
        static void Leaf(string n, int col, int dry, float sway, float thru) { var m = new Material(Resources.Load<Material>("Mats/Leaf")) { name = n }; m.SetColor("_Color", H(col)); m.SetColor("_Dry", H(dry)); m.SetFloat("_Sway", sway); m.SetFloat("_Thru", thru); all[n] = m; }
        static void Init()
        {
            M("paint", "enamel", 0xCC7F20, .1f, .55f, .6f, 1, .6f, .7f, 0); M("steel", "metal", 0x9A9C9E, .9f, .5f, .5f, .4f, .5f); M("dark", "enamel", 0x35383C, .5f, .45f, .6f, 1, .6f, .7f, 0); M("grey", "enamel", 0x7B8186, .3f, .5f, .6f, 1, .6f, .7f, 0); M("white", "enamel", 0xC8C1B2, .05f, .5f, .5f, .8f, .6f, .7f, 0);
            M("rail", "metal", 0x6E6A66, .55f, .34f, .7f, .15f, .35f); M("rubber", "tyre", 0x2A2826, 0, .25f, .5f, 0, .5f, 1.6f, 0); M("band", "tyre", 0x2B2A29, 0, .30f, .9f, 0, .04f, 1.5f, 0).SetFloat("_Scroll", .25f / Rules.BeltStep); M("rust", "rust", 0x8A7A70, .35f, .35f, 0, .4f, .5f, .6f, 1); M("concrete", "concrete", 0xA89C8A, 0, .2f, .9f, 0, .7f, .4f); M("copper", "metal", 0xC0703F, .95f, .65f, .4f, 0, .3f);
            M("red", "enamel", 0xB0261A, .1f, .6f, .6f, 1, .6f, .7f, 0); M("green", "enamel", 0x55613A, .1f, .35f, .6f, 1, .6f, .7f, 0); M("sand", "sand", 0xB88A5E, 0, .1f, .8f, 0, 0, .8f); M("redsand", "sand", 0x9C3516, 0, .1f, .8f, 0, 0, .8f); M("blacksand", "sand", 0x37333A, 0, .3f, .8f, 0, 0, .8f); M("basalt", "stone", 0x3A3A40, 0, .3f, .9f, 0, .35f, .6f, .3f); M("gold", "metal", 0xE0AA3C, .95f, .75f, .3f, 0, .3f); M("stone", "stone", 0x9A846A, 0, .15f, 0, 0, .8f, .35f, 1); M("cloth", "linen", 0xD2C5AC, 0, .1f, .35f, 0, .35f, 3.2f, 0); M("glove", "leather", 0x9C7548, 0, .18f, .5f, 0, .1f, 2.6f, 0); M("canvas", "hessian", 0xE2D3B4, 0, .08f, .45f, 0, .22f, 2.4f, 0); M("stripe", "linen", 0x8E3A22, 0, .08f, .45f, 0, .25f, 2.4f, 0); M("rug", "hessian", 0x7A2230, 0, .05f, .7f, 0, .12f, 2.6f, 0); M("rug2", "hessian", 0xD9A24A, 0, .05f, .7f, 0, .12f, 2.6f, 0); M("wood", "planks", 0x85572F, 0, .35f, .5f, 0, .1f, .9f, 0);
            M("solar", "metal", 0x0B1A40, .4f, .92f, .1f, 0, .25f); M("screen", "metal", 0x123039, 0, .9f, 0, 0, .1f); all["screen"].SetColor("_Emit", new Color(.03f, .22f, .25f, 1)); M("visor", "metal", 0xD58C26, 1, .97f, 0, 0, 0); M("glass", "metal", 0x1D2F35, .1f, .95f, 0, 0, .2f);
            Glow("glow", 0xFF9320, 1.7f); Glow("lamp", 0xFFEBC0, 1.9f); Glow("heat", 0xFF5A14, 4f); Glow("relicglow", 0x4CFFCC, 4f); Glow("sign", 0xFFA83A, .75f); Glow("green2", 0x5CE066, 1.4f); Glow("floodlamp", 0xFFF0D2, 1.7f); Glow("cleanglow", 0x8FDCFF, 1.1f); M("mirror", "metal", 0xF2F6F8, 1, .99f, .05f, 0, .08f); M("copperold", "metal", 0x5B9B86, .5f, .4f, .9f, .4f, .5f); M("glassdark", "metal", 0x15191C, .1f, .95f, .2f, 0, .3f); M("cuff", "enamel", 0xE08A1E, .1f, .5f, .5f, .5f, .3f, .7f, 0); M("wrap", "linen", 0xC8811F, 0, .08f, .4f, 0, .25f, 3.6f, 0); M("paper", "linen", 0x9C7A4C, 0, .05f, .3f, 0, .2f, 3f, 0); M("face", "sand", 0x8A5A3C, 0, .35f, .3f, 0, .1f, 1f); M("pants", "denim", 0x4A3A2B, 0, .08f, .4f, 0, .3f, 1.6f, 0); M("fox", "fleece", 0x9C7850, 0, .12f, .5f, 0, .2f, 5f, 0); M("foxw", "fleece", 0xB0A28C, 0, .12f, .4f, 0, .2f, 5f, 0); M("nail", "sand", 0xC59A7C, 0, .55f, .1f, 0, .05f, 1f); M("sign2", "enamel", 0xD9A021, 0, .5f, .5f, .8f, .3f, .7f, 0); M("hide", "leather", 0x7D6243, 0, .12f, .5f, 0, .3f, 1.8f, 0); M("ground", "hessian", 0x9C8260, 0, .06f, .9f, 0, .55f, 1.6f, 0); M("plaster", "stone", 0xCDBB9A, 0, .1f, .35f, 0, .5f, .8f, 1); M("tomb", "stone", 0xB2956A, 0, .16f, .8f, 0, .5f, .55f, 1); M("pyr", "stone", 0xE0BE86, 0, .14f, .8f, 0, .45f, .40f, 1); M("tombfloor", "stone", 0x8A7252, 0, .20f, .9f, 0, .5f, .45f, 1); M("leather", "leather", 0x7A4C28, 0, .3f, .6f, 0, .25f, 2.2f, 0); M("camel", "fleece", 0x8C6C4A, 0, .10f, .9f, 0, .2f, 2.2f, 0); M("lips", "sand", 0x7A4234, 0, .45f, .1f, 0, .05f, 1f); M("eyew", "metal", 0xD8D0C2, 0, .8f, 0, 0, .05f); M("eyei", "metal", 0x2E1A0C, 0, .9f, 0, 0, 0); M("beard", "fleece", 0xC2BBAE, 0, .12f, .8f, 0, .1f, 9f, 0); M("hair", "fleece", 0x17110D, 0, .3f, .8f, 0, .05f, 9f, 0); M("stubble", "fleece", 0x2A1C14, 0, .2f, .8f, 0, .05f, 9f, 0); M("keffiyeh", "linen", 0xD6CDBE, 0, .08f, .5f, 0, .2f, 4f, 0); M("straw", "hessian", 0xB08A48, 0, .15f, .8f, 0, .15f, 4f, 0); M("chitin", "metal", 0x2E1B0E, .1f, .82f, .3f, .3f, .15f);
            Glow("crystal", 0x4FB4DD, .22f); all["crystal"].SetFloat("_Smooth", .95f); Glow("glassitem", 0xA8E0D8, .12f); all["glassitem"].SetFloat("_Smooth", .95f);
            Glow("gem", 0x9A4CE8, .55f); all["gem"].SetFloat("_Smooth", .96f); M("egg", "stone", 0x8A7048, .1f, .75f, .8f, 0, .1f, 1.6f, .5f); Glow("eggspot", 0xE09A30, .9f); M("bone", "concrete", 0x9C8E74, 0, .4f, .5f, 0, .15f, .9f); Glow("shroom", 0x30C8AE, .7f); M("pearl", "metal", 0xF4E6DC, .35f, .93f, .05f, 0, 0); all["pearl"].SetColor("_Emit", new Color(.9f, .72f, .78f, .22f)); Glow("fishy", 0x35D8E8, 1.5f); M("hole", "metal", 0x050403, 0, 0, 0, 0, 0); M("rope", "hessian", 0xA88A5C, 0, .06f, .55f, 0, .25f, 7f, 0); Glow("skylight", 0xCFE2FF, 2.6f); M("blue", "metal", 0x1B4FB0, .3f, .65f, .3f, .2f, .1f); { var cv = new Material(Resources.Load<Shader>("Shaders/Cave")) { name = "cave" }; foreach (var q in new[] { ("_Tex", "rock"), ("_Cliff", "cliff"), ("_Sand", "sand") }) { cv.SetTexture(q.Item1, Tex(q.Item2 + "_diff")); cv.SetTexture(q.Item1 == "_Tex" ? "_Nor" : q.Item1 + "N", Tex(q.Item2 + "_nor")); } all["cave"] = cv; var fr = new Material(Resources.Load<Shader>("Shaders/Fresco")) { name = "fresco" }; fr.SetTexture("_Tex", Tex("frieze_diff")); fr.SetTexture("_Stone", Tex("stone_diff")); all["fresco"] = fr; }
            M("shipwall", "enamel", 0xB9AF98, .1f, .34f, .7f, 1.4f, .5f, .5f, 0); M("shiplow", "enamel", 0x48573C, .1f, .34f, .7f, 1.4f, .5f, .5f, 0); M("shipfloor", "planks", 0x7E5A38, 0, .22f, .8f, 0, .5f, .7f, 1); M("rock", "rock", 0xC6BCAE, 0, .25f, 0, 0, .8f, .5f, 1).SetFloat("_Bump", 1.2f);
            M("water", "metal", 0x1E6E78, 0, .97f, .1f, 0, 0); all["water"].SetColor("_Emit", new Color(.03f, .20f, .22f, .5f)); Leaf("leaf", 0x5A6A38, 0x8C8250, 1, 1); Leaf("leafstem", 0x7C8040, 0x9A8650, 1, .3f); M("boulder", "stone", 0x8E7A62, 0, .12f, .5f, 0, .5f, .5f, 1); M("drywood", "bark", 0x8C7A66, 0, .1f, .6f, 0, .1f, 1.6f, 0); Leaf("drygrass", 0xA08C5E, 0xC2AC78, 1, .7f); M("trunk", "bark", 0x6E5842, 0, .15f, .9f, 0, .3f, .8f, 0); M("date", "metal", 0x6A3316, 0, .55f, .4f, 0, .1f); M("soil", "sand", 0x3E2C1C, 0, .1f, .8f, 0, .15f, 1.5f); Glow("flower", 0xB8607C, .02f); Glow("eye", 0x60DCFF, 2.4f); M("skin", "sand", 0xCDB08A, 0, .4f, .4f, 0, .1f, 1.2f);
            Stone("crystal", 0x9CCAD8, 0x1B3A4A, .02f, .8f); Stone("gem", 0xA455F0, 0x2A0A50, .22f, 3f, .95f); Stone("fulgur", 0x5F6F64, 0x12161A, 0, 2f, .90f);
            foreach (var (gn, gk) in new[] { ("stone", 4f), ("boulder", 3.2f), ("tomb", 1.5f), ("plaster", 3.4f), ("pyr", 1.7f), ("tombfloor", 1.6f) }) all[gn].SetFloat("_Gain", gk);
            all["sand"].SetFloat("_Grain", 1); all["redsand"].SetFloat("_Grain", 1); all["blacksand"].SetFloat("_Grain", 1);
            Life("paint white grey dark red green cuff", .92f, 0, 0, .85f, 0, .5f); Life("shipwall shiplow", 1.1f, 0, 0, .9f, 0, .7f); Life("shipfloor", 0, 0, 0, 1.2f, 0, 1.4f); Life("tomb tombfloor pyr", 0, 0, 0, .5f, 0, 1.6f); Life("steel copper", 0, 0, 0, .7f, 1, .5f); Life("gold", 0, 0, 0, .25f, .6f, .4f); Life("rail rust copperold", 0, 0, 0, .7f, .5f); Life("concrete", 0, 0, 0, .9f); Life("rubber", 0, 0, 0, .5f, 0, .9f);
            foreach (var sk in new[] { "face", "nail", "lips" }) if (all.ContainsKey(sk)) all[sk].SetFloat("_Skin", sk == "nail" ? .4f : 1); Life("cloth wrap stripe keffiyeh", 0, 1, .9f, .35f, 0, .8f); Life("ground", 0, .35f, .8f, .6f, 0, .9f); Life("canvas", 0, .8f, .6f, .5f, 0, .9f); Life("rug rug2", 0, .15f, 1.2f, .3f, 0, 1.2f); Life("pants", 0, 1, .5f, .4f, 0, 1); Life("leather glove hide", 0, .35f, .15f, .6f, 0, .9f); Life("camel", 0, .25f, 1.5f, .35f, 0, 1.6f); Life("fox foxw", 0, .15f, 1.6f, .1f, 0, 1.5f); Life("beard hair stubble", 0, 0, .6f, 0, 0, 1.6f); Life("wood trunk", 0, 0, 0, .4f, 0, 1.3f); Life("face skin", 0, 0, .25f, .1f, 0, .5f);
            Shader.SetGlobalTexture("_Flake", Tex("flake_diff")); Shader.SetGlobalTexture("_FlakeN", Tex("flake_nor"));
            Glass("tubeglass", new Color(.6f, .9f, .95f, .12f), new Color(.1f, .5f, .6f, .25f));
        }
        public static Material Get(string n) { if (all.Count == 0) Init(); return all.TryGetValue(n, out var m) ? m : all["grey"]; }
        static Material ghostOk, ghostNo; public static Material Ghost(bool ok) { if (!ghostOk) { var s = Resources.Load<Shader>("Shaders/Ghost"); ghostOk = new Material(s); ghostOk.SetColor("_Color", new Color(.35f, 1f, .6f, .34f)); ghostNo = new Material(s); ghostNo.SetColor("_Color", new Color(1f, .25f, .15f, .5f)); } return ok ? ghostOk : ghostNo; }
    }

    public class Model : MonoBehaviour
    {
        /// <summary>Paints every piece made of one material in another colour (suits).</summary>
        static readonly Dictionary<string, Material> dyed = new Dictionary<string, Material>();
        public void Dye(string mat, Color c) { string k = mat + c; if (!dyed.TryGetValue(k, out var m) || !m) { dyed[k] = m = new Material(Mats.Get(mat)); m.SetColor("_Color", c); } foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) if (r.name == mat) r.sharedMaterial = m; }
        public readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>();
        public string kind; public Transform P(string n) => parts.TryGetValue(n, out var t) ? t : null;
        class PartData { public string name; public Vector3 pivot; public List<(string mat, Mesh mesh)> m = new List<(string, Mesh)>(); }
        static readonly Dictionary<string, List<PartData>> cache = new Dictionary<string, List<PartData>>();

        static List<PartData> Load(string n)
        {
            if (cache.TryGetValue(n, out var l)) return l; l = cache[n] = new List<PartData>(); var ta = Resources.Load<TextAsset>("Models/" + n); if (!ta) { Debug.LogError("model missing: " + n); return l; }
            using var r = new BinaryReader(new MemoryStream(ta.bytes)); r.ReadBytes(4); int k = r.ReadUInt16(); string S() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
            for (int i = 0; i < k; i++)
            {
                var p = new PartData { name = S(), pivot = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) }; int ms = r.ReadByte(); l.Add(p);
                for (int j = 0; j < ms; j++)
                {
                    string mat = S(); int nv = (int)r.ReadUInt32(), ni = (int)r.ReadUInt32(); var v = new Vector3[nv]; var nn = new Vector3[nv]; var c = new Color32[nv]; var ix = new int[ni];
                    for (int q = 0; q < nv; q++) { v[q] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); nn[q] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); byte ao = r.ReadByte(), ed = r.ReadByte(); c[q] = new Color32(ao, ed, 0, 255); }
                    for (int q = 0; q < ni; q++) ix[q] = (int)r.ReadUInt32(); var m = new Mesh { name = n + "_" + p.name + "_" + mat, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.vertices = v; m.normals = nn; m.colors32 = c; m.triangles = ix; m.RecalculateBounds(); if (n == "belt") m.bounds = new Bounds(new Vector3(0, .3f, 0), new Vector3(1.5f, 1.8f, 1.5f));   // it is bent in the shader
                    p.m.Add((mat, m));
                }
            }
            return l;
        }
        public static IEnumerable<(string, Vector3, List<(string mat, Mesh mesh)>)> Parts(string n) { foreach (var p in Load(n)) yield return (p.name, p.pivot, p.m); }
        public static Mesh MeshOf(string model, string mat) { foreach (var p in Load(model)) foreach (var m in p.m) if (m.mat == mat) return m.mesh; return null; }

        /// <summary>Bolts, pipes and handles are not drawn where nobody can see them. What shines is always drawn.</summary>
        public const int Small = 28, Middle = 27; static readonly HashSet<string> shines = new HashSet<string> { "glow", "lamp", "floodlamp", "heat", "sign", "green2", "relicglow", "cleanglow", "eye", "red" };
        static int Far(string mat, Mesh m) { if (shines.Contains(mat)) return 0; float s = m.bounds.size.magnitude; return s < .55f ? Small : s < 1.5f ? Middle : 0; }
        public static void Reach(Camera cam, Light sun, int quality) { var d = new float[32]; d[Small] = new[] { 38f, 55, 75, 130 }[quality]; d[Middle] = new[] { 95f, 130, 180, 300 }[quality]; cam.layerCullDistances = d; cam.layerCullSpherical = true; if (!sun) return; var s = new float[32]; s[Small] = new[] { 14f, 20, 26, 45 }[quality]; s[Middle] = new[] { 30f, 45, 60, 100 }[quality]; sun.layerShadowCullDistances = s; }
        public static Model Make(string n, Transform parent = null, Material over = null, bool shadows = true, int layer = 0)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false); go.layer = layer; var mo = go.AddComponent<Model>(); mo.kind = n;
            foreach (var p in Load(n))
            {
                var t = new GameObject(p.name).transform; t.SetParent(go.transform, false); t.localPosition = p.pivot; mo.parts[p.name] = t; t.gameObject.layer = layer;
                foreach (var m in p.m)
                {
                    var g = new GameObject(m.mat); g.layer = layer != 0 ? layer : p.name == "fine1" ? Small : p.name == "fine2" ? Middle : Far(m.mat, m.mesh); g.transform.SetParent(t, false); g.AddComponent<MeshFilter>().sharedMesh = m.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = over ? over : Mats.Get(m.mat);
                    r.shadowCastingMode = shadows && !over && m.mat != "tubeglass" ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off;
                }
            }
            if (n == "buggy") Views.Legs(mo); if (!over && n == "camel") Coat.On(mo, "camel hide", .024f, 22); else if (!over && n == "fox") Coat.On(mo, "fox foxw", .011f, 11); return mo;
        }
    }
}

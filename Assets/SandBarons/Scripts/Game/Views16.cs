using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>New in 0.22: the tent grows with the licences, a bed for everybody, a curtain at the door, the little desert on the map table, a trunk of clothes with a real mirror.</summary>
    public partial class Views
    {
        static float TX => World.TX; static float TZ => World.TZ;
        /// <summary>Where the head end of bed i stands: two lie one over the other, the next two beside them.</summary>
        static Vector3 BedPos(int i) => new Vector3(-(TX - .9f), 0, -(TZ - 1.4f) + (i / 2) * 2.12f); static float BedHigh(int i, int all) => i % 2 == 1 ? 1.22f : i + 1 < all ? .38f : .42f;
        public static Vector3 BedAt => BedPos(0) + Vector3.up * .5f; public static Vector3 ChestAt => new Vector3(TX - .65f, .6f, -(TZ - 1.9f)); public static Vector3 NestAt => new Vector3(TX - .85f, .30f, TZ - 1.25f); public static Vector3 MapAt => new Vector3(1.55f, .85f, -(TZ - .78f)); public static Vector3 WardAt => new Vector3(TX - .55f, .45f, -.01f); public static Vector3 DoorAt => new Vector3(0, 1.1f, TZ);
        /// <summary>Nothing of the base stands between him and the curtain.</summary>
        public bool DoorFree(Vector3 o, Vector3 d) => w.At(Mathf.FloorToInt(o.x + d.x * 1.5f), Mathf.FloorToInt(o.z + d.z * 1.5f)) == null;
        int tentIs = -1, bedsAre = -1; readonly List<Model> beds = new List<Model>(); Model chestM, mapM, wardM; readonly List<GameObject> tentThings = new List<GameObject>();
        public int BedOf(int id) { int n = 0; foreach (int k in w.players.Keys) if (k < id) n++; return n; } public int Beds => Mathf.Clamp(w.players.Count, 1, 4);
        /// <summary>The bed somebody looks at, or -1.</summary>
        public int BedLook(Vector3 o, Vector3 d) { if (!tentAt) return -1; int n = -1; float best = 20; for (int i = 0; i < Beds; i++) { var v = tentAt.TransformPoint(BedPos(i) + Vector3.up * (BedHigh(i, Beds) + .1f)) - o; float a = Vector3.Angle(v, d); if (v.magnitude < 3.2f && a < best) { best = a; n = i; } } return n; }
        public string BedName(int i) { foreach (var p in w.players.Values) if (BedOf(p.id) == i) return p.id == Game.I.myId ? L.T("Your bed", "Το κρεβάτι σου") : L.T("Bed of ", "Κρεβάτι: ") + p.name; return L.T("Bed", "Κρεβάτι"); }
        /// <summary>Lying on the side, the pack to the wall.</summary>
        public bool BedPose(int id, out Vector3 at, out Quaternion rot) { at = Vector3.zero; rot = Quaternion.identity; if (!tentAt) return false; int i = BedOf(id) % 4; at = tentAt.TransformPoint(BedPos(i) + new Vector3(-.02f, BedHigh(i, Beds) + .20f, .86f)); rot = tentAt.rotation * Quaternion.LookRotation(Vector3.right, Vector3.back); return true; }

        Model Inside(string model, Vector3 at, float yaw) { var m = Model.Make(model, tentAt); m.transform.localPosition = new Vector3(at.x, 0, at.z); m.transform.localRotation = Quaternion.Euler(0, yaw, 0); m.gameObject.name = "city"; scenery.Add(m.gameObject); tentThings.Add(m.gameObject); return m; }
        void KillTent() { foreach (var g in tentThings) { scenery.Remove(g); if (g) Destroy(g); } tentThings.Clear(); beds.Clear(); if (tentAt) { scenery.Remove(tentAt.gameObject); Destroy(tentAt.gameObject); } tentAt = null; shelfAt = null; table = null; nest = null; radio = null; decoSeen = -1; foreach (var l in decoL) if (l) Destroy(l.gameObject); decoL.Clear(); decoM.Clear(); men.Clear(); menVer = -1; bedsAre = -1; relief = null; pins.Clear(); Solids.Forget(); }
        void End16() { KillTent(); tentIs = -1; InGlass = false; MirrorEye.Go = null; }
        /// <summary>What belongs in the tent besides the game table, the shelf and the nest.</summary>
        void Stuff() { chestM = Inside("tentchest", ChestAt, 0); mapM = Inside("maptable", MapAt, 0); wardM = Inside("wardrobe", new Vector3(TX - .55f, 0, .30f), -90); MakeRelief(); MakeMirror(); tiedL = tentAt.GetComponent<Model>().P("tiedL"); tiedR = tentAt.GetComponent<Model>().P("tiedR"); shutL = tentAt.GetComponent<Model>().P("shutL"); shutR = tentAt.GetComponent<Model>().P("shutR"); drawn = w.curtain ? 1 : 0; foreach (var q in new[] { tiedL, tiedR }) q.gameObject.SetActive(!w.curtain); foreach (var q in new[] { shutL, shutR }) q.gameObject.SetActive(w.curtain); Curtain(0); }
        void Tick16(Vector3 cam, float dt)
        {
            if (tentIs >= 0 && tentIs != w.tentSize) { KillTent(); Tent(); } if (!tentAt) { MirrorEye.Go = null; return; } Curtain(dt); bool close = (tentAt.position - cam).sqrMagnitude < 196;
            int n = Beds; if (n != bedsAre) { bedsAre = n; foreach (var m in beds) if (m) { scenery.Remove(m.gameObject); tentThings.Remove(m.gameObject); Destroy(m.gameObject); } beds.Clear(); for (int i = 0; i < n; i += 2) beds.Add(Inside(i + 1 < n ? "tentbunk" : "tentbed", BedPos(i), 0)); blanketT = 0; Solids.Forget(); }
            if (!close) { MirrorEye.Go = null; return; } blanketT -= dt; if (blanketT <= 0) { blanketT = 1; Blankets(); } Relief(dt); Mirror(cam);
        }
        float blanketT; MaterialPropertyBlock blanketB;
        /// <summary>Everybody's blanket has the colour of his scarf.</summary>
        void Blankets() { if (blanketB == null) blanketB = new MaterialPropertyBlock(); for (int i = 0; i < Beds; i++) { Player p = null; foreach (var q in w.players.Values) if (BedOf(q.id) == i) p = q; if (p == null || i / 2 >= beds.Count || !beds[i / 2]) continue; var part = beds[i / 2].P(i % 2 == 1 ? "up" : "body"); if (!part) continue; foreach (var r in part.GetComponentsInChildren<MeshRenderer>()) if (r.name == "stripe") { var c = Looks.Trim[Looks.T(p.look)]; blanketB.SetColor("_Color", c * .85f); r.SetPropertyBlock(blanketB); } } }

        // ---------------- the curtain of the door
        Transform tiedL, tiedR, shutL, shutR; float drawn; public float Drawn => drawn;
        void Curtain(float dt)
        {
            if (!shutL) return; bool by = false; if (w.curtain) foreach (var p in w.players.Values) { World.TentLocal(p.x, p.z, out float a, out float b); if (Mathf.Abs(a) < 1.5f && Mathf.Abs(b - TZ) < 1.05f) by = true; } drawn = Mathf.MoveTowards(drawn, w.curtain ? by ? .42f : 1 : 0, dt * 1.5f); bool on = drawn > .02f; if (tiedL.gameObject.activeSelf == on) { tiedL.gameObject.SetActive(!on); tiedR.gameObject.SetActive(!on); shutL.gameObject.SetActive(on); shutR.gameObject.SetActive(on); } if (!on) return;
            float k = Mathf.SmoothStep(0, 1, drawn), blow = Env.Storm * .035f; for (int i = 0; i < 2; i++) { var t = i == 0 ? shutL : shutR; t.localScale = new Vector3(Mathf.Lerp(.20f, 1, k), 1, Mathf.Lerp(1.6f, 1, k)); t.localRotation = Quaternion.Euler((Mathf.PerlinNoise(Time.time * 1.7f, i * 9.1f) - .5f) * blow * 120, 0, 0); }
        }

        // ---------------- the little desert
        const int RN = 81, RT = 320; GameObject relief; Mesh reliefM; static Material reliefMat; Texture2D reliefT; Color32[] reliefC; Vector3[] reliefV; int reliefRow; float reliefWait, pinT; readonly List<Model> pins = new List<Model>(); float reliefLow; const float RUp = .0085f;
        void MakeRelief()
        {
            if (!reliefM)
            {
                reliefM = new Mesh(); reliefM.MarkDynamic(); int n = RN * RN + RN * 4; reliefV = new Vector3[n]; var uv = new Vector2[n]; var t = new List<int>(); for (int j = 0; j < RN; j++) for (int i = 0; i < RN; i++) uv[j * RN + i] = new Vector2(i / (RN - 1f), j / (RN - 1f)); for (int j = 0; j < RN - 1; j++) for (int i = 0; i < RN - 1; i++) { int a = j * RN + i; t.AddRange(new[] { a, a + RN, a + RN + 1, a, a + RN + 1, a + 1 }); }
                for (int s = 0; s < 4; s++) for (int i = 0; i < RN; i++) { int top = Edge(s, i), q = RN * RN + s * RN + i; uv[q] = uv[top]; if (i == RN - 1) continue; int b = Edge(s, i + 1); if (s == 0 || s == 3) t.AddRange(new[] { top, b, q, b, q + 1, q }); else t.AddRange(new[] { top, q, b, b, q, q + 1 }); } reliefM.vertices = reliefV; reliefM.uv = uv; reliefM.triangles = t.ToArray();
                reliefT = new Texture2D(RT, RT, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 6 }; reliefC = new Color32[RT * RT]; reliefMat = new Material(Resources.Load<Shader>("Shaders/Relief")); reliefMat.mainTexture = reliefT;
            }
            relief = new GameObject("relief"); relief.transform.SetParent(mapM.transform, false); relief.transform.localPosition = new Vector3(0, .772f, 0); relief.transform.localRotation = Quaternion.Euler(0, 180, 0); relief.transform.localScale = new Vector3(1.09f, 1, 1.01f); relief.AddComponent<MeshFilter>().sharedMesh = reliefM; relief.AddComponent<MeshRenderer>().sharedMaterial = reliefMat; reliefRow = 0; reliefWait = 0; reliefLow = 1e9f; foreach (float r in w.f.rock) reliefLow = Mathf.Min(reliefLow, r); while (reliefRow < RT) ReliefRows(40); ReliefDone();
        }
        static int Edge(int s, int i) => s == 0 ? i : s == 1 ? (RN - 1) * RN + i : s == 2 ? i * RN : i * RN + RN - 1;
        Vector3 OnRelief(float x, float z, float y) => new Vector3(Mathf.Clamp(x / 320, -.5f, .5f), (y - reliefLow) * RUp + .012f, Mathf.Clamp(z / 320, -.5f, .5f));
        void ReliefRows(int n)
        {
            var f = w.f; for (; n > 0 && reliefRow < RT; n--, reliefRow++) for (int i = 0; i < RT; i++) { int q = Mathf.Min(Field.Cells, reliefRow * 2) * Field.N + Mathf.Min(Field.Cells, i * 2); float deep = Mathf.Max(0, f.h[q] - f.rock[q]), bare = Mathf.Clamp01(1 - deep / .22f); var c = Color.Lerp(new Color(.96f, .84f, .60f), new Color(.52f, .27f, .13f), Mathf.Sqrt(Mathf.Clamp01(deep / 9))); c = Color.Lerp(Color.Lerp(c, new Color(.30f, .52f, .28f), bare), new Color(.18f, .62f, .30f), bare * green[reliefRow * 320 + i] / 255f); c.a = 1; reliefC[reliefRow * RT + i] = c; }
        }
        /// <summary>All rows are painted: what is built comes on top, and the dunes get their height.</summary>
        void ReliefDone()
        {
            var f = w.f; void Dot(int a, int e, Color32 c) { if (a >= 0 && e >= 0 && a < RT && e < RT) reliefC[e * RT + a] = c; } foreach (var t in w.tracks) for (float s = 0; s < t.len; s += .9f) { t.At(s, out float X, out _, out float Z); Dot((int)(X + 160), (int)(Z + 160), new Color32(60, 50, 44, 255)); }
            foreach (var o in w.list) { Color32 c = o.broken ? new Color32(240, 84, 60, 255) : o.kind == BKind.Belt || World.Split(o.kind) ? new Color32(226, 140, 40, 255) : o.kind == BKind.Solar || o.kind == BKind.Turbine || o.kind == BKind.Battery ? new Color32(90, 150, 200, 255) : new Color32(210, 206, 196, 255); for (int z = 0; z < o.D; z++) for (int x = 0; x < o.W; x++) Dot(o.x + x + 160, o.z + z + 160, c); } reliefT.SetPixels32(reliefC); reliefT.Apply();
            for (int j = 0; j < RN; j++) for (int i = 0; i < RN; i++) { int q = Mathf.Min(Field.Cells, j * 8) * Field.N + Mathf.Min(Field.Cells, i * 8); float h = 0; int n = 0; for (int b = -3; b <= 3; b += 3) for (int a = -3; a <= 3; a += 3) { int X = i * 8 + a, Z = j * 8 + b; if (!Field.In(X, Z)) continue; h += f.h[Z * Field.N + X]; n++; } reliefV[j * RN + i] = OnRelief(i * 4 - 160, j * 4 - 160, n > 0 ? h / n : f.h[q]); }
            for (int s = 0; s < 4; s++) for (int i = 0; i < RN; i++) { var v = reliefV[Edge(s, i)]; v.y = 0; reliefV[RN * RN + s * RN + i] = v; } reliefM.vertices = reliefV; reliefM.RecalculateNormals(); reliefM.RecalculateBounds(); reliefRow = 0; reliefWait = 3;
        }
        void Relief(float dt)
        {
            if (!relief) return; if (reliefWait > 0) reliefWait -= dt; else { ReliefRows(12); if (reliefRow >= RT) ReliefDone(); } pinT -= dt; if (pinT > 0) return; pinT = .1f; int n = 0;
            void Pin(float x, float z, Color c, float size = 1) { if (n >= 40 || Mathf.Abs(x) > 160 || Mathf.Abs(z) > 160) return; if (n >= pins.Count) pins.Add(Model.Make("mappin", relief.transform)); var m = pins[n++]; if (!m.gameObject.activeSelf) m.gameObject.SetActive(true); m.Dye("red", c); m.transform.localPosition = OnRelief(x, z, w.f.Height(x, z)); m.transform.localScale = Vector3.one * size; }
            foreach (var p in w.players.Values) if (!World.Below(p.y)) Pin(p.x, p.z, p.id == Game.I.myId ? new Color(.10f, .45f, .85f) : Looks.Trim[Looks.T(p.look)], 1.9f); if (w.job != 0 && w.jobTo >= 0 && w.jobTo < w.props.Count) Pin(w.props[w.jobTo].x, w.props[w.jobTo].z, new Color(1, .55f, .08f), 1.8f); if (w.misOn == 2) Pin(w.misX, w.misZ, new Color(.85f, .10f, .06f), 1.8f); if (w.camp) Pin(w.campX, w.campZ, new Color(.10f, .09f, .09f), 1.6f); foreach (var c in w.caves) if (!c.tomb && !c.pyr && !(c.hull && !w.shipSeen)) Pin(c.x, c.z, new Color(.45f, .16f, .70f), 1.3f); foreach (var c in w.cars) if (c.driver == 0) Pin(c.x, c.z, new Color(.55f, .52f, .46f), 1.1f);
            for (int i = n; i < pins.Count; i++) if (pins[i].gameObject.activeSelf) pins[i].gameObject.SetActive(false);
        }

        // ---------------- the mirror
        Transform glass; static Material glassMat; bool wasMirror;
        void MakeMirror()
        {
            var g = new GameObject("mirror glass"); g.transform.SetParent(wardM.transform, false); g.transform.localPosition = new Vector3(.42f, 1.10f, .034f); var m = new Mesh { vertices = new[] { new Vector3(-.28f, -.85f, 0), new Vector3(.28f, -.85f, 0), new Vector3(-.28f, .85f, 0), new Vector3(.28f, .85f, 0) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward }, triangles = new[] { 0, 1, 2, 1, 3, 2 } };
            g.AddComponent<MeshFilter>().sharedMesh = m; if (!glassMat) glassMat = new Material(Resources.Load<Shader>("Shaders/Mirror")); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = glassMat; r.shadowCastingMode = ShadowCastingMode.Off; glass = g.transform;
        }
        public static bool InGlass; /// <summary>Only when somebody stands before it: a second picture of the tent is not for free.</summary>
        void Mirror(Vector3 cam)
        {
            bool on = false; if (glass && PostFx.quality > 0) { var d = cam - glass.position; var f = Game.I.cam.transform.forward; on = d.magnitude < 4.2f && Vector3.Dot(d, glass.forward) > .12f && Vector3.Angle(f, -d) < 75; } InGlass = on; MirrorEye.Go = on ? glass : null; Shader.SetGlobalFloat("_MirOn", on ? 1 : 0); if (!Game.I.cam.GetComponent<MirrorEye>()) Game.I.cam.gameObject.AddComponent<MirrorEye>();
            if (!av.TryGetValue(Game.I.myId, out var me)) return; bool own = on && !Game.I.ctl.Outside; if (own || wasMirror) foreach (var r in me.GetComponentsInChildren<Renderer>(true)) { if (own) r.gameObject.layer = MirrorEye.Mine; else if (r.gameObject.layer == MirrorEye.Mine) r.gameObject.layer = 0; } wasMirror = own;
        }
    }

    /// <summary>On the main camera: just before it draws, the mirror gets its own picture, seen from behind the glass.</summary>
    public class MirrorEye : MonoBehaviour
    {
        public static Transform Go; public const int Mine = 29; Camera eye, cam; RenderTexture rt; bool busy;
        void Start() { cam = GetComponent<Camera>(); cam.cullingMask &= ~(1 << Mine); }
        void OnPreCull()
        {
            if (!Go || busy || !cam) return; if (!eye) { eye = new GameObject("mirror eye").AddComponent<Camera>(); eye.enabled = false; } int W = Mathf.Max(64, cam.pixelWidth / 2), H = Mathf.Max(64, cam.pixelHeight / 2); if (!rt || rt.width != W || rt.height != H) { if (rt) rt.Release(); rt = new RenderTexture(W, H, 24, RenderTextureFormat.DefaultHDR) { filterMode = FilterMode.Bilinear }; }
            busy = true; Vector3 p = Go.position, n = Go.forward; float d = -Vector3.Dot(n, p); var m = Matrix4x4.identity; m.m00 = 1 - 2 * n.x * n.x; m.m01 = -2 * n.x * n.y; m.m02 = -2 * n.x * n.z; m.m03 = -2 * d * n.x; m.m10 = -2 * n.y * n.x; m.m11 = 1 - 2 * n.y * n.y; m.m12 = -2 * n.y * n.z; m.m13 = -2 * d * n.y; m.m20 = -2 * n.z * n.x; m.m21 = -2 * n.z * n.y; m.m22 = 1 - 2 * n.z * n.z; m.m23 = -2 * d * n.z;
            eye.CopyFrom(cam); eye.enabled = false; eye.targetTexture = rt; eye.cullingMask = cam.cullingMask | 1 << Mine; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = RenderSettings.fogColor; eye.farClipPlane = 90; eye.depthTextureMode = DepthTextureMode.None; eye.worldToCameraMatrix = cam.worldToCameraMatrix * m; eye.transform.position = m.MultiplyPoint(cam.transform.position);
            var v = eye.worldToCameraMatrix; var cp = v.MultiplyPoint(p + n * .02f); var cn = v.MultiplyVector(n).normalized; cam.ResetProjectionMatrix(); eye.projectionMatrix = cam.projectionMatrix; eye.projectionMatrix = eye.CalculateObliqueMatrix(new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cp, cn)));
            GL.invertCulling = true; var sh = QualitySettings.shadows; QualitySettings.shadows = UnityEngine.ShadowQuality.Disable; eye.Render(); QualitySettings.shadows = sh; GL.invertCulling = false; Shader.SetGlobalTexture("_MirT", rt); busy = false;
        }
        void OnDestroy() { if (rt) rt.Release(); if (eye) Destroy(eye.gameObject); }
    }
}

using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>Gives an animal a coat of real hairs while the camera is close to it.</summary>
    public class Coat : MonoBehaviour
    {
        const int Most = 14; static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>(); readonly List<(Mesh m, Transform t, Material mat)> skin = new List<(Mesh, Transform, Material)>(); static readonly Matrix4x4[] at = new Matrix4x4[Most]; static MaterialPropertyBlock[] shells; float len, reach;
        public static void On(Model m, string names, float len, float reach)
        {
            var c = m.gameObject.AddComponent<Coat>(); c.len = len; c.reach = reach; var s = Resources.Load<Material>("Mats/Fur"); if (!s || !s.shader.isSupported || !SystemInfo.supportsInstancing) { Destroy(c); return; }
            foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true)) { if (System.Array.IndexOf(names.Split(' '), r.name) < 0) continue; string on = r.transform.parent.name; bool pale = r.name == "hide"; if (pale && on != "body" && on != "neck" && on != "head") continue; float l = len * (on == "head" ? .30f : on.StartsWith("ear") ? .22f : on.StartsWith("shin") ? .34f : on.StartsWith("leg") ? .6f : on == "neck" ? 1.15f : 1); string k = r.name + l; if (!mats.TryGetValue(k, out var q) || !q) { q = mats[k] = new Material(s) { enableInstancing = true }; q.SetColor("_Color", pale ? Color.Lerp(r.sharedMaterial.GetColor("_Color"), new Color(.50f, .36f, .22f), .6f) : r.sharedMaterial.GetColor("_Color")); q.SetFloat("_Len", l); q.SetFloat("_Dense", 3.4f / len); } c.skin.Add((r.GetComponent<MeshFilter>().sharedMesh, r.transform, q)); }
        }
        void LateUpdate()
        {
            if (PostFx.quality < 1 || !Game.I || !Game.I.cam) return; float d = (Game.I.cam.transform.position - transform.position).magnitude / transform.lossyScale.x; if (d > reach) return; int n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(Most, 4, d / reach)) - (PostFx.quality < 2 ? 4 : 0), 3, Most);
            if (shells == null) shells = new MaterialPropertyBlock[Most + 1]; if (shells[n] == null) { var f = new float[n]; for (int i = 0; i < n; i++) f[i] = .04f + .96f * i / (n - 1); shells[n] = new MaterialPropertyBlock(); shells[n].SetFloatArray("_Shell", f); }
            foreach (var (m, t, mat) in skin) { if (!t.gameObject.activeInHierarchy) continue; var w = t.localToWorldMatrix; for (int i = 0; i < n; i++) at[i] = w; Graphics.DrawMeshInstanced(m, 0, mat, at, n, shells[n], ShadowCastingMode.Off, true); }
        }
    }
}

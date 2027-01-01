using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Hands the nearest lamps to the shaders of fur, leaves and sand on belts: Unity lights nothing with them that is drawn in many copies.</summary>
    public static class Lamps
    {
        static Light[] all = new Light[0]; static float next; static readonly List<(float d, Light l)> near = new List<(float, Light)>(); static readonly Vector4[] P = new Vector4[8], C = new Vector4[8], D = new Vector4[8];
        public static void Feed(Vector3 cam)
        {
            if (Time.unscaledTime > next) { next = Time.unscaledTime + .5f; all = Object.FindObjectsOfType<Light>(); }
            near.Clear(); foreach (var l in all) { if (!l || !l.isActiveAndEnabled || l.type == LightType.Directional || l.intensity < .02f || (l.cullingMask & 1) == 0) continue; float d = Vector3.Distance(l.transform.position, cam) - l.range * .8f; if (d < 45) near.Add((d, l)); }
            near.Sort((a, b) => a.d.CompareTo(b.d)); int n = Mathf.Min(8, near.Count); for (int i = 0; i < n; i++)
            {
                var l = near[i].l; var p = l.transform.position; var c = (l.color * l.intensity).linear; var f = l.transform.forward; bool spot = l.type == LightType.Spot; P[i] = new Vector4(p.x, p.y, p.z, l.range); C[i] = new Vector4(c.r, c.g, c.b, spot ? Mathf.Cos(l.spotAngle * .5f * Mathf.Deg2Rad) : -1); D[i] = new Vector4(f.x, f.y, f.z, spot ? 1 : 0);
            }
            Shader.SetGlobalVectorArray("_LampP", P); Shader.SetGlobalVectorArray("_LampC", C); Shader.SetGlobalVectorArray("_LampD", D); Shader.SetGlobalFloat("_LampN", n);
        }
    }
}

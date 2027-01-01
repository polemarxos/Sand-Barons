using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Real holes in the ground where the caves begin, and the ropes that hang in them.</summary>
    public partial class Views
    {
        readonly Vector4[] holeAt = new Vector4[12], holeY = new Vector4[12]; float holeT; Transform rope;
        void Mouths(float dt)
        {
            holeT -= dt; if (holeT > 0) return; holeT = .2f; int n = 0; foreach (var c in w.caves) { if (c.pyr || n >= 12 || !w.Open(c)) continue; holeAt[n] = new Vector4(c.x, c.z, c.hull ? 1.75f : c.tomb ? 1.86f : 2.0f, 0); holeY[n] = new Vector4(c.y + .55f, 0, 0, 0); n++; }
            Shader.SetGlobalVectorArray("_Holes", holeAt); Shader.SetGlobalVectorArray("_HoleY", holeY); Shader.SetGlobalFloat("_HoleN", n);
        }
        /// <summary>The rope down from the roof, "high" above the floor, with its loose end on the ground.</summary>
        void Rope(Transform on, Quaternion rot, float high)
        {
            var r = Model.Make("caverope", on); rope = r.transform; rope.SetPositionAndRotation(Ladder + Vector3.up * high, rot); var e = Model.Make("ropeend", on); e.transform.SetPositionAndRotation(Ladder, rot);
        }
        void Sway() { if (!rope) return; float t = Time.time; rope.rotation = Quaternion.Euler(Mathf.Sin(t * .9f) * .35f, rope.eulerAngles.y, Mathf.Sin(t * .73f + 1) * .3f); }
        static Material skyM;
        /// <summary>Daylight, or the night sky, at the top of the shaft.</summary>
        static void SkyHole() { if (!skyM) skyM = Mats.Get("skylight"); var c = Color.Lerp(new Color(.10f, .14f, .26f), new Color(.80f, .90f, 1f), Env.DayK); skyM.SetColor("_Emit", new Color(c.r, c.g, c.b, Mathf.Lerp(.25f, 2.6f, Env.DayK))); }
    }
}

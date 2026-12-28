using UnityEngine;
namespace SandBarons
{
    /// <summary>The movement of one scoop, the same for your own hands and for what the others see.</summary>
    public static class Swing
    {
        struct K { public float u; public Vector3 p, r; public bool load; public K(float u, float x, float y, float z, float a, float b, float c, bool l = false) { this.u = u; p = new Vector3(x, y, z); r = new Vector3(a, b, c); load = l; } }
        static readonly K[] small = { new K(0, 0, 0, 0, 0, 0, 0), new K(.16f, -.005f, .035f, .02f, -16, 0, 0), new K(.36f, -.055f, -.085f, .125f, 36, 6, 0), new K(.50f, -.050f, -.070f, .140f, 4, 6, 0, true), new K(.70f, -.015f, .035f, .050f, -14, 4, 0, true), new K(.84f, .060f, .055f, -.050f, -20, 38, -62), new K(1, 0, 0, 0, 0, 0, 0) },
            spade = { new K(0, 0, 0, 0, 0, 0, 0), new K(.16f, .02f, .06f, -.07f, -10, 0, 0), new K(.36f, -.05f, -.045f, .20f, 11, 4, 0), new K(.52f, -.04f, -.05f, .15f, -8, 4, 0, true), new K(.70f, .00f, .05f, .04f, -20, 8, 0, true), new K(.85f, .03f, .04f, -.02f, -16, 15, -34), new K(1, 0, 0, 0, 0, 0, 0) };
        public const float Bite = .34f;
        public static void At(int tool, float u, out Vector3 p, out Vector3 r, out bool load)
        {
            p = r = Vector3.zero; load = false; if (u <= 0) return;
            if (tool >= 3) { float n = Time.time * 47; p = new Vector3(Mathf.Sin(n) * .0016f, Mathf.Sin(n * 1.31f) * .0018f, -.016f + Mathf.Sin(n * .7f) * .002f) * u; r = new Vector3(Mathf.Sin(n * .9f) * .35f - 1.4f, Mathf.Sin(n * 1.1f) * .3f, Mathf.Sin(n * .23f) * .5f) * u; return; }
            if (u >= 1) return; var k = tool == 2 ? spade : small; int i = 0; while (i < k.Length - 2 && u > k[i + 1].u) i++; float w = k[i + 1].u - k[i].u, t = (u - k[i].u) / w; p = Curve(Slope(k, i, false) * w, Slope(k, i + 1, false) * w, k[i].p, k[i + 1].p, t); r = Curve(Slope(k, i, true) * w, Slope(k, i + 1, true) * w, k[i].r, k[i + 1].r, t); load = k[i].load || k[i + 1].load && t > .5f; if (i == 4 && t > .45f) load = false;
        }
        static Vector3 Slope(K[] k, int i, bool rot) { if (i == 0 || i == k.Length - 1) return Vector3.zero; var d = rot ? k[i + 1].r - k[i - 1].r : k[i + 1].p - k[i - 1].p; return d / (k[i + 1].u - k[i - 1].u) * .8f; }
        static Vector3 Curve(Vector3 m0, Vector3 m1, Vector3 a, Vector3 b, float t)
        {
            float q = t * t, c = q * t; return (2 * c - 3 * q + 1) * a + (c - 2 * q + t) * m0 + (3 * q - 2 * c) * b + (c - q) * m1;
        }
        /// <summary>Where the hands hold each tool, from the middle of the right fist.</summary>
        public static Vector3 GripR(int n) => n >= 3 ? new Vector3(0, -.045f, 0) : Vector3.zero;
        public static Vector3? GripL(int n) => n == 2 ? new Vector3(0, 0, .27f) : n >= 3 ? new Vector3(0, -.045f, .225f) : (Vector3?)null;

        /// <summary>Bends an arm so that the hand reaches a point, elbow down and out.</summary>
        public static void Reach(Transform arm, Transform fore, Vector3 to, Vector3 elbow)
        {
            arm.localRotation = Quaternion.identity; fore.localRotation = Quaternion.identity; Vector3 s = arm.position, hand = new Vector3(0, -.31f, .035f); float a = Vector3.Distance(s, fore.position), b = hand.magnitude; var d = to - s; float l = Mathf.Clamp(d.magnitude, .12f, a + b - .004f); d = d.normalized; to = s + d * l;
            float x = (a * a - b * b + l * l) / (2 * l), h = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); var side = Vector3.ProjectOnPlane(elbow, d).normalized; var e = s + d * x + side * h;
            arm.rotation = Quaternion.FromToRotation(fore.position - s, e - s) * arm.rotation; fore.rotation = Quaternion.FromToRotation(fore.TransformPoint(hand) - fore.position, to - fore.position) * fore.rotation;
        }
    }
}

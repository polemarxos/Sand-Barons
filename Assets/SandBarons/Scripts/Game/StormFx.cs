using UnityEngine;
namespace SandBarons
{
    /// <summary>The sandstorm as a body of dust with depth: the wall that rolls over the desert, and the streaming air once you are in it.</summary>
    public static class StormFx
    {
        static Material m; static Texture3D noise; static bool dead; static int shake; public static bool On; static Vector4 at, body, sun, sunC, sky, dust; static float ground;
        static readonly int NoiseId = Shader.PropertyToID("_StNoise");
        /// <summary>How far the wall is from the middle of the map, how high it is, and how much of it there is.</summary>
        public static void Wall(World w, out float d, out float high, out float much)
        {
            bool big = w.storm > 0 ? w.giant : w.GiantNext; high = big ? 340 : 170; float v = big ? 13 : 15, warn = big ? 120 : 48; d = 0; much = 0; if (w.ending > 0) return;
            if (w.storm > 0) { float t = (w.giant ? 100 : Rules.StormTime) - w.storm; d = 60 - t * v; much = Mathf.Clamp01((d + 520) / 200); } else if (w.stormIn < warn) { d = 60 + w.stormIn * v; much = Mathf.Clamp01((warn - w.stormIn) / 9); }
        }
        public static void Tick(World w, Vector3 cam)
        {
            On = false; if (w == null || Env.Under) return; Wall(w, out float d, out float high, out float much); float st = Env.Storm; if (much < .01f && st < .01f) return; On = true;
            ground = w.f.Height(Mathf.Clamp(cam.x, -155, 155), Mathf.Clamp(cam.z, -155, 155)); at = new Vector4(-Rules.WindX, -Rules.WindZ, d, Time.time % 3000); body = new Vector4(high, much, st * st * (w.giant ? 1.25f : 1) * (World.InTent(cam.x, cam.z) ? .2f : 1), Env.DayK);
            var l = Env.SunDir; bool up = l.y > -.015f; var day = Env.Bare.linear * Env.BareK; sun = up ? l : Env.MoonDir; sun.w = Mathf.Lerp(1, .5f, st); sunC = day; var s = Color.Lerp(new Color(.016f, .020f, .032f), new Color(.45f, .42f, .42f), Env.DayK); s = Color.Lerp(s, Color.Lerp(new Color(.016f, .014f, .014f), new Color(.40f, .32f, .235f), Env.DayK), st); sky = s; dust = new Vector4(.66f, .425f, .25f, 0);
        }
        /// <summary>Lays the storm over the picture. Gives back false if there is none.</summary>
        public static bool Draw(Camera cam, RenderTexture src, RenderTexture dst)
        {
            if (!On || dead) return false; if (!m) { var s = Resources.Load<Shader>("Shaders/Storm"); var ta = Resources.Load<TextAsset>("noise3d"); if (!s || !s.isSupported || !ta || !SystemInfo.supports3DTextures) { dead = true; Debug.LogError("storm shader unsupported"); return false; } noise = new Texture3D(64, 64, 64, TextureFormat.RG16, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear }; noise.SetPixelData(ta.bytes, 0); noise.Apply(false, true); m = new Material(s); m.SetTexture(NoiseId, noise); }
            int k = PostFx.quality > 2 ? 2 : PostFx.quality > 0 ? 3 : 4; shake = (shake + 1) % 8; m.SetVector("_StAt", at); m.SetVector("_StBody", body); m.SetVector("_StSun", sun); m.SetVector("_StSunC", sunC); m.SetVector("_StSky", sky); m.SetVector("_StDust", dust); m.SetVector("_CamPos", cam.transform.position); m.SetMatrix("_CamToWorld", cam.cameraToWorldMatrix); m.SetFloat("_Ground", ground); m.SetFloat("_Shake", PostFx.quality > 0 ? shake : 0);
            var a = RenderTexture.GetTemporary(src.width / k, src.height / k, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); var b = RenderTexture.GetTemporary(a.width, a.height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); a.filterMode = b.filterMode = FilterMode.Point; Graphics.Blit(src, a, m, 0); Graphics.Blit(a, b, m, 2); m.SetTexture("_Low", b); Graphics.Blit(src, dst, m, 1); RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b); return true;
        }
    }
}

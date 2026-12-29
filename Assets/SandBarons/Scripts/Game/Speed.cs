using UnityEngine;
namespace SandBarons
{
    /// <summary>Measures how fast the game runs and, if allowed, picks the graphics by itself.</summary>
    public static class Speed
    {
        public static bool Auto = true, Shown; public static float Fps { get; private set; } public static float Ms { get; private set; } static float sum, slow, fast, since, tried = -999; static int n, fell; public static int Want = -1;
        public static void Load() { Auto = PlayerPrefs.GetInt("autoq", PlayerPrefs.HasKey("quality") && !PlayerPrefs.HasKey("autolvl") ? 0 : 1) == 1; Shown = PlayerPrefs.GetInt("fps", 0) == 1; if (Auto) PostFx.quality = PlayerPrefs.GetInt("autolvl", 2); }
        public static void Set(int q) { PostFx.quality = q; PostFx.Apply(); PlayerPrefs.SetInt(Auto ? "autolvl" : "quality", q); slow = fast = 0; since = 0; }
        public static void Choose(int row) { Auto = row == 0; PlayerPrefs.SetInt("autoq", Auto ? 1 : 0); fell = 0; if (!Auto) Set(row - 1); }
        /// <summary>One level down after six slow seconds, one try upwards after a good while; a level that was too slow twice is left alone.</summary>
        public static int Step(float dt, float fps, int q)
        {
            since += dt; if (since < 3) return q; if (fps < 46) { slow += dt; fast = 0; } else { slow = Mathf.Max(0, slow - dt); fast = fps > 57 ? fast + dt : 0; } if (slow > 6 && q > 0) { fell = since < 60 && tried > 0 ? 2 : fell; slow = fast = since = 0; return q - 1; } if (fast > 45 && q < 2 && fell < 2) { fast = slow = since = 0; tried = 1; return q + 1; } return q;
        }
        public static void Reset() { slow = fast = since = 0; tried = -999; fell = 0; }
        public static void Tick() { float dt = Time.unscaledDeltaTime; sum += dt; n++; if (sum >= .5f) { Fps = n / sum; Ms = sum / n * 1000; sum = 0; n = 0; } if (!Auto || AutoTest.Running || !Application.isFocused || dt > .5f || Fps <= 0 || !Game.I.playing) return; int q = Step(dt, Fps, PostFx.quality); if (q != PostFx.quality) Set(q); }
    }
}

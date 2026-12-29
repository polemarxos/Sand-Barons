using UnityEngine;
namespace SandBarons
{
    /// <summary>0.13: the film of the desert, how fast the game runs, the warning of a slide.</summary>
    public partial class Hud
    {
        Page filmBack; float filmFrom;
        void FilmButton(Rect r, Page back, int size) { bool ok = G.views.FilmReady; if (Btn(r, L.T("Film of the desert", "Ταινία της ερήμου"), ok, false, size) && ok) Film(back); }
        public void Film(object back) { filmBack = back is Page p ? p : Page.None; page = Page.Film; G.views.FilmStart(); G.sfx.Play("click", .6f); }
        void FilmPage()
        {
            var v = G.views; if (!v.FilmOn) { page = filmBack; return; } Box(new Rect(0, 0, W, 74), new Color(.03f, .02f, .01f, .92f), false); Box(new Rect(0, H - 128, W, 128), new Color(.03f, .02f, .01f, .92f), false);
            int m = (int)(v.FilmTime / 60); Txt(new Rect(60, 14, 700, 46), L.T("How the desert went away", "Πώς άδειασε η έρημος"), 30, Cream, true); Txt(new Rect(W - 760, 14, 700, 46), (m / 60 > 0 ? m / 60 + L.T(" h ", " ώρ. ") : "") + m % 60 + L.T(" min", " λεπ."), 30, Amber, true, TextAnchor.UpperRight);
            float x = 60, ww = W - 120; Bar(new Rect(x, H - 106, ww, 16), v.FilmK, Amber); Txt(new Rect(x, H - 82, 700, 50), L.T("Sand left: ", "Άμμος που μένει: ") + P1(Mathf.Clamp01(v.FilmLeft) * 100) + "%", 32, Cream, true); if (Btn(new Rect(W - 60 - 430, H - 76, 205, 52), L.T("Again", "Ξανά"), true, v.FilmDone, 22)) { v.FilmStop(); v.FilmStart(); } if (Btn(new Rect(W - 60 - 210, H - 76, 210, 52), L.T("Close", "Κλείσιμο"), true, false, 22)) { v.FilmStop(); page = filmBack; }
        }
        void SpeedBox() { if (!Speed.Shown || Speed.Fps <= 0) return; string t = Mathf.RoundToInt(Speed.Fps) + " FPS   " + Speed.Ms.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms"; Shade(new Rect(W / 2 - 150, 4, 300, 22), t, 16, Speed.Fps < 45 ? Red : Speed.Fps < 57 ? Amber : Green, true, TextAnchor.UpperCenter); }
        public void TestMenu(int m) { menu = m; }
        public void TestPage(string n) { page = (Page)System.Enum.Parse(typeof(Page), n); }
        public void TestFilm(bool on, float k = 0) { if (on) { if (!G.views.FilmOn) Film(Page.None); G.views.FilmAt(k); } else { G.views.FilmStop(); page = Page.None; } }
    }
}

using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine;
namespace SandBarons
{
    /// <summary>The self-test for 0.18: tracks, hidden places, their book, the build menu.</summary>
    public partial class AutoTest
    {
        IEnumerator New18()
        {
            IEnumerator Wait(int n) { for (int i = 0; i < n; i++) { W.Tick(.05f); foreach (var q in W.ev) G.OnEvent(q); W.ev.Clear(); if (i % 2 == 0) yield return null; } }
            hold = null; W.storm = 0; W.stormIn = W.wildIn = W.misIn = W.trIn = 1e9f; W.earned = Math.Max(W.earned, 40000); W.time = Rules.DayLength * (15 + .42f - .34f); G.env.Now(W, 0); W.ev.Clear(); World.Wilds = false; L.El = true; var me = G.Me; long money; W.secrets = 0; G.hud.TestPlace();
            // every kind of tracks, and the way to the first place on foot
            for (int k = 0; k < World.TKinds; k++)
            {
                W.trOn = 0; G.ctl.enabled = true; G.hud.cinematic = false; G.ctl.pos = new Vector3(-20, W.f.Height(-20, -30), -30); me.x = -20; me.z = -30; me.y = G.ctl.pos.y; Ok(W.LayTrail(k), "tracks " + k); yield return Wait(4); Ok(G.views.TrailMarks > 60, G.views.TrailMarks + " marks"); W.TrailAt(.12f, out float x, out float z); W.TrailAt(.20f, out float x2, out float z2); var d = new Vector2(x2 - x, z2 - z).normalized; hold = null; Place(x - d.x * 2.5f - d.y * 1.1f, z - d.y * 2.5f + d.x * 1.1f, Mathf.Atan2(x2 - x, z2 - z) * Mathf.Rad2Deg + 4, 28); yield return Wait(8); yield return Shot("40" + k + "_tracks" + k);
            }
            for (int k = 0; k < World.Secrets; k++)
            {
                W.trOn = 0; W.secrets = 1023 & ~(1 << k); G.ctl.pos = new Vector3(-20, W.f.Height(-20, -30), -30); me.x = -20; me.z = -30; me.y = G.ctl.pos.y; if (!W.LayTrail(k % World.TKinds)) { Ok(false, "no room for place " + k); continue; } Ok(W.trWhat == k, "place " + k); W.TrailAt(.97f, out float x, out float z); var d = new Vector2(W.trX - x, W.trZ - z).normalized; float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                hold = null; Place(W.trX - d.x * 3.4f, W.trZ - d.y * 3.4f, yaw, 22); yield return Wait(6); if (k == 0) yield return Shot("410_buried"); Ok(!W.SecretFree, "it lies under " + W.SecretCover.ToString("0.0") + " m");
                for (int n = 0; n < 2600 && W.SecretCover > -.62f; n++) { double a = n * 2.4, r = Math.Sqrt(n % 90) * .30; W.f.Dig(W.trX + (float)(Math.Cos(a) * r), W.trZ + (float)(Math.Sin(a) * r), 1f, .20f); if (n % 6 == 0) W.f.Relax(12000); if (n % 60 == 59) yield return null; }
                Ok(W.SecretFree, "dug free"); Place(W.trX - d.x * 3.2f, W.trZ - d.y * 3.2f, yaw, 24); yield return Wait(30); G.cam.enabled = true; yield return null; Ok(G.ctl.lookSecret, "one can open it"); if (k == 0) yield return Shot("411_open_it"); money = W.money; G.AskSecret(); yield return Wait(8); Ok(W.money > money && W.trOn == 0, "opened, +$" + (W.money - money)); if (k == 0) yield return Shot("412_page"); G.hud.TestPlace(); var c = new Vector3(W.trX, W.trY + .7f, W.trZ); Free(c + new Vector3(-d.x * 3.1f - d.y * 1.9f, 1.35f, -d.y * 3.1f + d.x * 1.9f), c); yield return Wait(5); yield return Shot("42" + k + "_place" + k); G.ctl.enabled = true; G.hud.cinematic = false; hold = null;
            }
            W.secrets = 0b1001101011; G.hud.Book(); yield return Frames(4); yield return Shot("430_book"); W.secrets = 1023; G.hud.Open("goals"); yield return Frames(3); yield return Shot("431_goals"); G.hud.Open("");
            for (int k = 0; k < 6; k++) { G.hud.Cat(k); G.hud.Open("build"); yield return Frames(3); yield return Shot("44" + k + "_build" + k); } G.hud.Open(""); var all = new HashSet<BKind>(); foreach (var q in Hud.Cats) if (q != null) foreach (var b in q) Ok(all.Add(b), b + " is in one group"); Ok(all.Count == (int)BKind.Count, "every machine is in a group");
            World.Wilds = true; W.LayTrail(0); W.trNear = false; W.storm = 5; for (int i = 0; i < 44; i++) { W.storm = 5; yield return Wait(20); } World.Wilds = false; Ok(W.trOn == 0, "the storm wiped the tracks"); W.storm = 0; W.stormIn = 1e9f; yield return Wait(10);
        }
    }
}

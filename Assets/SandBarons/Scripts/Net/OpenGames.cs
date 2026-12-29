using System; using System.Collections.Generic; using System.IO; using System.Net; using System.Net.Sockets; using UnityEngine;
namespace SandBarons
{
    /// <summary>A game somebody can walk into without an invitation.</summary>
    public class OpenGame { public string name = ""; public int players, licence, left, tier; public bool lan; public string at = "", code = ""; public float seen; public Action join; }
    /// <summary>Looks for open games: all over the world on the list server, and on the network at home by a call that every host answers.</summary>
    public static class OpenGames
    {
        public static readonly List<OpenGame> All = new List<OpenGame>(); static Socket s; static float asked = -99; static OnlineList web; /// <summary>Who may come into my own game: 0 everybody, 1 whoever knows the code, 2 nobody.</summary>
        public static int Door; public static string Code = ""; public static bool Reached => web != null && web.Up; public static bool Listed(string code) => web != null && web.All.ContainsKey(code); public static bool Failed => web != null && web.Failed; static readonly byte[] rx = new byte[512];
        public static byte[] Pack(World w, string host) { var m = new MemoryStream(); using (var o = new BinaryWriter(m)) { o.Write(host ?? ""); o.Write((byte)w.players.Count); o.Write((byte)w.LicenceLevel); o.Write((byte)Mathf.RoundToInt(w.LeftShown * 100)); o.Write((byte)w.tier); o.Write(Code); } return m.ToArray(); }
        /// <summary>Call it every frame while the list is on screen.</summary>
        public static void Tick()
        {
            float t = Time.realtimeSinceStartup; if (web == null) web = new OnlineList(Proto.Net); web.Tick(); foreach (var e in web.All.Values) { var g = All.Find(o => o.code == e.code); if (g != null && g.lan) continue; if (g == null) All.Add(g = new OpenGame { code = e.code }); try { using var r = new BinaryReader(new MemoryStream(e.info)); Fill(g, r); } catch (Exception) { All.Remove(g); continue; } string c = e.code; g.join = () => Game.I.JoinCode(c); }
            All.RemoveAll(o => !o.lan && !web.All.ContainsKey(o.code));
            try
            {
                if (s == null) { s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, EnableBroadcast = true }; try { s.IOControl(-1744830452, new byte[] { 0 }, null); } catch { } s.Bind(new IPEndPoint(IPAddress.Any, 0)); }
                if (t - asked > 1.5f) { asked = t; var q = new byte[] { 7, (byte)Proto.Version, 0 }; foreach (var a in new[] { IPAddress.Broadcast, IPAddress.Loopback }) try { s.SendTo(q, new IPEndPoint(a, UdpTransport.DefaultPort)); } catch (SocketException) { } }
                EndPoint from = new IPEndPoint(IPAddress.Any, 0); for (int k = 0; k < 40 && s.Available > 0; k++)
                {
                    int n; try { n = s.ReceiveFrom(rx, ref from); } catch (SocketException) { break; } if (n < 8 || rx[0] != 8 || (rx[1] | rx[2] << 8) != Proto.Version) continue; string ip = ((IPEndPoint)from).Address.ToString(); using var r = new BinaryReader(new MemoryStream(rx, 3, n - 3)); var got = new OpenGame(); Fill(got, r); string host = got.name; All.RemoveAll(o => !o.lan && o.code == got.code);
                    var g = All.Find(o => o.lan && (o.at == ip || o.name == host && (ip == "127.0.0.1" || o.at == "127.0.0.1"))); if (g == null) All.Add(g = new OpenGame { lan = true, at = ip }); g.name = host; g.players = got.players; g.licence = got.licence; g.left = got.left; g.tier = got.tier; g.code = got.code; g.seen = t; string to = g.at; g.join = () => Game.I.Join(UdpTransport.Connect(to, UdpTransport.DefaultPort));
                }
            }
            catch (Exception e) { Debug.LogWarning("open games: " + e.Message); }
            All.RemoveAll(o => o.lan && t - o.seen > 6);
        }
        static void Fill(OpenGame g, BinaryReader r) { string n = r.ReadString(); var b = new System.Text.StringBuilder(); foreach (char c in n) if (!char.IsControl(c) && b.Length < 24) b.Append(c); g.name = b.Length == 0 ? "Baron" : b.ToString(); g.players = r.ReadByte(); g.licence = r.ReadByte(); g.left = r.ReadByte(); g.tier = r.ReadByte(); g.code = r.ReadString(); }
        public static void Stop() { try { s?.Close(); } catch { } s = null; web?.Close(); web = null; All.Clear(); asked = -99; }
    }
}

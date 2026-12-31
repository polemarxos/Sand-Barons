using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.IO; using System.Net.Sockets; using System.Text; using System.Threading;
namespace SandBarons
{
    /// <summary>A small MQTT 3.1.1 client: one line to the list server that comes back by itself. All of it runs beside the game; the game only takes what has arrived.</summary>
    public class MqttLink
    {
        public struct Note { public string topic; public byte[] data; public bool kept; }
        readonly string host; readonly int port; readonly string id, will; readonly List<string> subs = new List<string>(); readonly BlockingCollection<byte[]> outQ = new BlockingCollection<byte[]>(); public readonly ConcurrentQueue<Note> In = new ConcurrentQueue<Note>(); volatile bool stop; volatile bool up; int waiting; TcpClient tcp;
        public bool Up => up; public bool Ever { get; private set; } public string Why { get; private set; } = ""; /// <summary>Bytes that have not left yet.</summary>
        public int Waiting => waiting; /// <summary>Goes up with every new line, so that the list can be read afresh.</summary>
        public volatile int Turn;
        /// <param name="will">A kept note that the server wipes if this line breaks.</param>
        public MqttLink(string host, int port, string id, string will, params string[] topics) { this.host = host; this.port = port; this.id = id; this.will = will; subs.AddRange(topics); new Thread(Run) { IsBackground = true, Name = "list server" }.Start(); }
        static void Len(Stream o, int n) { do { int b = n & 127; n >>= 7; if (n > 0) b |= 128; o.WriteByte((byte)b); } while (n > 0); }
        static void Str(Stream o, string s) { var b = Encoding.UTF8.GetBytes(s); o.WriteByte((byte)(b.Length >> 8)); o.WriteByte((byte)b.Length); o.Write(b, 0, b.Length); }
        static byte[] Packet(byte head, Action<Stream> body) { var m = new MemoryStream(); body(m); var o = new MemoryStream(); o.WriteByte(head); Len(o, (int)m.Length); m.WriteTo(o); return o.ToArray(); }
        public void Publish(string topic, byte[] data, int n, bool keep = false) { if (stop) return; var p = Packet((byte)(0x30 | (keep ? 1 : 0)), o => { Str(o, topic); o.Write(data, 0, n); }); Interlocked.Add(ref waiting, p.Length); outQ.Add(p); }
        void Run()
        {
            int tries = 0; while (!stop)
            {
                Thread wr = null; try
                {
                    var c = new TcpClient { NoDelay = true, SendTimeout = 8000 }; tcp = c; if (!c.ConnectAsync(host, port).Wait(7000)) throw new IOException("no answer"); var s = c.GetStream();
                    var hello = Packet(0x10, o => { Str(o, "MQTT"); o.WriteByte(4); o.WriteByte((byte)(2 | (will != null ? 4 | 32 : 0))); o.WriteByte(0); o.WriteByte(20); Str(o, id); if (will != null) { Str(o, will); o.WriteByte(0); o.WriteByte(0); } }); s.Write(hello, 0, hello.Length); s.ReadTimeout = 9000; int k = s.ReadByte(), n = ReadLen(s); var ack = Read(s, n); if ((k >> 4) != 2 || n < 2 || ack[1] != 0) throw new IOException("refused");
                    Turn++; if (subs.Count > 0) { var sub = Packet(0x82, o => { o.WriteByte(0); o.WriteByte(1); foreach (var t in subs) { Str(o, t); o.WriteByte(0); } }); s.Write(sub, 0, sub.Length); } up = true; Ever = true; Why = ""; tries = 0; s.ReadTimeout = 10000;   // it answers a ping every 3 s: when it is silent the line hangs, and a new one is quicker than waiting
                    wr = new Thread(() => { try { while (!stop && up) { if (outQ.TryTake(out var p, 300)) { Interlocked.Add(ref waiting, -p.Length); s.Write(p, 0, p.Length); } if (Environment.TickCount - lastPing > 3000) { lastPing = Environment.TickCount; s.WriteByte(0xC0); s.WriteByte(0); } } } catch { try { c.Close(); } catch { } } }) { IsBackground = true, Name = "list server out" }; wr.Start();
                    while (!stop)
                    {
                        k = s.ReadByte(); if (k < 0) throw new IOException("closed"); n = ReadLen(s); var d = Read(s, n); if ((k >> 4) != 3) continue; int tl = d[0] << 8 | d[1], at = 2 + tl; if ((k & 6) != 0) at += 2; var body = new byte[n - at]; Buffer.BlockCopy(d, at, body, 0, body.Length); In.Enqueue(new Note { topic = Encoding.UTF8.GetString(d, 2, tl), data = body, kept = (k & 1) != 0 });
                    }
                }
                catch (Exception e) { Why = (e is AggregateException a ? a.InnerException : e)?.Message ?? ""; }
                up = false; try { tcp?.Close(); } catch { } wr?.Join(2000); if (stop) break; Thread.Sleep(Math.Min(4000, 400 + 600 * tries++));
            }
        }
        int lastPing = Environment.TickCount;
        static int ReadLen(Stream s) { int n = 0, sh = 0, b; do { b = s.ReadByte(); if (b < 0 || sh > 21) throw new IOException("closed"); n |= (b & 127) << sh; sh += 7; } while ((b & 128) != 0); return n; }
        static byte[] Read(Stream s, int n) { if (n > 1 << 20) throw new IOException("too long"); var d = new byte[n]; int k = 0; while (k < n) { int r = s.Read(d, k, n - k); if (r <= 0) throw new IOException("closed"); k += r; } return d; }
        /// <summary>Sends what is still waiting, then hangs up.</summary>
        public void Close() { if (stop) return; new Thread(() => { for (int i = 0; i < 40 && up && waiting > 0; i++) Thread.Sleep(25); stop = true; try { if (up) { tcp.GetStream().Write(new byte[] { 0xE0, 0 }, 0, 2); } tcp?.Close(); } catch { } }) { IsBackground = false }.Start(); }
    }
}

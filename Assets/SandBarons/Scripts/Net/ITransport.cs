using System.Collections.Generic;
namespace SandBarons
{
    public enum NetEv { Connected, Data, Disconnected }

    public struct NetEvent
    {
        public NetEv type;
        public int conn;
        public byte[] data;
        public int len;
    }

    /// <summary>Host: connections are numbered from 1. Client: the host is connection 0.</summary>
    public interface ITransport
    {
        bool IsHost { get; }
        void Send(int conn, byte[] data, int len, bool reliable);
        void Poll(List<NetEvent> into);
        void Close();
        /// <summary>The host sends somebody away. He does not get in again.</summary>
        void Kick(int conn);
        string Status { get; }
    }
}

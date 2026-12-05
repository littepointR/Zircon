using MemoryPack;
using System;

namespace Library.Network
{
    public abstract class Packet
    {
        public static bool IsClient { get; set; }

        [MemoryPackIgnore]
        public abstract PacketOpcode Opcode { get; }

        [MemoryPackIgnore]
        public Type PacketType => GetType();

        [MemoryPackIgnore]
        public int Length;

        [MemoryPackIgnore]
        public bool ObserverPacket = true;

        public byte[] GetPacketBytes() => PacketCodec.SerializeFrameToArray(this);

        public static Packet ReceivePacket(byte[] rawBytes, out byte[] extra) => PacketCodec.ReceivePacketLegacy(rawBytes, out extra);
    }
}

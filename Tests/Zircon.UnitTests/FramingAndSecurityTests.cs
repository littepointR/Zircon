using Library;
using Library.Network;
using MemoryPack;
using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipelines;
using System.Threading.Tasks;
using Xunit;
using C = Library.Network.ClientPackets;
using G = Library.Network.GeneralPackets;
using S = Library.Network.ServerPackets;

namespace Zircon.UnitTests
{
    public class FramingAndSecurityTests
    {
        [Fact]
        public async Task PipeReader_ReassemblesOneByteAtATimeAndCoalescedBursts()
        {
            var original1 = new C.Chat { Text = "Hello Pipelines 一二三", LinkedItemIndexes = new List<int> { 7 } };
            var original2 = new S.ItemsChanged
            {
                Success = true,
                Links = new List<CellLinkInfo>
                {
                    new CellLinkInfo { GridType = GridType.Inventory, Slot = 3, Count = 99 }
                }
            };
            var original3 = new G.Ping();

            byte[] streamBytes;
            using (MemoryStream ms = new MemoryStream())
            {
                ms.Write(PacketCodec.SerializeFrameToArray(original1));
                ms.Write(PacketCodec.SerializeFrameToArray(original2));
                ms.Write(PacketCodec.SerializeFrameToArray(original3));
                streamBytes = ms.ToArray();
            }

            // 1. Feed 1 byte at a time through a System.IO.Pipelines.Pipe
            var pipe = new Pipe();
            Task writerTask = Task.Run(async () =>
            {
                foreach (byte b in streamBytes)
                {
                    await pipe.Writer.WriteAsync(new ReadOnlyMemory<byte>(new[] { b }));
                    await pipe.Writer.FlushAsync();
                }
                await pipe.Writer.CompleteAsync();
            });

            List<Packet> parsed = new List<Packet>();
            while (true)
            {
                ReadResult result = await pipe.Reader.ReadAsync();
                ReadOnlySequence<byte> buffer = result.Buffer;

                while (PacketCodec.TryReadFrame(ref buffer, PacketCodec.DefaultMaxPacketSize, out Packet pkt, out _))
                    parsed.Add(pkt);

                pipe.Reader.AdvanceTo(buffer.Start, buffer.End);
                if (result.IsCompleted) break;
            }
            await pipe.Reader.CompleteAsync();
            await writerTask;

            Assert.Equal(3, parsed.Count);
            Assert.Equal("Hello Pipelines 一二三", Assert.IsType<C.Chat>(parsed[0]).Text);
            Assert.True(Assert.IsType<S.ItemsChanged>(parsed[1]).Success);
            Assert.IsType<G.Ping>(parsed[2]);

            // 2. Also verify coalesced burst of 60 frames in one ReadOnlySequence
            ArrayBufferWriter<byte> burst = new ArrayBufferWriter<byte>(4096);
            for (int i = 0; i < 60; i++)
                PacketCodec.WriteFrame(burst, new G.PingResponse { Ping = i });

            ReadOnlySequence<byte> burstSeq = new ReadOnlySequence<byte>(burst.WrittenMemory);
            int burstCount = 0;
            while (PacketCodec.TryReadFrame(ref burstSeq, PacketCodec.DefaultMaxPacketSize, out Packet pkt, out _))
            {
                Assert.Equal(burstCount, Assert.IsType<G.PingResponse>(pkt).Ping);
                burstCount++;
            }
            Assert.Equal(60, burstCount);
            Assert.Equal(0, burstSeq.Length);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(0)]
        [InlineData(5)]
        [InlineData(PacketCodec.DefaultMaxPacketSize + 1)]
        [InlineData(int.MaxValue)]
        public void TryReadFrame_RejectsMalformedLengthHeader(int badLength)
        {
            byte[] bytes = new byte[12];
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(0, 4), badLength);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(4, 2), (ushort)PacketOpcode.G_Ping);

            ReadOnlySequence<byte> seq = new ReadOnlySequence<byte>(bytes);
            Assert.Throws<InvalidDataException>(() =>
                PacketCodec.TryReadFrame(ref seq, PacketCodec.DefaultMaxPacketSize, out _, out _));
        }

        [Theory]
        [InlineData((ushort)0)]
        [InlineData((ushort)999)]
        [InlineData((ushort)1999)]
        [InlineData((ushort)65535)]
        public void TryReadFrame_RejectsUnknownOpcode(ushort unknownOpcode)
        {
            byte[] bytes = new byte[PacketCodec.HeaderSize];
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(0, 4), PacketCodec.HeaderSize);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(4, 2), unknownOpcode);

            ReadOnlySequence<byte> seq = new ReadOnlySequence<byte>(bytes);
            Assert.Throws<InvalidDataException>(() =>
                PacketCodec.TryReadFrame(ref seq, PacketCodec.DefaultMaxPacketSize, out _, out _));
        }

        [Fact]
        public void TryReadFrame_RejectsTruncatedOrCorruptPayload()
        {
            // 1. Null-object marker (0xFF) is not a valid frame payload
            byte[] nullFrame = new byte[PacketCodec.HeaderSize + 1];
            BinaryPrimitives.WriteInt32LittleEndian(nullFrame.AsSpan(0, 4), nullFrame.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(nullFrame.AsSpan(4, 2), (ushort)PacketOpcode.C_Chat);
            nullFrame[PacketCodec.HeaderSize] = 0xFF;

            ReadOnlySequence<byte> nullSeq = new ReadOnlySequence<byte>(nullFrame);
            Assert.Throws<InvalidDataException>(() =>
                PacketCodec.TryReadFrame(ref nullSeq, PacketCodec.DefaultMaxPacketSize, out _, out _));

            // 2. Truncated member payload (claims 2 members and string length 200 inside 5 bytes)
            byte[] truncated = new byte[PacketCodec.HeaderSize + 5];
            BinaryPrimitives.WriteInt32LittleEndian(truncated.AsSpan(0, 4), truncated.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(truncated.AsSpan(4, 2), (ushort)PacketOpcode.C_Chat);
            truncated[PacketCodec.HeaderSize] = 2; // member count
            BinaryPrimitives.WriteInt32LittleEndian(truncated.AsSpan(PacketCodec.HeaderSize + 1, 4), 200);

            ReadOnlySequence<byte> truncSeq = new ReadOnlySequence<byte>(truncated);
            Assert.Throws<MemoryPackSerializationException>(() =>
                PacketCodec.TryReadFrame(ref truncSeq, PacketCodec.DefaultMaxPacketSize, out _, out _));
        }
    }
}

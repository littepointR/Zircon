using Library.Network;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Zircon.UnitTests
{
    public class PacketOpcodeTests
    {
        [Fact]
        public void AllPacketSubclassesHaveUniqueExplicitOpcodesAndBijection()
        {
            List<Type> packetTypes = typeof(Packet).Assembly
                .GetTypes()
                .Where(t => t.BaseType == typeof(Packet))
                .ToList();

            Assert.Equal(389, packetTypes.Count);

            PacketOpcode[] enumValues = Enum.GetValues<PacketOpcode>()
                .Where(op => op != PacketOpcode.None)
                .ToArray();

            Assert.Equal(packetTypes.Count, enumValues.Length);
            Assert.Equal(packetTypes.Count, PacketCodec.AllOpcodes.Count);

            HashSet<ushort> numericIds = new HashSet<ushort>();
            foreach (PacketOpcode opcode in enumValues)
            {
                Assert.True(numericIds.Add((ushort)opcode), $"Duplicate numeric opcode {(ushort)opcode} for {opcode}");
                Assert.True(PacketCodec.IsValidOpcode(opcode), $"IsValidOpcode returned false for {opcode}");
            }

            foreach (Type packetType in packetTypes)
            {
                Packet instance = (Packet)Activator.CreateInstance(packetType)!;
                Assert.NotEqual(PacketOpcode.None, instance.Opcode);
                Assert.True(PacketCodec.AllOpcodes.TryGetValue(instance.Opcode, out Type registeredType),
                    $"Missing PacketCodec.AllOpcodes mapping for {packetType.FullName}");
                Assert.Equal(packetType, registeredType);

                ushort id = (ushort)instance.Opcode;
                if (packetType.Namespace == "Library.Network.GeneralPackets")
                    Assert.InRange(id, (ushort)1, (ushort)99);
                else if (packetType.Namespace == "Library.Network.ClientPackets")
                    Assert.InRange(id, (ushort)1000, (ushort)1999);
                else if (packetType.Namespace == "Library.Network.ServerPackets")
                    Assert.InRange(id, (ushort)2000, (ushort)2999);
                else
                    Assert.Fail($"Unexpected namespace {packetType.Namespace}");
            }
        }
    }
}

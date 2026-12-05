using Library;
using Library.Network;
using Library.SystemModels;
using MemoryPack;
using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;
using S = Library.Network.ServerPackets;

namespace Zircon.UnitTests
{
    public class PacketRoundTripTests
    {
        [Fact]
        public void All389Packets_RoundTripWithDeepEquality()
        {
            List<Type> packetTypes = typeof(Packet).Assembly
                .GetTypes()
                .Where(t => t.BaseType == typeof(Packet))
                .OrderBy(t => t.Namespace)
                .ThenBy(t => t.Name)
                .ToList();

            Assert.Equal(389, packetTypes.Count);

            ArrayBufferWriter<byte> writer = new ArrayBufferWriter<byte>(4096);
            int seed = 1;

            foreach (Type packetType in packetTypes)
            {
                Packet original = (Packet)CreatePopulatedInstance(packetType, ref seed, depth: 0)!;
                writer.Clear();

                int frameLength = PacketCodec.WriteFrame(writer, original);
                Assert.True(frameLength >= PacketCodec.HeaderSize);
                Assert.Equal(frameLength, writer.WrittenCount);
                Assert.Equal(frameLength, original.Length);

                ReadOnlySequence<byte> seq = new ReadOnlySequence<byte>(writer.WrittenMemory);
                bool ok = PacketCodec.TryReadFrame(ref seq, PacketCodec.DefaultMaxPacketSize, out Packet decoded, out int readLength);

                Assert.True(ok, $"Failed to decode {packetType.FullName}");
                Assert.Equal(frameLength, readLength);
                Assert.Equal(0, seq.Length);
                Assert.NotNull(decoded);
                Assert.Equal(packetType, decoded!.GetType());
                Assert.Equal(original.Opcode, decoded.Opcode);
                Assert.Equal(frameLength, decoded.Length);

                AssertDeepEqual(original, decoded, packetType.Name);
            }
        }

        [Fact]
        public void DeserializationCallbacks_RunSafelyWithoutAndWithGlobals()
        {
            DateTime before = Time.Now;
            var conquest = new S.GuildConquestDate
            {
                Index = 42,
                WarTime = TimeSpan.FromMinutes(30)
            };

            ArrayBufferWriter<byte> writer = new ArrayBufferWriter<byte>(128);
            PacketCodec.WriteFrame(writer, conquest);
            ReadOnlySequence<byte> seq = new ReadOnlySequence<byte>(writer.WrittenMemory);
            Assert.True(PacketCodec.TryReadFrame(ref seq, PacketCodec.DefaultMaxPacketSize, out Packet decodedPkt, out _));

            var decodedConquest = Assert.IsType<S.GuildConquestDate>(decodedPkt);
            Assert.Equal(42, decodedConquest.Index);
            Assert.Equal(TimeSpan.FromMinutes(30), decodedConquest.WarTime);
            Assert.InRange(decodedConquest.WarDate, before.AddMinutes(29), Time.Now.AddMinutes(31));

            // Also verify GuildConquestDate with TimeSpan.MinValue
            writer.Clear();
            PacketCodec.WriteFrame(writer, new S.GuildConquestDate { Index = 7, WarTime = TimeSpan.MinValue });
            seq = new ReadOnlySequence<byte>(writer.WrittenMemory);
            Assert.True(PacketCodec.TryReadFrame(ref seq, PacketCodec.DefaultMaxPacketSize, out decodedPkt, out _));
            Assert.Equal(DateTime.MinValue, Assert.IsType<S.GuildConquestDate>(decodedPkt).WarDate);

            // ClientRefineInfo.Complete should populate RetrieveTime without requiring Globals
            var refine = new ClientRefineInfo { Index = 9, ReadyDuration = TimeSpan.FromSeconds(45) };
            writer.Clear();
            PacketCodec.WriteFrame(writer, new S.RefineList { List = new List<ClientRefineInfo> { refine } });
            seq = new ReadOnlySequence<byte>(writer.WrittenMemory);
            Assert.True(PacketCodec.TryReadFrame(ref seq, PacketCodec.DefaultMaxPacketSize, out decodedPkt, out _));
            var decodedRefine = Assert.IsType<S.RefineList>(decodedPkt);
            Assert.NotNull(decodedRefine.List);
            Assert.Single(decodedRefine.List);
            Assert.True(decodedRefine.List[0].RetrieveTime > DateTime.MinValue);

            // ClientUserItem.Complete resolves ItemInfo safely even when ItemInfoList is null
            var originalItemList = Globals.ItemInfoList;
            try
            {
                Globals.ItemInfoList = null;
                var itemPkt = new S.ItemsGained
                {
                    Items = new List<ClientUserItem>
                    {
                        new ClientUserItem
                        {
                            Index = 100,
                            InfoIndex = 55,
                            AddedStats = new Stats { [Stat.MaxDC] = 12 },
                            Sockets = new List<ClientUserItemSocket>
                            {
                                new ClientUserItemSocket { Slot = 0, Gem = new ClientUserItem { InfoIndex = 88 } }
                            }
                        }
                    }
                };
                writer.Clear();
                PacketCodec.WriteFrame(writer, itemPkt);
                seq = new ReadOnlySequence<byte>(writer.WrittenMemory);
                Assert.True(PacketCodec.TryReadFrame(ref seq, PacketCodec.DefaultMaxPacketSize, out decodedPkt, out _));
                var decodedItems = Assert.IsType<S.ItemsGained>(decodedPkt);
                Assert.Single(decodedItems.Items);
                Assert.Null(decodedItems.Items[0].Info);
                Assert.Equal(12, decodedItems.Items[0].AddedStats[Stat.MaxDC]);
                Assert.Single(decodedItems.Items[0].Sockets);
                Assert.Equal(88, decodedItems.Items[0].Sockets[0].Gem.InfoIndex);
            }
            finally
            {
                Globals.ItemInfoList = originalItemList;
            }
        }

        [Fact]
        public void NetworkLayerHasZeroReflectionSerializationOrDispatch()
        {
            string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
            string[] checkedFiles =
            {
                Path.Combine(repoRoot, "LibraryCore", "Network", "Packet.cs"),
                Path.Combine(repoRoot, "LibraryCore", "Network", "PacketCodec.cs"),
                Path.Combine(repoRoot, "LibraryCore", "Network", "BaseConnection.cs"),
                Path.Combine(repoRoot, "ServerLibrary", "Envir", "SConnection.Dispatch.cs"),
                Path.Combine(repoRoot, "Client", "Envir", "CConnection.Dispatch.cs"),
            };

            foreach (string file in checkedFiles)
            {
                Assert.True(File.Exists(file), $"Missing expected file {file}");
                string content = File.ReadAllText(file);
                Assert.DoesNotContain("System.Reflection", content);
                Assert.DoesNotContain("GetProperties(", content);
                Assert.DoesNotContain("GetMethod(", content);
                Assert.DoesNotContain("Activator.CreateInstance", content);
            }
        }

        private static object CreatePopulatedInstance(Type type, ref int seed, int depth)
        {
            if (type == typeof(bool)) return (seed++ % 2) == 1;
            if (type == typeof(byte)) return (byte)((seed++ % 200) + 1);
            if (type == typeof(sbyte)) return (sbyte)((seed++ % 100) + 1);
            if (type == typeof(short)) return (short)(seed++ + 10);
            if (type == typeof(ushort)) return (ushort)(seed++ + 20);
            if (type == typeof(int)) return seed++ + 100;
            if (type == typeof(uint)) return (uint)(seed++ + 1000);
            if (type == typeof(long)) return (long)(seed++ + 10000);
            if (type == typeof(ulong)) return (ulong)(seed++ + 20000);
            if (type == typeof(float)) return (float)seed++ + 0.5f;
            if (type == typeof(double)) return (double)seed++ + 0.25d;
            if (type == typeof(decimal)) return (decimal)seed++ + 0.125m;
            if (type == typeof(char)) return (char)('A' + (seed++ % 26));
            if (type == typeof(string)) return $"val_{seed++}";
            if (type == typeof(DateTime)) return new DateTime(2026, 12, 6, 1, 2, (seed++ % 59), DateTimeKind.Utc);
            if (type == typeof(TimeSpan)) return TimeSpan.FromMilliseconds(123 + seed++);
            if (type == typeof(Point)) return new Point(seed++, seed++ + 5);
            if (type == typeof(Size)) return new Size(seed++ + 10, seed++ + 20);
            if (type == typeof(Color)) return Color.FromArgb(255, (seed++ * 17) & 0xFF, (seed * 31) & 0xFF, (seed * 47) & 0xFF);
            if (type == typeof(byte[])) return new byte[] { (byte)(seed++ & 0xFF), 0x5A, 0xA5 };

            if (type.IsEnum)
            {
                Array values = Enum.GetValues(type);
                return values.GetValue(seed++ % values.Length)!;
            }

            if (type.IsGenericType)
            {
                Type def = type.GetGenericTypeDefinition();
                if (def == typeof(List<>))
                {
                    IList list = (IList)Activator.CreateInstance(type)!;
                    Type elemType = type.GetGenericArguments()[0];
                    if (depth < 2)
                    {
                        list.Add(CreatePopulatedInstance(elemType, ref seed, depth + 1));
                    }
                    return list;
                }

                if (def == typeof(Dictionary<,>) || def == typeof(SortedDictionary<,>))
                {
                    IDictionary dict = (IDictionary)Activator.CreateInstance(type)!;
                    Type[] args = type.GetGenericArguments();
                    if (depth < 2)
                    {
                        object key = CreatePopulatedInstance(args[0], ref seed, depth + 1)!;
                        object val = CreatePopulatedInstance(args[1], ref seed, depth + 1);
                        dict[key] = val;
                    }
                    return dict;
                }
            }

            if (type.IsClass)
            {
                if (depth >= 3)
                    return null;

                object instance = Activator.CreateInstance(type)!;
                foreach (PropertyInfo prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (prop.GetIndexParameters().Length > 0) continue;
                    if (prop.SetMethod == null || !prop.SetMethod.IsPublic) continue;
                    if (prop.GetCustomAttribute<MemoryPackIgnoreAttribute>() != null) continue;

                    // Prevent infinite recursion on ClientUserItem -> ClientUserItemSocket -> Gem (ClientUserItem)
                    if (prop.PropertyType == typeof(ClientUserItem) && depth >= 2)
                        continue;

                    object value = CreatePopulatedInstance(prop.PropertyType, ref seed, depth + 1);
                    prop.SetValue(instance, value);
                }
                return instance;
            }

            throw new InvalidOperationException($"Unsupported test fixture type: {type.FullName}");
        }

        private static void AssertDeepEqual(object expected, object actual, string path)
        {
            if (expected == null && actual == null) return;
            Assert.NotNull(expected);
            Assert.NotNull(actual);

            Type type = expected!.GetType();
            Assert.Equal(type, actual!.GetType());

            if (type == typeof(Color))
            {
                Assert.Equal(((Color)expected).ToArgb(), ((Color)actual).ToArgb());
                return;
            }

            if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) ||
                type == typeof(DateTime) || type == typeof(TimeSpan) || type == typeof(Point) || type == typeof(Size))
            {
                Assert.Equal(expected, actual);
                return;
            }

            if (type == typeof(byte[]))
            {
                Assert.Equal((byte[])expected, (byte[])actual);
                return;
            }

            if (expected is IList expList && actual is IList actList)
            {
                Assert.Equal(expList.Count, actList.Count);
                for (int i = 0; i < expList.Count; i++)
                    AssertDeepEqual(expList[i], actList[i], $"{path}[{i}]");
                return;
            }

            if (expected is IDictionary expDict && actual is IDictionary actDict)
            {
                Assert.Equal(expDict.Count, actDict.Count);
                foreach (object key in expDict.Keys)
                {
                    Assert.True(actDict.Contains(key), $"{path} missing key {key}");
                    AssertDeepEqual(expDict[key], actDict[key], $"{path}[{key}]");
                }
                return;
            }

            foreach (PropertyInfo prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.GetIndexParameters().Length > 0) continue;
                if (prop.SetMethod == null || !prop.SetMethod.IsPublic) continue;
                if (prop.GetCustomAttribute<MemoryPackIgnoreAttribute>() != null) continue;

                AssertDeepEqual(prop.GetValue(expected), prop.GetValue(actual), $"{path}.{prop.Name}");
            }
        }
    }
}

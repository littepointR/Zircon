using MemoryPack;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Library.Network
{
    public sealed class ColorFormatter : MemoryPackFormatter<Color>
    {
        public override void Serialize<TBufferWriter>(ref MemoryPackWriter<TBufferWriter> writer, scoped ref Color value)
        {
            writer.WriteUnmanaged(value.ToArgb());
        }

        public override void Deserialize(ref MemoryPackReader reader, scoped ref Color value)
        {
            reader.ReadUnmanaged(out int argb);
            value = Color.FromArgb(argb);
        }
    }

    public static class MemoryPackFormatters
    {
        private static int _registered;

#pragma warning disable CA2255
        [ModuleInitializer]
        public static void Initialize()
        {
            EnsureRegistered();
        }
#pragma warning restore CA2255

        public static void EnsureRegistered()
        {
            if (Interlocked.Exchange(ref _registered, 1) != 0)
                return;

            if (!MemoryPackFormatterProvider.IsRegistered<Color>())
                MemoryPackFormatterProvider.Register(new ColorFormatter());
        }
    }
}

using NLayer;
using NVorbis;
using Silk.NET.OpenAL;
using System;
using System.IO;
using System.Text;

namespace Client.Envir
{
    internal readonly record struct DecodedAudio(byte[] PcmData, BufferFormat Format, int SampleRate);

    internal static class AudioDecoder
    {
        public static DecodedAudio? Decode(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return null;

            string extension = Path.GetExtension(filePath);

            if (string.Equals(extension, ".ogg", StringComparison.OrdinalIgnoreCase))
                return DecodeVorbis(filePath);

            if (string.Equals(extension, ".mp3", StringComparison.OrdinalIgnoreCase))
                return DecodeMp3(filePath);

            return DecodeWave(filePath);
        }

        private static DecodedAudio? DecodeVorbis(string filePath)
        {
            using VorbisReader reader = new VorbisReader(filePath);
            int channels = reader.Channels;
            int sampleRate = reader.SampleRate;
            if (channels <= 0 || sampleRate <= 0)
                return null;

            float[] readBuffer = new float[4096 * channels];
            using MemoryStream output = new MemoryStream();

            int samplesRead;
            while ((samplesRead = reader.ReadSamples(readBuffer, 0, readBuffer.Length)) > 0)
            {
                WriteFloatSamplesAsPcm16(output, readBuffer.AsSpan(0, samplesRead), channels);
            }

            if (output.Length == 0)
                return null;

            BufferFormat format = channels == 1 ? BufferFormat.Mono16 : BufferFormat.Stereo16;
            return new DecodedAudio(output.ToArray(), format, sampleRate);
        }

        private static DecodedAudio? DecodeMp3(string filePath)
        {
            using MpegFile mpeg = new MpegFile(filePath);
            int channels = mpeg.Channels;
            int sampleRate = mpeg.SampleRate;
            if (channels <= 0 || sampleRate <= 0)
                return null;

            float[] readBuffer = new float[4096 * channels];
            using MemoryStream output = new MemoryStream();

            int samplesRead;
            while ((samplesRead = mpeg.ReadSamples(readBuffer, 0, readBuffer.Length)) > 0)
            {
                WriteFloatSamplesAsPcm16(output, readBuffer.AsSpan(0, samplesRead), channels);
            }

            if (output.Length == 0)
                return null;

            BufferFormat format = channels == 1 ? BufferFormat.Mono16 : BufferFormat.Stereo16;
            return new DecodedAudio(output.ToArray(), format, sampleRate);
        }

        private static DecodedAudio? DecodeWave(string filePath)
        {
            using FileStream stream = File.OpenRead(filePath);
            using BinaryReader reader = new BinaryReader(stream, Encoding.ASCII, leaveOpen: false);

            if (stream.Length < 12)
                return null;

            string riff = new string(reader.ReadChars(4));
            reader.ReadUInt32();
            string wave = new string(reader.ReadChars(4));

            if (!string.Equals(riff, "RIFF", StringComparison.Ordinal) ||
                !string.Equals(wave, "WAVE", StringComparison.Ordinal))
                return null;

            ushort audioFormat = 0;
            ushort channels = 0;
            int sampleRate = 0;
            ushort bitsPerSample = 0;
            bool hasFormat = false;
            byte[] data = null;

            while (stream.Position + 8 <= stream.Length)
            {
                string chunkId = new string(reader.ReadChars(4));
                uint chunkSize = reader.ReadUInt32();
                long remaining = stream.Length - stream.Position;
                long safeSize = Math.Min(chunkSize, remaining);
                long nextChunkPosition = Math.Min(stream.Length, stream.Position + safeSize + (chunkSize & 1));

                if (string.Equals(chunkId, "fmt ", StringComparison.Ordinal) && safeSize >= 16)
                {
                    audioFormat = reader.ReadUInt16();
                    channels = reader.ReadUInt16();
                    sampleRate = reader.ReadInt32();
                    reader.ReadUInt32();
                    reader.ReadUInt16();
                    bitsPerSample = reader.ReadUInt16();

                    if (audioFormat == 0xFFFE && safeSize >= 40)
                    {
                        reader.ReadBytes(8); // cbSize + validBitsPerSample + channelMask
                        audioFormat = reader.ReadUInt16();
                    }

                    hasFormat = true;
                }
                else if (string.Equals(chunkId, "data", StringComparison.Ordinal))
                {
                    data = reader.ReadBytes((int)Math.Min(safeSize, int.MaxValue));
                }

                if (hasFormat && data != null)
                    break;

                stream.Position = nextChunkPosition;
            }

            if (!hasFormat || data == null || data.Length == 0 || channels == 0 || sampleRate <= 0)
                return null;

            return ConvertWavePayload(data, audioFormat, channels, sampleRate, bitsPerSample);
        }

        private static DecodedAudio? ConvertWavePayload(byte[] data, ushort audioFormat, ushort channels, int sampleRate, ushort bitsPerSample)
        {
            if (audioFormat == 1)
            {
                if (bitsPerSample == 8 && channels <= 2)
                {
                    return new DecodedAudio(data, channels == 1 ? BufferFormat.Mono8 : BufferFormat.Stereo8, sampleRate);
                }

                if (bitsPerSample == 16 && channels <= 2)
                {
                    int alignedLength = data.Length - (data.Length % (2 * channels));
                    if (alignedLength <= 0) return null;
                    if (alignedLength != data.Length)
                        Array.Resize(ref data, alignedLength);

                    return new DecodedAudio(data, channels == 1 ? BufferFormat.Mono16 : BufferFormat.Stereo16, sampleRate);
                }

                return ConvertPcmToPcm16(data, channels, sampleRate, bitsPerSample);
            }

            if (audioFormat == 3)
            {
                return ConvertFloatToPcm16(data, channels, sampleRate, bitsPerSample);
            }

            return null;
        }

        private static DecodedAudio? ConvertPcmToPcm16(byte[] data, int channels, int sampleRate, int bitsPerSample)
        {
            int bytesPerSample = bitsPerSample / 8;
            if (bytesPerSample <= 0 || (bitsPerSample != 8 && bitsPerSample != 16 && bitsPerSample != 24 && bitsPerSample != 32))
                return null;

            int frameStride = bytesPerSample * channels;
            int frameCount = data.Length / frameStride;
            if (frameCount <= 0)
                return null;

            int outChannels = channels == 1 ? 1 : 2;
            byte[] pcm16 = new byte[frameCount * outChannels * 2];

            for (int f = 0; f < frameCount; f++)
            {
                int frameOffset = f * frameStride;
                for (int ch = 0; ch < outChannels; ch++)
                {
                    short sample;
                    if (ch < channels)
                        sample = ReadPcmSampleAsInt16(data, frameOffset + ch * bytesPerSample, bitsPerSample);
                    else
                        sample = 0;

                    if (channels > 2 && outChannels == 2 && ch == 1)
                    {
                        int sum = sample;
                        for (int extra = 2; extra < channels; extra++)
                            sum += ReadPcmSampleAsInt16(data, frameOffset + extra * bytesPerSample, bitsPerSample);
                        sample = (short)Math.Clamp(sum / (channels - 1), short.MinValue, short.MaxValue);
                    }

                    int outOffset = (f * outChannels + ch) * 2;
                    pcm16[outOffset] = (byte)(sample & 0xFF);
                    pcm16[outOffset + 1] = (byte)((sample >> 8) & 0xFF);
                }
            }

            return new DecodedAudio(pcm16, outChannels == 1 ? BufferFormat.Mono16 : BufferFormat.Stereo16, sampleRate);
        }

        private static short ReadPcmSampleAsInt16(byte[] data, int offset, int bitsPerSample)
        {
            switch (bitsPerSample)
            {
                case 8:
                    return (short)((data[offset] - 128) << 8);
                case 16:
                    return (short)(data[offset] | (data[offset + 1] << 8));
                case 24:
                    return (short)(data[offset + 1] | (data[offset + 2] << 8));
                case 32:
                    int val = data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24);
                    return (short)(val >> 16);
                default:
                    return 0;
            }
        }

        private static DecodedAudio? ConvertFloatToPcm16(byte[] data, int channels, int sampleRate, int bitsPerSample)
        {
            if (bitsPerSample != 32 && bitsPerSample != 64)
                return null;

            int bytesPerSample = bitsPerSample / 8;
            int frameStride = bytesPerSample * channels;
            int frameCount = data.Length / frameStride;
            if (frameCount <= 0)
                return null;

            int outChannels = channels == 1 ? 1 : 2;
            byte[] pcm16 = new byte[frameCount * outChannels * 2];

            for (int f = 0; f < frameCount; f++)
            {
                int frameOffset = f * frameStride;
                for (int ch = 0; ch < outChannels; ch++)
                {
                    float sample = bitsPerSample == 32
                        ? BitConverter.ToSingle(data, frameOffset + ch * 4)
                        : (float)BitConverter.ToDouble(data, frameOffset + ch * 8);

                    short pcmSample = FloatToInt16(sample);
                    int outOffset = (f * outChannels + ch) * 2;
                    pcm16[outOffset] = (byte)(pcmSample & 0xFF);
                    pcm16[outOffset + 1] = (byte)((pcmSample >> 8) & 0xFF);
                }
            }

            return new DecodedAudio(pcm16, outChannels == 1 ? BufferFormat.Mono16 : BufferFormat.Stereo16, sampleRate);
        }

        private static void WriteFloatSamplesAsPcm16(Stream output, ReadOnlySpan<float> samples, int channels)
        {
            if (channels <= 2)
            {
                byte[] bytes = new byte[samples.Length * 2];
                for (int i = 0; i < samples.Length; i++)
                {
                    short pcm = FloatToInt16(samples[i]);
                    bytes[i * 2] = (byte)(pcm & 0xFF);
                    bytes[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
                }
                output.Write(bytes, 0, bytes.Length);
                return;
            }

            int frames = samples.Length / channels;
            byte[] stereoBytes = new byte[frames * 4];
            for (int f = 0; f < frames; f++)
            {
                int srcBase = f * channels;
                short left = FloatToInt16(samples[srcBase]);
                short right = FloatToInt16(samples[srcBase + 1]);
                int dstBase = f * 4;
                stereoBytes[dstBase] = (byte)(left & 0xFF);
                stereoBytes[dstBase + 1] = (byte)((left >> 8) & 0xFF);
                stereoBytes[dstBase + 2] = (byte)(right & 0xFF);
                stereoBytes[dstBase + 3] = (byte)((right >> 8) & 0xFF);
            }
            output.Write(stereoBytes, 0, stereoBytes.Length);
        }

        private static short FloatToInt16(float sample)
        {
            if (float.IsNaN(sample) || float.IsInfinity(sample))
                return 0;

            float clamped = Math.Clamp(sample, -1f, 1f);
            return (short)Math.Clamp(MathF.Round(clamped * 32767f), short.MinValue, short.MaxValue);
        }
    }
}

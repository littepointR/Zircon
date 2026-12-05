using Shared.Rendering;
using Silk.NET.OpenAL;
using System;
using System.Collections.Generic;
using System.IO;

namespace Client.Envir
{
    public sealed unsafe class DXSound : ISoundCacheItem
    {
        public string FileName { get; set; }

        private uint _bufferId;
        private readonly List<uint> _sourceIds = new List<uint>();

        public DateTime ExpireTime { get; set; }
        public bool Loop { get; set; }

        public SoundType SoundType { get; set; }

        public float Gain { get; set; }

        public DXSound(string fileName, SoundType type)
        {
            FileName = fileName;
            SoundType = type;

            Gain = DXSoundManager.GetGain(SoundType);
        }

        public void Play()
        {
            if (!DXSoundManager.IsReady)
                return;

            lock (DXSoundManager.SyncRoot)
            {
                if (!DXSoundManager.IsReady)
                    return;

                AL al = DXSoundManager.Al;

                if (_bufferId == 0)
                {
                    string soundFileName = GetResolvedFileName();
                    if (soundFileName == null)
                        return;

                    DecodedAudio? decoded = AudioDecoder.Decode(soundFileName);
                    if (decoded == null || decoded.Value.PcmData.Length == 0)
                        return;

                    al.GetError();
                    _bufferId = al.GenBuffer();
                    fixed (byte* ptr = decoded.Value.PcmData)
                    {
                        al.BufferData(_bufferId, decoded.Value.Format, ptr, decoded.Value.PcmData.Length, decoded.Value.SampleRate);
                    }

                    if (al.GetError() != AudioError.NoError)
                    {
                        if (_bufferId != 0)
                        {
                            al.DeleteBuffer(_bufferId);
                            _bufferId = 0;
                        }
                        return;
                    }

                    RenderingPipelineManager.RegisterSoundCache(this);
                }

                if (_sourceIds.Count == 0)
                {
                    CreateSource(al);
                }

                if (Loop)
                {
                    uint source = _sourceIds[0];
                    al.SetSourceProperty(source, SourceBoolean.Looping, true);
                    al.SetSourceProperty(source, SourceFloat.Gain, Gain);

                    if (!IsSourcePlaying(al, source))
                    {
                        al.SourcePlay(source);
                    }

                    ExpireTime = DateTime.MaxValue;
                    return;
                }

                ExpireTime = CEnvir.Now + Config.CacheDuration;

                for (int i = _sourceIds.Count - 1; i >= 0; i--)
                {
                    uint source = _sourceIds[i];
                    if (IsSourcePlaying(al, source))
                        continue;

                    al.SetSourceProperty(source, SourceBoolean.Looping, false);
                    al.SetSourceProperty(source, SourceFloat.Gain, Gain);
                    al.SourcePlay(source);
                    return;
                }

                if (_sourceIds.Count >= Math.Max(1, Config.SoundOverLap))
                    return;

                uint newSource = CreateSource(al);
                al.SourcePlay(newSource);
            }
        }

        public void Stop()
        {
            lock (DXSoundManager.SyncRoot)
            {
                if (Loop)
                {
                    ExpireTime = CEnvir.Now + Config.CacheDuration;
                }

                if (!DXSoundManager.IsReady)
                    return;

                AL al = DXSoundManager.Al;
                for (int i = _sourceIds.Count - 1; i >= 0; i--)
                {
                    uint source = _sourceIds[i];
                    al.SourceStop(source);
                    al.SourceRewind(source);
                }
            }
        }

        private uint CreateSource(AL al)
        {
            uint source = al.GenSource();
            al.SetSourceProperty(source, SourceInteger.Buffer, _bufferId);
            al.SetSourceProperty(source, SourceFloat.Gain, Gain);
            al.SetSourceProperty(source, SourceBoolean.Looping, Loop);
            _sourceIds.Add(source);
            return source;
        }

        public void DisposeSoundBuffer()
        {
            lock (DXSoundManager.SyncRoot)
            {
                if (DXSoundManager.IsReady)
                {
                    AL al = DXSoundManager.Al;
                    for (int i = _sourceIds.Count - 1; i >= 0; i--)
                    {
                        uint source = _sourceIds[i];
                        al.SourceStop(source);
                        al.SetSourceProperty(source, SourceInteger.Buffer, 0);
                        al.DeleteSource(source);
                    }

                    if (_bufferId != 0)
                    {
                        al.DeleteBuffer(_bufferId);
                    }
                }

                _sourceIds.Clear();
                _bufferId = 0;

                RenderingPipelineManager.UnregisterSoundCache(this);
                ExpireTime = DateTime.MinValue;
            }
        }

        public void SetVolume()
        {
            lock (DXSoundManager.SyncRoot)
            {
                Gain = DXSoundManager.GetGain(SoundType);

                if (!DXSoundManager.IsReady)
                    return;

                AL al = DXSoundManager.Al;
                for (int i = _sourceIds.Count - 1; i >= 0; i--)
                {
                    al.SetSourceProperty(_sourceIds[i], SourceFloat.Gain, Gain);
                }
            }
        }

        public void UpdateFlags()
        {
            // OpenAL controls focus muting globally via listener gain in DXSoundManager.UpdateListenerGain().
        }

        private static bool IsSourcePlaying(AL al, uint source)
        {
            al.GetSourceProperty(source, GetSourceInteger.SourceState, out int state);
            return (SourceState)state == SourceState.Playing;
        }

        private string GetResolvedFileName()
        {
            if (File.Exists(FileName))
            {
                return FileName;
            }

            string oggFileName = Path.ChangeExtension(FileName, ".ogg");

            if (File.Exists(oggFileName))
            {
                return oggFileName;
            }

            return null;
        }
    }
}

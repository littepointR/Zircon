using Library;
using Server.Models;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace Server.Runtime
{
    public sealed class MapSpatialIndex
    {
        private sealed class SpatialChunk
        {
            public readonly List<MapObject> Objects = new List<MapObject>(16);
            public readonly List<PlayerObject> Players = new List<PlayerObject>(8);
        }

        private readonly object _sync = new object();
        private readonly Dictionary<(int Cx, int Cy), SpatialChunk> _chunks = new Dictionary<(int, int), SpatialChunk>();
        private readonly Dictionary<MapObject, (int Cx, int Cy)> _objectChunks = new Dictionary<MapObject, (int, int)>();

        [ThreadStatic]
        private static List<MapObject> _scratchObjects;

        [ThreadStatic]
        private static List<PlayerObject> _scratchPlayers;

        public int MapWidth { get; }
        public int MapHeight { get; }
        public int ChunkSize { get; }

        public int TotalObjectCount
        {
            get
            {
                lock (_sync)
                    return _objectChunks.Count;
            }
        }

        public int TotalPlayerCount
        {
            get
            {
                lock (_sync)
                {
                    int total = 0;
                    foreach (SpatialChunk chunk in _chunks.Values)
                        total += chunk.Players.Count;
                    return total;
                }
            }
        }

        public int ActiveChunkCount
        {
            get
            {
                lock (_sync)
                    return _chunks.Count;
            }
        }

        public MapSpatialIndex(int mapWidth, int mapHeight, int chunkSize = 20)
        {
            MapWidth = Math.Max(1, mapWidth);
            MapHeight = Math.Max(1, mapHeight);
            ChunkSize = Math.Max(16, chunkSize);
        }

        public void Add(MapObject ob, Point location)
        {
            if (ob == null) return;

            (int Cx, int Cy) key = ToChunk(location);
            lock (_sync)
            {
                if (_objectChunks.TryGetValue(ob, out (int Cx, int Cy) existing))
                {
                    if (existing == key) return;
                    RemoveFromChunkNoLock(ob, existing);
                }

                AddToChunkNoLock(ob, key);
            }
        }

        public void Remove(MapObject ob, Point location)
        {
            if (ob == null) return;

            lock (_sync)
            {
                if (!_objectChunks.TryGetValue(ob, out (int Cx, int Cy) key))
                    key = ToChunk(location);

                RemoveFromChunkNoLock(ob, key);
            }
        }

        public void Move(MapObject ob, Point oldLocation, Point newLocation)
        {
            if (ob == null) return;

            (int Cx, int Cy) newKey = ToChunk(newLocation);
            lock (_sync)
            {
                if (_objectChunks.TryGetValue(ob, out (int Cx, int Cy) existing))
                {
                    if (existing == newKey) return;
                    RemoveFromChunkNoLock(ob, existing);
                }

                AddToChunkNoLock(ob, newKey);
            }
        }

        public void Clear()
        {
            lock (_sync)
            {
                _chunks.Clear();
                _objectChunks.Clear();
            }
        }

        public int ForEachObjectInRange(Point center, int range, Action<MapObject> visitor, IServerTelemetry telemetry = null)
        {
            ArgumentNullException.ThrowIfNull(visitor);

            List<MapObject> buffer = _scratchObjects ??= new List<MapObject>(64);
            buffer.Clear();

            int maxCx = Math.Max(0, (MapWidth - 1) / ChunkSize);
            int maxCy = Math.Max(0, (MapHeight - 1) / ChunkSize);
            int minCx = Math.Clamp((center.X - range) / ChunkSize, 0, maxCx);
            int endCx = Math.Clamp((center.X + range) / ChunkSize, 0, maxCx);
            int minCy = Math.Clamp((center.Y - range) / ChunkSize, 0, maxCy);
            int endCy = Math.Clamp((center.Y + range) / ChunkSize, 0, maxCy);

            lock (_sync)
            {
                for (int cx = minCx; cx <= endCx; cx++)
                {
                    for (int cy = minCy; cy <= endCy; cy++)
                    {
                        if (!_chunks.TryGetValue((cx, cy), out SpatialChunk chunk)) continue;
                        buffer.AddRange(chunk.Objects);
                    }
                }
            }

            telemetry?.RecordAoiQuery(buffer.Count);

            int matched = 0;
            for (int i = 0; i < buffer.Count; i++)
            {
                MapObject ob = buffer[i];
                if (!Functions.InRange(center, ob.CurrentLocation, range)) continue;
                matched++;
                visitor(ob);
            }

            buffer.Clear();
            return matched;
        }

        public int ForEachPlayerInRange(Point center, int range, Action<PlayerObject> visitor, IServerTelemetry telemetry = null)
        {
            ArgumentNullException.ThrowIfNull(visitor);

            List<PlayerObject> buffer = _scratchPlayers ??= new List<PlayerObject>(32);
            buffer.Clear();

            int maxCx = Math.Max(0, (MapWidth - 1) / ChunkSize);
            int maxCy = Math.Max(0, (MapHeight - 1) / ChunkSize);
            int minCx = Math.Clamp((center.X - range) / ChunkSize, 0, maxCx);
            int endCx = Math.Clamp((center.X + range) / ChunkSize, 0, maxCx);
            int minCy = Math.Clamp((center.Y - range) / ChunkSize, 0, maxCy);
            int endCy = Math.Clamp((center.Y + range) / ChunkSize, 0, maxCy);

            lock (_sync)
            {
                for (int cx = minCx; cx <= endCx; cx++)
                {
                    for (int cy = minCy; cy <= endCy; cy++)
                    {
                        if (!_chunks.TryGetValue((cx, cy), out SpatialChunk chunk)) continue;
                        buffer.AddRange(chunk.Players);
                    }
                }
            }

            telemetry?.RecordAoiQuery(buffer.Count);

            int matched = 0;
            for (int i = 0; i < buffer.Count; i++)
            {
                PlayerObject player = buffer[i];
                if (!Functions.InRange(center, player.CurrentLocation, range)) continue;
                matched++;
                visitor(player);
            }

            buffer.Clear();
            return matched;
        }

        private (int Cx, int Cy) ToChunk(Point location)
        {
            int cx = Math.Max(0, location.X) / ChunkSize;
            int cy = Math.Max(0, location.Y) / ChunkSize;
            return (cx, cy);
        }

        private void AddToChunkNoLock(MapObject ob, (int Cx, int Cy) key)
        {
            if (!_chunks.TryGetValue(key, out SpatialChunk chunk))
            {
                chunk = new SpatialChunk();
                _chunks[key] = chunk;
            }

            chunk.Objects.Add(ob);
            if (ob is PlayerObject player)
                chunk.Players.Add(player);

            _objectChunks[ob] = key;
        }

        private void RemoveFromChunkNoLock(MapObject ob, (int Cx, int Cy) key)
        {
            _objectChunks.Remove(ob);

            if (!_chunks.TryGetValue(key, out SpatialChunk chunk))
                return;

            chunk.Objects.Remove(ob);
            if (ob is PlayerObject player)
                chunk.Players.Remove(player);

            if (chunk.Objects.Count == 0 && chunk.Players.Count == 0)
                _chunks.Remove(key);
        }
    }
}

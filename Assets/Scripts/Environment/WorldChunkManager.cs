using System.Collections.Generic;
using BharatOpenWorld.Core;
using BharatOpenWorld.Optimization;
using UnityEngine;

namespace BharatOpenWorld.Environment
{
    /// <summary>
    /// Simple spatial cell streamer toggling distant vegetation/props based on hysteresis radius.
    /// Ready to expand seamlessly to multi-kilometer open-world additive scene chunks.
    /// </summary>
    public class WorldChunkManager
    {
        private class ChunkBucket
        {
            public Vec3 Center;
            public bool IsActive = true;
            public readonly List<GameObject> Objects = new List<GameObject>();
        }

        private readonly float _cellSize;
        private readonly Dictionary<long, ChunkBucket> _buckets = new Dictionary<long, ChunkBucket>();
        private float _lastUpdateTime = -10f;

        public int TotalBuckets => _buckets.Count;
        public int ActiveBuckets { get; private set; }

        public WorldChunkManager(float cellSize = GameConstants.DefaultChunkSize * 0.5f)
        {
            _cellSize = Mathf.Max(20f, cellSize);
        }

        public void RegisterObject(GameObject go)
        {
            if (go == null) return;
            Vector3 p = go.transform.position;
            int cx = Mathf.FloorToInt(p.x / _cellSize);
            int cz = Mathf.FloorToInt(p.z / _cellSize);
            long key = ((long)cx << 32) ^ (uint)cz;

            if (!_buckets.TryGetValue(key, out var bucket))
            {
                bucket = new ChunkBucket
                {
                    Center = new Vec3((cx + 0.5f) * _cellSize, 0f, (cz + 0.5f) * _cellSize),
                    IsActive = true
                };
                _buckets[key] = bucket;
            }
            bucket.Objects.Add(go);
        }

        public void TickStreaming(Vector3 focusWorldPos, float loadRadius, float unloadRadius, float timeNow)
        {
            // Throttle streaming checks to ~4 Hz to avoid per-frame CPU overhead on mobile.
            if (timeNow - _lastUpdateTime < 0.25f) return;
            _lastUpdateTime = timeNow;

            Vec3 focus = new Vec3(focusWorldPos.x, 0f, focusWorldPos.z);
            int activeCount = 0;

            foreach (var kv in _buckets)
            {
                var bucket = kv.Value;
                bool shouldBeActive = AdaptivePerformanceModel.ShouldChunkBeActive(bucket.Center, focus, bucket.IsActive, loadRadius, unloadRadius);
                if (shouldBeActive != bucket.IsActive)
                {
                    bucket.IsActive = shouldBeActive;
                    for (int i = 0; i < bucket.Objects.Count; i++)
                    {
                        if (bucket.Objects[i] != null)
                            bucket.Objects[i].SetActive(shouldBeActive);
                    }
                }
                if (bucket.IsActive) activeCount++;
            }

            ActiveBuckets = activeCount;
        }
    }
}

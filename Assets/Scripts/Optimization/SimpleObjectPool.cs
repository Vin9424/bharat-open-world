using System.Collections.Generic;
using UnityEngine;

namespace BharatOpenWorld.Optimization
{
    /// <summary>
    /// Reusable GameObject pool preventing runtime Instantiate/Destroy GC spikes on Android.
    /// Ready for traffic vehicles, NPCs, footsteps dust, and rain/debris effects.
    /// </summary>
    public class SimpleObjectPool
    {
        private readonly GameObject _prefab;
        private readonly Transform _parent;
        private readonly Queue<GameObject> _available = new Queue<GameObject>();

        public SimpleObjectPool(GameObject prefab, Transform parent, int prewarmCount = 0)
        {
            _prefab = prefab;
            _parent = parent;
            for (int i = 0; i < prewarmCount; i++)
            {
                var obj = CreateInstance();
                obj.SetActive(false);
                _available.Enqueue(obj);
            }
        }

        public GameObject Acquire(Vector3 position, Quaternion rotation)
        {
            var obj = _available.Count > 0 ? _available.Dequeue() : CreateInstance();
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        public void Release(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            if (_parent != null) obj.transform.SetParent(_parent, false);
            _available.Enqueue(obj);
        }

        private GameObject CreateInstance()
        {
            var obj = Object.Instantiate(_prefab, _parent);
            return obj;
        }
    }
}

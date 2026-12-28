using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace SquirrelStash.Core.Services
{
    public sealed class PoolService
    {
        private readonly Dictionary<GameObject, ObjectPool<GameObject>> _pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
        private readonly Dictionary<GameObject, ObjectPool<GameObject>> _owners = new Dictionary<GameObject, ObjectPool<GameObject>>();
        private readonly Transform _root;

        public PoolService(Transform root) => _root = root;

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (!_pools.TryGetValue(prefab, out var pool))
            {
                pool = new ObjectPool<GameObject>(
                    () => Object.Instantiate(prefab, _root),
                    actionOnRelease: instance => instance.SetActive(false),
                    actionOnDestroy: Object.Destroy);
                _pools.Add(prefab, pool);
            }

            var item = pool.Get();
            item.transform.SetPositionAndRotation(position, rotation);
            item.SetActive(true);
            _owners[item] = pool;
            return item;
        }

        public void Release(GameObject instance)
        {
            if (!_owners.TryGetValue(instance, out var pool)) return;
            _owners.Remove(instance);
            pool.Release(instance);
        }
    }
}

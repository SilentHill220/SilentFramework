using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SilentHill.Framework.Assets;
using SilentHill.Framework.Core;
using UnityEngine;

namespace SilentHill.Framework.Pooling
{
    /// <summary>
    /// 基于地址键的 GameObject 对象池。
    /// </summary>
    public sealed class GameObjectPool
    {
        private readonly Dictionary<string, Queue<GameObject>> _keyToPool = new Dictionary<string, Queue<GameObject>>();
        private readonly IAssetLoader _loader;

        public GameObjectPool(IAssetLoader loader)
        {
            _loader = loader;
        }

        public async Task<GameObject> GetAsync(string key, Transform parent = null, CancellationToken cancellationToken = default)
        {
            if (_keyToPool.TryGetValue(key, out var q) && q.Count > 0)
            {
                var go = q.Dequeue();
                if (go != null)
                {
                    go.transform.SetParent(parent, false);
                    go.SetActive(true);
                    return go;
                }
            }

            // 无可用实例，创建新实例
            var instance = await _loader.InstantiateAsync(key, parent, cancellationToken);
            return instance;
        }

        public void Release(string key, GameObject instance)
        {
            if (instance == null) return;
            if (!_keyToPool.TryGetValue(key, out var q))
            {
                q = new Queue<GameObject>();
                _keyToPool.Add(key, q);
            }
            instance.SetActive(false);
            instance.transform.SetParent(null);
            q.Enqueue(instance);
        }

        public void Clear()
        {
            foreach (var kv in _keyToPool)
            {
                while (kv.Value.Count > 0)
                {
                    var go = kv.Value.Dequeue();
                    if (go != null)
                    {
                        Object.DestroyImmediate(go);
                    }
                }
            }
            _keyToPool.Clear();
        }
    }
}



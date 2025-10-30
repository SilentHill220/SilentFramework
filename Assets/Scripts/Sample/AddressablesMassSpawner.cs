using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SilentHill.Framework.Assets;
using SilentHill.Framework.Core;
using SilentHill.Framework.Pooling;
using UnityEngine;
using ILogger = SilentHill.Framework.Core.ILogger;

namespace SilentHill.Sample
{
    /// <summary>
    /// 使用 Addressables 异步加载并对象池实例化 100 个对象。
    /// 默认地址键："Prefabs/TestCube"（由编辑器菜单创建并标记为 Addressable）。
    /// </summary>
    public sealed class AddressablesMassSpawner : MonoBehaviour
    {
        [SerializeField] private string _addressKey = "Prefabs/TestCube";
        [SerializeField] private int _count = 100;
        [SerializeField] private Vector3 _area = new Vector3(20, 0, 20);
        [SerializeField] private Transform _parent;
        [SerializeField] private bool _autoStart = false;

        private GameObjectPool _pool;
        private CancellationTokenSource _cts;
        private readonly List<GameObject> _spawned = new List<GameObject>(128);
        private bool _isSpawning;

        private async void Start()
        {
            _cts = new CancellationTokenSource();
            var loader = ServiceLocator.Resolve<IAssetLoader>();
            _pool = new GameObjectPool(loader);
            var logger = ServiceLocator.Resolve<ILogger>();

            if (_autoStart)
            {
                await SpawnBatchAsync();
            }
        }

        public async Task SpawnBatchAsync()
        {
            if (_isSpawning) return;
            _isSpawning = true;
            var logger = ServiceLocator.Resolve<ILogger>();
            var tasks = new List<Task<GameObject>>(_count);
            for (int i = 0; i < _count; i++)
            {
                tasks.Add(SpawnOneAsync());
            }
            try
            {
                var results = await Task.WhenAll(tasks);
                _spawned.AddRange(results);
                logger.Info($"Spawned {_spawned.Count} instances via Addressables+Pool.");
            }
            catch (TaskCanceledException)
            {
                logger.Warn("Mass spawn canceled.");
            }
            catch (System.Exception ex)
            {
                logger.Exception(ex, "Mass spawn failed.");
            }
            finally
            {
                _isSpawning = false;
            }
        }

        private async Task<GameObject> SpawnOneAsync()
        {
            var pos = new Vector3(
                Random.Range(-_area.x * 0.5f, _area.x * 0.5f),
                0,
                Random.Range(-_area.z * 0.5f, _area.z * 0.5f));
            var go = await _pool.GetAsync(_addressKey, _parent, _cts.Token);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.identity;
            return go;
        }

        [ContextMenu("Release All To Pool")]
        public void ReleaseAll()
        {
            for (int i = 0; i < _spawned.Count; i++)
            {
                var go = _spawned[i];
                if (go != null) _pool.Release(_addressKey, go);
            }
            _spawned.Clear();
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            _pool?.Clear();
        }

        private void OnGUI()
        {
            const int width = 160;
            const int height = 140;
            GUILayout.BeginArea(new Rect(10, 10, width, height));
            if (GUILayout.Button("Create 100", GUILayout.Height(32)))
            {
                _ = SpawnBatchAsync();
            }
            if (GUILayout.Button("Release All", GUILayout.Height(32)))
            {
                ReleaseAll();
            }
            if (GUILayout.Button("加载表格", GUILayout.Height(32)))
            {
                _ = LoadTablesAndLog();
            }
            GUILayout.EndArea();
        }

        private async Task LoadTablesAndLog()
        {
            var logger = ServiceLocator.Resolve<ILogger>();
            try
            {
                var mgr = ServiceLocator.Resolve<SilentHill.Framework.Data.DataTableManager>();
                // 使用强类型行（需已使用生成工具生成类：SilentHill.Data.HeroRow）
                var typed = await mgr.GetTableAsync<SilentHill.Data.HeroRow>("Data/CSV/hero.csv");
                logger.Info($"Loaded hero typed rows: {typed.Count}");
                // 简要打印前几行
                int n = Mathf.Min(typed.Count, 20);
                for (int i = 0; i < n; i++)
                {
                    var r = typed[i];
                    logger.Info($"Row {i}: ID={r.ID}, Name={r.Name}, HP={r.HP}, Attack={r.Attack}");
                }
            }
            catch (System.Exception ex)
            {
                logger.Exception(ex, "Load tables failed");
            }
        }
    }
}



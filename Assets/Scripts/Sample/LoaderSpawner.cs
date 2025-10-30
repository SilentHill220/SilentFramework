using System.Threading;
using System.Threading.Tasks;
using SilentHill.Framework.Assets;
using SilentHill.Framework.Core;
using UnityEngine;
using ILogger = SilentHill.Framework.Core.ILogger;

namespace SilentHill.Sample
{
    public sealed class LoaderSpawner : MonoBehaviour
    {
        [SerializeField] private string _prefabPath = "Prefabs/TestCube"; // 放在 Resources/Prefabs/TestCube.prefab
        [SerializeField] private Transform _parent;

        private CancellationTokenSource _cts;

        private async void Start()
        {
            _cts = new CancellationTokenSource();
            var loader = ServiceLocator.Resolve<IAssetLoader>();
            var logger = ServiceLocator.Resolve<ILogger>();

            try
            {
                var go = await loader.InstantiateAsync(_prefabPath, _parent, _cts.Token);
                go.name = "Spawned_TestCube";
                logger.Info($"Spawned instance from '{_prefabPath}'.");
            }
            catch (TaskCanceledException)
            {
                logger.Warn("Spawn canceled.");
            }
        }

        private void OnDestroy()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }
        }
    }
}



using SilentHill.Framework.Core;
using SilentHill.Framework.Events;
using SilentHill.Framework.Update;
using UnityEngine;
using ILogger = SilentHill.Framework.Core.ILogger;
using SilentHill.Framework.Assets;
using SilentHill.Framework.Time;
using SilentHill.Framework.Data;

namespace SilentHill.Framework.Bootstrap
{
    /// <summary>
    /// Attach this to the first loaded scene. It will create a persistent Kernel.
    /// </summary>
    public sealed class GameEntry : MonoBehaviour
    {
        private static bool _initialized;

        private void Awake()
        {
            if (_initialized)
            {
                Destroy(gameObject);
                return;
            }
            _initialized = true;

            var kernel = new GameObject("Kernel");
            DontDestroyOnLoad(kernel);

            var tickSystem = kernel.AddComponent<TickSystem>();

            // Register core services
            ServiceLocator.Register<ILogger>(new UnityLogger("Framework"));
            ServiceLocator.Register<EventBus>(new EventBus());
            ServiceLocator.Register<TickSystem>(tickSystem);
            // 优先注册 Addressables 实现；若运行时不存在 Addressables，可手动改回 Resources 实现
            ServiceLocator.Register<IAssetLoader>(new AddressablesAssetLoader(), overwrite: true);

            // TimerService 依赖 TickSystem
            ServiceLocator.Register<ITimerService>(new TimerService(tickSystem));

            // DataTableManager
            ServiceLocator.Register<DataTableManager>(
                new DataTableManager(
                    ServiceLocator.Resolve<IAssetLoader>(),
                    ServiceLocator.Resolve<ILogger>()
                )
            );

            if (ServiceLocator.TryResolve<ILogger>(out var logger))
            {
                logger.Info("Game framework initialized.");
            }
        }
    }
}



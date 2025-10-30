using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace SilentHill.Framework.Assets
{
    /// <summary>
    /// 基于 Addressables 的 IAssetLoader 实现。
    /// </summary>
    public sealed class AddressablesAssetLoader : IAssetLoader
    {
        public void LoadAsync<T>(string key, Action<T> onSuccess, Action<Exception> onError = null) where T : UnityEngine.Object
        {
            try
            {
                var handle = Addressables.LoadAssetAsync<T>(key);
                handle.Completed += h =>
                {
                    if (h.Status == AsyncOperationStatus.Succeeded)
                    {
                        onSuccess?.Invoke(h.Result);
                    }
                    else
                    {
                        onError?.Invoke(new Exception($"Addressables load failed: {key}"));
                    }
                };
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
            }
        }

        public Task<T> LoadAsync<T>(string key, CancellationToken cancellationToken = default) where T : UnityEngine.Object
        {
            var tcs = new TaskCompletionSource<T>();

            if (cancellationToken.IsCancellationRequested)
            {
                tcs.SetCanceled();
                return tcs.Task;
            }

            var handle = Addressables.LoadAssetAsync<T>(key);
            CancellationTokenRegistration ctr = default;
            if (cancellationToken.CanBeCanceled)
            {
                ctr = cancellationToken.Register(() =>
                {
                    tcs.TrySetCanceled(cancellationToken);
                });
            }

            handle.Completed += h =>
            {
                try
                {
                    if (tcs.Task.IsCanceled) return;
                    if (h.Status == AsyncOperationStatus.Succeeded)
                    {
                        tcs.TrySetResult(h.Result);
                    }
                    else
                    {
                        tcs.TrySetException(new Exception($"Addressables load failed: {key}"));
                    }
                }
                finally
                {
                    ctr.Dispose();
                }
            };

            return tcs.Task;
        }

        public async Task<GameObject> InstantiateAsync(string key, Transform parent = null, CancellationToken cancellationToken = default)
        {
            var handle = Addressables.InstantiateAsync(key, parent);

            var tcs = new TaskCompletionSource<GameObject>();
            CancellationTokenRegistration ctr = default;
            if (cancellationToken.CanBeCanceled)
            {
                ctr = cancellationToken.Register(() =>
                {
                    tcs.TrySetCanceled(cancellationToken);
                });
            }

            handle.Completed += h =>
            {
                try
                {
                    if (tcs.Task.IsCanceled) return;
                    if (h.Status == AsyncOperationStatus.Succeeded)
                    {
                        tcs.TrySetResult(h.Result);
                    }
                    else
                    {
                        tcs.TrySetException(new Exception($"Addressables instantiate failed: {key}"));
                    }
                }
                finally
                {
                    ctr.Dispose();
                }
            };

            return await tcs.Task;
        }

        public void Unload(UnityEngine.Object assetOrInstance)
        {
            if (assetOrInstance == null) return;

            if (assetOrInstance is GameObject go)
            {
                Addressables.ReleaseInstance(go);
            }
            else
            {
                Addressables.Release(assetOrInstance);
            }
        }

        public async Task UnloadUnusedAssetsAsync()
        {
            // Addressables 自身有引用计数；这里仍可触发一次 GC.UnloadUnusedAssets 以回收未引用资源
            var op = Resources.UnloadUnusedAssets();
            var tcs = new TaskCompletionSource<bool>();
            op.completed += _ => tcs.TrySetResult(true);
            await tcs.Task.ConfigureAwait(false);
        }
    }
}



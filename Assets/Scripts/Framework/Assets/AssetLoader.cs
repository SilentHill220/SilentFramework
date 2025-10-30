using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SilentHill.Framework.Assets
{
    public interface IAssetLoader
    {
        // 回调式 API
        void LoadAsync<T>(string path, Action<T> onSuccess, Action<Exception> onError = null) where T : UnityEngine.Object;

        // async/await API
        Task<T> LoadAsync<T>(string path, CancellationToken cancellationToken = default) where T : UnityEngine.Object;

        // 便捷实例化（GameObject）
        Task<GameObject> InstantiateAsync(string path, Transform parent = null, CancellationToken cancellationToken = default);

        // 释放与清理
        void Unload(UnityEngine.Object assetOrInstance);
        Task UnloadUnusedAssetsAsync();
    }

    /// <summary>
    /// 基于 Resources 的默认实现，适合原型与早期阶段。
    /// 后续可替换为 Addressables 适配器而无需改业务代码。
    /// </summary>
    public sealed class ResourcesAssetLoader : IAssetLoader
    {
        public void LoadAsync<T>(string path, Action<T> onSuccess, Action<Exception> onError = null) where T : UnityEngine.Object
        {
            try
            {
                var request = Resources.LoadAsync<T>(path);
                request.completed += _ =>
                {
                    try
                    {
                        var asset = request.asset as T;
                        if (asset != null)
                        {
                            onSuccess?.Invoke(asset);
                        }
                        else
                        {
                            onError?.Invoke(new Exception($"Resource not found or type mismatch: {path} -> {typeof(T).Name}"));
                        }
                    }
                    catch (Exception ex)
                    {
                        onError?.Invoke(ex);
                    }
                };
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
            }
        }

        public Task<T> LoadAsync<T>(string path, CancellationToken cancellationToken = default) where T : UnityEngine.Object
        {
            var tcs = new TaskCompletionSource<T>();

            // 若在回调前就取消，直接返回取消态
            if (cancellationToken.IsCancellationRequested)
            {
                tcs.SetCanceled();
                return tcs.Task;
            }

            var request = Resources.LoadAsync<T>(path);

            // 监听取消：无法真正取消 Resources 请求，但我们可以抛弃结果
            CancellationTokenRegistration ctr = default;
            if (cancellationToken.CanBeCanceled)
            {
                ctr = cancellationToken.Register(() =>
                {
                    tcs.TrySetCanceled(cancellationToken);
                });
            }

            request.completed += _ =>
            {
                try
                {
                    // 如果已经被取消则不再设置结果
                    if (tcs.Task.IsCanceled)
                    {
                        ctr.Dispose();
                        return;
                    }

                    var asset = request.asset as T;
                    if (asset != null)
                    {
                        tcs.TrySetResult(asset);
                    }
                    else
                    {
                        tcs.TrySetException(new Exception($"Resource not found or type mismatch: {path} -> {typeof(T).Name}"));
                    }
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
                finally
                {
                    ctr.Dispose();
                }
            };

            return tcs.Task;
        }

        public async Task<GameObject> InstantiateAsync(string path, Transform parent = null, CancellationToken cancellationToken = default)
        {
            var prefab = await LoadAsync<GameObject>(path, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                throw new TaskCanceledException();
            }
            // Instantiate 必须在主线程，Resources 回调也在主线程；此处直接实例化
            var instance = UnityEngine.Object.Instantiate(prefab, parent, worldPositionStays: false);
            return instance;
        }

        public void Unload(UnityEngine.Object assetOrInstance)
        {
            if (assetOrInstance == null) return;

            if (assetOrInstance is GameObject go)
            {
                UnityEngine.Object.Destroy(go);
            }
            else
            {
                Resources.UnloadAsset(assetOrInstance);
            }
        }

        public async Task UnloadUnusedAssetsAsync()
        {
            var op = Resources.UnloadUnusedAssets();
            var tcs = new TaskCompletionSource<bool>();
            op.completed += _ => tcs.TrySetResult(true);
            await tcs.Task.ConfigureAwait(false);
        }
    }
}



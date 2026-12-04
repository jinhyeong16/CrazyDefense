using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.Utility
{
    public static class AddressableUtil
    {
        private static readonly Dictionary<string, AsyncOperationHandle> _keyHandleDict =
            new Dictionary<string, AsyncOperationHandle>(32, StringComparer.Ordinal);

        private static readonly Dictionary<string, int> _keyRefCountDict =
            new Dictionary<string, int>(32, StringComparer.Ordinal);

        public static async UniTask<T> LoadAssetAsync<T>(string address, CancellationToken cancellationToken = default)
            where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(address))
            {
                Log.Error("[AddressableUtil] 주소가 비어 있습니다");
                return null;
            }

            if (_keyHandleDict.TryGetValue(address, out var cached) && cached.IsValid())
            {
                _keyRefCountDict[address] = _keyRefCountDict.TryGetValue(address, out var count) ? count + 1 : 1;
                return await AwaitHandleAsync<T>(address, cached, cancellationToken);
            }

            var handle = Addressables.LoadAssetAsync<T>(address);
            _keyHandleDict[address] = handle;
            _keyRefCountDict[address] = 1;

            return await AwaitHandleAsync<T>(address, handle, cancellationToken);
        }

        public static void Release(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            if (_keyRefCountDict.TryGetValue(key, out var count) == false)
            {
                Log.Warning($"[AddressableUtil] 로드된 적 없는 키를 해제하려 합니다: '{key}'");
                return;
            }

            count--;
            if (count > 0)
            {
                _keyRefCountDict[key] = count;
                return;
            }

            _keyRefCountDict.Remove(key);

            if (_keyHandleDict.TryGetValue(key, out var handle))
            {
                _keyHandleDict.Remove(key);
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
        }

        private static async UniTask<T> AwaitHandleAsync<T>(string key, AsyncOperationHandle handle, CancellationToken cancellationToken)
        {
            try
            {
                await handle.ToUniTask(cancellationToken: cancellationToken);

                if (handle.Status != AsyncOperationStatus.Succeeded)
                {
                    Log.Error($"[AddressableUtil] '{key}' 로드 실패: {handle.OperationException?.Message}");
                    Release(key);
                    return default;
                }

                if (handle.Result is T result)
                {
                    return result;
                }

                Log.Error($"[AddressableUtil] '{key}' 타입 불일치: 요청 {typeof(T).Name}, 실제 {handle.Result?.GetType().Name ?? "null"}");
                Release(key);
                return default;
            }
            catch (OperationCanceledException)
            {
                Release(key);
                throw;
            }
            catch (Exception exception)
            {
                Log.Error($"[AddressableUtil] '{key}' 로드 실패: {exception.Message}");
                Release(key);
                return default;
            }
        }
    }
}

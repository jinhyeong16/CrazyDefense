using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Game.Utility;

namespace Game.DataLoader
{
    public class DataManager
    {
        private static DataManager _instance;

        private Dictionary<Type, IDataContainer> _typeContainerDict = new Dictionary<Type, IDataContainer>(32);
        private bool _initialized;

        public bool IsInitialized => _initialized;

        public const string GameDataLabel = "game_data";

        // 도메인 리로드 없이 플레이에 들어가면 정적 값이 남으므로 플레이마다 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }

        public static DataManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new DataManager();
                }
                return _instance;
            }
        }

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            if (_initialized)
            {
                return;
            }

            _typeContainerDict.Clear();
            ContainerRegister.Register(this);

            var jsonNameTextDict = await LoadJsonTextByNameAsync(cancellationToken);
            foreach (var pair in _typeContainerDict)
            {
                cancellationToken.ThrowIfCancellationRequested();
                LoadOne(pair.Key, pair.Value, jsonNameTextDict);
            }

            ValidateAll();
            AfterAllLoaded();
            _initialized = true;
        }

        public void Register<T>(T container) where T : DataContainer
        {
            _typeContainerDict[typeof(T)] = container;
        }

        public T GetContainer<T>() where T : class, IDataContainer
        {
            if (_typeContainerDict.TryGetValue(typeof(T), out var container))
            {
                return container as T;
            }
            return null;
        }

        private void LoadOne(Type type, IDataContainer container, IReadOnlyDictionary<string, string> jsonNameTextDict)
        {
            try
            {
                if (jsonNameTextDict.TryGetValue(container.Name, out var text) == false)
                {
                    Log.Error($"[DataManager] '{container.Name}' JSON 이 없다 ({type.Name})");
                    container.Clear();
                    return;
                }
                container.LoadJson(text);
            }
            catch (Exception e)
            {
                Log.Error($"[DataManager] '{container.Name}' 로드 실패: {e.GetType().Name} {e.Message}");
                container.Clear();
            }
        }

        private async Task<Dictionary<string, string>> LoadJsonTextByNameAsync(CancellationToken cancellationToken)
        {
            var handle = Addressables.LoadAssetsAsync<TextAsset>(GameDataLabel, null);
            try
            {
                var assetList = await handle.Task;
                cancellationToken.ThrowIfCancellationRequested();

                var jsonNameTextDict = new Dictionary<string, string>(assetList.Count, StringComparer.Ordinal);
                for(int i = 0; i < assetList.Count; ++i)
                {
                    jsonNameTextDict[assetList[i].name] = assetList[i].text;
                }
                return jsonNameTextDict;
            }
            finally
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
        }

        private void ValidateAll()
        {
            foreach (var pair in _typeContainerDict)
            {
                var container = pair.Value;
                if (container.Loaded == false)
                {
                    continue;
                }
                if (container.Validate(out var errorMessage) == false)
                {
                    Log.Error($"[DataManager] '{container.Name}' 검증 실패: {errorMessage}");
                }
            }
        }

        private void AfterAllLoaded()
        {
            foreach (var pair in _typeContainerDict)
            {
                if (pair.Value.Loaded)
                {
                    pair.Value.AfterAllTableLoaded();
                }
            }
        }
    }
}

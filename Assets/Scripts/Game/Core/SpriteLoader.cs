using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Game.Utility;

namespace Game.Core
{
    public class SpriteLoader
    {
        private static SpriteLoader _instance;

        private Dictionary<string, Sprite> _pathSpriteDict = new Dictionary<string, Sprite>(128, StringComparer.Ordinal);

        public const string SpriteLabel = "game_sprite";
        public const string AddressRoot = "Art/";

        // 도메인 리로드 없이 플레이에 들어가면 정적 값이 남으므로 플레이마다 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }

        public static SpriteLoader Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new SpriteLoader();
                }
                return _instance;
            }
        }

        public async Task LoadAsync(CancellationToken cancellationToken)
        {
            var locationList = await Addressables.LoadResourceLocationsAsync(SpriteLabel, typeof(Sprite)).Task;
            for(int i = 0; i < locationList.Count; ++i)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var key = locationList[i].PrimaryKey;
                var path = Path.ChangeExtension(key.Substring(AddressRoot.Length), null);
                if (_pathSpriteDict.ContainsKey(path))
                {
                    continue;
                }
                _pathSpriteDict.Add(path, await Addressables.LoadAssetAsync<Sprite>(locationList[i]).Task);
            }
        }

        public Sprite Get(string path)
        {
            if (_pathSpriteDict.TryGetValue(path, out var sprite) == false)
            {
                Log.Error($"[SpriteLoader] '{path}' 그림이 없다");
            }
            return sprite;
        }
    }
}

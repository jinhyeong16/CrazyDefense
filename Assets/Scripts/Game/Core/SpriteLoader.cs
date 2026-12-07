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
                var subStart = key.IndexOf('[');
                var subName = subStart >= 0 ? key.Substring(subStart + 1).TrimEnd(']') : null;
                var needPath = _pathSpriteDict.ContainsKey(path) == false;
                var needName = subName != null && _pathSpriteDict.ContainsKey(subName) == false;
                if (needPath == false && needName == false)
                {
                    continue;
                }
                var sprite = await Addressables.LoadAssetAsync<Sprite>(locationList[i]).Task;
                if (needPath)
                {
                    _pathSpriteDict.Add(path, sprite);
                }
                if (needName)
                {
                    _pathSpriteDict.Add(subName, sprite);
                }
                if (sprite.texture != null && sprite.name.EndsWith("_0"))
                {
                    var all = await Addressables.LoadAssetAsync<IList<Sprite>>(subStart >= 0 ? key.Substring(0, subStart) : key).Task;
                    for (int s = 0; all != null && s < all.Count; ++s)
                    {
                        _pathSpriteDict.TryAdd(all[s].name, all[s]);
                    }
                }
            }
        }

        public bool TryGet(string path, out Sprite sprite)
        {
            return _pathSpriteDict.TryGetValue(path, out sprite);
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

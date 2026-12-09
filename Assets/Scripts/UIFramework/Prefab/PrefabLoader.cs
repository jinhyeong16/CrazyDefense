using UnityEngine;
using Game.Utility;

namespace Game.UIFramework
{
    public class ScenePrefabPool : MonoSceneSingleton<ScenePrefabPool>
    {
        private PrefabPoolCore _core;

        public PrefabPoolCore Core => _core ?? (_core = new PrefabPoolCore(transform));

        protected override void Awake()
        {
            base.Awake();
            _core = new PrefabPoolCore(transform);
        }
    }

    public class GlobalPrefabPool : MonoSingleton<GlobalPrefabPool>
    {
        private PrefabPoolCore _core;

        public PrefabPoolCore Core => _core ?? (_core = new PrefabPoolCore(transform));

        protected override void Awake()
        {
            base.Awake();
            _core = new PrefabPoolCore(transform);
        }
    }

    public static class PrefabLoader
    {
        public static T Get<T>(string path) where T : BaseComponent
        {
            return ScenePrefabPool.Instance.Core.Get<T>(path);
        }

        public static void Prewarm<T>(string path, int count, System.Action<T> onWarm = null) where T : BaseComponent
        {
            ScenePrefabPool.Instance.Core.Prewarm(path, count, onWarm);
        }

        public static T GetGlobal<T>(string path) where T : BaseComponent
        {
            return GlobalPrefabPool.Instance.Core.Get<T>(path);
        }

        public static void Release(BaseComponent comp)
        {
            if (comp == null)
            {
                return;
            }

            if (GlobalPrefabPool.IsValidInstance && GlobalPrefabPool.Instance.Core.Release(comp))
            {
                return;
            }

            if (ScenePrefabPool.IsValidInstance == false)
            {
                Object.Destroy(comp.gameObject);
                return;
            }

            if (ScenePrefabPool.Instance.Core.Release(comp))
            {
                return;
            }

            Log.Warning($"PrefabLoader: {comp.name} is not from pool. Destroyed.");
            Object.Destroy(comp.gameObject);
        }
    }
}

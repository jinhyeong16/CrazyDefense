using System.Collections.Generic;
using UnityEngine;

namespace Game.Utility
{
    [DisallowMultipleComponent]
    public class TweenManager : MonoBehaviour
    {
        private static TweenManager _instance;

        private static bool _quitting;

        private List<TweenHandle> _activeList = new List<TweenHandle>(32);

        // 도메인 리로드 없이 플레이에 들어가면 정적 값이 남으므로 플레이마다 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
            _quitting = false;
        }

        public static TweenManager Instance
        {
            get
            {
                if (_instance != null || _quitting)
                {
                    return _instance;
                }
                var go = new GameObject("[TweenManager]");
                _instance = go.AddComponent<TweenManager>();
                DontDestroyOnLoad(go);
                return _instance;
            }
        }

        public static void KillLinked(Object link, bool complete = false)
        {
            if (_instance == null || link == null)
            {
                return;
            }
            var list = _instance._activeList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].Link == link && list[i].Done == false)
                {
                    list[i].Kill(complete);
                }
            }
        }

        public void Add(TweenHandle handle)
        {
            _activeList.Add(handle);
        }

        private void Update()
        {
            if (_activeList.Count == 0)
            {
                return;
            }

            var dt = Time.unscaledDeltaTime;
            var scaledDt = Time.deltaTime;

            for(int i = _activeList.Count - 1; i >= 0; --i)
            {
                var t = _activeList[i];
                if (t.Done || t.IsLinkDead())
                {
                    _activeList.RemoveAt(i);
                    continue;
                }
                t.Tick(t.UnscaledTime ? dt : scaledDt);
                if (t.Done)
                {
                    _activeList.RemoveAt(i);
                }
            }
        }

        private void OnApplicationQuit()
        {
            _quitting = true;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
    }
}

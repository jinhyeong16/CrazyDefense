using UnityEngine;

namespace Game.UIFramework
{
    // 도메인 리로드 없이 플레이에 들어가면 정적 값이 남는다. 플레이마다 번호를 올려 지난 플레이의 파괴 표시를 무효로 한다.
    // 제네릭 클래스에는 RuntimeInitializeOnLoadMethod 를 붙일 수 없어 따로 둔다.
    internal static class SingletonSession
    {
        public static int Id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin()
        {
            ++Id;
        }
    }

    public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
    {
        private static T _instance;

        private static int _destroyedSession = -1;

        private static bool IsDestroyed => _destroyedSession == SingletonSession.Id;

        public static bool IsValidInstance => _instance != null && !IsDestroyed;

        public static T Instance
        {
            get
            {
                if (IsDestroyed)
                    return null;

                if (_instance == null)
                {
                    CreateInstance();
                }
                return _instance;
            }
        }

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this as T;
            _destroyedSession = -1;
            SetDontDestroyOnLoad(gameObject);
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                _destroyedSession = SingletonSession.Id;
            }
        }

        private static void CreateInstance()
        {
            if (_instance != null)
                return;

            var go = new GameObject(typeof(T).Name);
            _instance = go.AddComponent<T>();
            SetDontDestroyOnLoad(go);
        }

        private static void SetDontDestroyOnLoad(GameObject go)
        {
            if (Application.isPlaying == false)
            {
                return;
            }
            DontDestroyOnLoad(go);
        }
    }

    public abstract class MonoSceneSingleton<T> : MonoBehaviour where T : MonoSceneSingleton<T>
    {
        private static T _instance;

        public static bool IsValidInstance => _instance != null;

        public static T Instance
        {
            get
            {
                if (_instance == null)
                {
                    CreateInstance();
                }
                return _instance;
            }
        }

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this as T;
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private static void CreateInstance()
        {
            if (_instance != null)
                return;

            var go = new GameObject(typeof(T).Name);
            _instance = go.AddComponent<T>();
        }
    }
}

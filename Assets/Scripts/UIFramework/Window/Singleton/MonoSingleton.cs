using UnityEngine;

namespace Game.UIFramework
{
    public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
    {
        private static T _instance;

        private static bool _isDestroyed = false;

        public static bool IsValidInstance => _instance != null && !_isDestroyed;

        public static T Instance
        {
            get
            {
                if (_isDestroyed)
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
            _isDestroyed = false;
            SetDontDestroyOnLoad(gameObject);
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                _isDestroyed = true;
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

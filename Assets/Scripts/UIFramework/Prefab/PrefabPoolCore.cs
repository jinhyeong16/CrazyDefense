using System.Collections.Generic;
using UnityEngine;
using Game.Utility;

namespace Game.UIFramework
{
    public sealed class PrefabPoolCore
    {
        private Transform _root;
        private Dictionary<string, Stack<BaseComponent>> _keyPooledDict = new Dictionary<string, Stack<BaseComponent>>();
        private Dictionary<BaseComponent, string> _baseComponentActivePathDict = new Dictionary<BaseComponent, string>();

        public PrefabPoolCore(Transform root)
        {
            _root = root;
        }

        public T Get<T>(string path) where T : BaseComponent
        {
            if (string.IsNullOrEmpty(path))
            {
                Log.Error($"PrefabPool: {typeof(T).Name} Path is Null");
                return null;
            }

            if (_keyPooledDict.TryGetValue(path, out var stack))
            {
                while (stack.Count > 0)
                {
                    var pooled = stack.Pop();
                    if (pooled == null)
                    {
                        continue;
                    }

                    if ((pooled is T typed) == false)
                    {
                        Log.Error($"PrefabPool: {path} pooled instance is not {typeof(T).Name}");
                        Object.Destroy(pooled.gameObject);
                        continue;
                    }

                    _baseComponentActivePathDict[typed] = path;
                    (typed as IPoolable)?.OnSpawn();
                    return typed;
                }
            }

            return CreateNew<T>(path);
        }

        public bool Release(BaseComponent comp)
        {
            if (comp == null)
            {
                return false;
            }

            if (_baseComponentActivePathDict.TryGetValue(comp, out var path) == false)
            {
                return false;
            }

            _baseComponentActivePathDict.Remove(comp);

            (comp as IPoolable)?.OnDespawn();
            comp.gameObject.SetActive(false);
            comp.CachedTransform.SetParent(_root, false);

            if (_keyPooledDict.TryGetValue(path, out var stack) == false)
            {
                stack = new Stack<BaseComponent>();
                _keyPooledDict[path] = stack;
            }
            stack.Push(comp);

            return true;
        }

        private T CreateNew<T>(string path) where T : BaseComponent
        {
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null)
            {
                Log.Error($"PrefabPool: {typeof(T).Name} Prefab not found at path: {path}");
                return null;
            }

            var instance = Object.Instantiate(prefab, _root);
            instance.name = prefab.name;

            var comp = instance.GetComponent<T>();
            if (comp == null)
            {
                Log.Error($"PrefabPool: {typeof(T).Name} component not found on prefab: {path}");
                Object.Destroy(instance);
                return null;
            }

            _baseComponentActivePathDict[comp] = path;
            (comp as IPoolable)?.OnSpawn();
            return comp;
        }
    }
}

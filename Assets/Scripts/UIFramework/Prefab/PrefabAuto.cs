using Game.Utility;
using UnityEngine;

namespace Game.UIFramework
{
    public static class PrefabAuto
    {
        public static PrefabAuto<T> Get<T>(string path) where T : BaseComponent
        {
            return new PrefabAuto<T>(path);
        }
    }

    public class PrefabAuto<T>
        where T : BaseComponent
    {
        public string Path;
        public bool IsGlobal;

        public PrefabAuto(string path)
        {
            Path = path;
        }

        public PrefabAuto(string path, bool isGlobal)
        {
            Path = path;
            IsGlobal = isGlobal;
        }

        public T CreateForUI(Transform transform, bool isActive = true)
        {
            var comp = IsGlobal == false ? PrefabLoader.Get<T>(Path) : PrefabLoader.GetGlobal<T>(Path);
            if (comp == null)
            {
                return null;
            }

            if (transform != null)
            {
                comp.RectTransform.SetParent(transform, false);
                comp.RectTransform.ResetAnchoredPos();
            }

            comp.gameObject.SetActive(isActive);

            return comp;
        }

        public void Release(T comp)
        {
            PrefabLoader.Release(comp);
        }
    }
}

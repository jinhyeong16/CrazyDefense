using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public abstract class DataContainer : IDataContainer
    {
        public abstract void LoadJson(string text);

        public abstract string Name { get; }

        public abstract int Count { get; }

        public bool Loaded { get; private set; }

        public virtual void Clear()
        {
            SetLoaded(false);
        }

        public virtual bool Validate(out string errorMessage)
        {
            if (Count <= 0)
            {
                errorMessage = "행이 하나도 없다";
                return false;
            }
            errorMessage = null;
            return true;
        }

        public virtual void AfterAllTableLoaded()
        {
        }

        public virtual bool TryGetIdByCode(string code, out int id)
        {
            id = 0;
            return false;
        }

        public virtual bool HasId(int id)
        {
            return false;
        }

        public virtual string CodeListing()
        {
            return string.Empty;
        }

        public virtual void ReapplyLocalize(LocalizeLookup lookup)
        {
        }

        protected void SetLoaded(bool loaded)
        {
            Loaded = loaded;
        }
    }

    public abstract class DataContainer<TKey, TValue>
        : DataContainer
        where TValue : class, IDataKey<TKey>, IData
    {
        protected abstract void MainCollectionConstructor(int count);

        protected abstract void MainCollectionAdd(TKey key, TValue value);

        protected abstract void SubCollectionConstructor(int count);

        protected abstract void SubCollectionAdd(TKey key, TValue value);

        protected abstract void OnLoadCompleted();

        public override void LoadJson(string text)
        {
            var list = Deserialize(text);
            if (list == null || list.Count == 0)
            {
                MainCollectionConstructor(0);
                SubCollectionConstructor(0);
                SetLoaded(true);
                OnLoadCompleted();
                return;
            }

            MainCollectionConstructor(list.Count);
            SubCollectionConstructor(list.Count);

            var lookup = LocalizeLookup.Create();
            for(int i = 0; i < list.Count; ++i)
            {
                var item = list[i];
                if (item == null)
                {
                    continue;
                }
                if (lookup != null && item is ILocalizeData localizeItem)
                {
                    localizeItem.ApplyLocalize(lookup);
                }
                MainCollectionAdd(item.Key, item);
                SubCollectionAdd(item.Key, item);
            }
            if (lookup != null && lookup.MissCount > 0)
            {
                Log.Warning($"[{Name}] 번역 시트에 없는 칸 {lookup.MissCount}개 — 번역_내보내기.bat 을 돌려야 한다 (translation.exe sync)");
            }

            SetLoaded(true);
            OnLoadCompleted();
        }

        protected virtual IEqualityComparer<TKey> GetEqualityComparer()
        {
            return null;
        }

        protected List<TValue> Deserialize(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            return Newtonsoft.Json.JsonConvert.DeserializeObject<List<TValue>>(text, JsonSettings.Default);
        }
    }
}

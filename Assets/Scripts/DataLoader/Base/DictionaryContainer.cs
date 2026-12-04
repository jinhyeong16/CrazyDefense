using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public abstract class DictionaryContainer<TKey, TValue>
        : DataContainer<TKey, TValue>
        where TValue : class, IDataKey<TKey>, IData
    {
        private List<TValue> _valuesCacheList;

        protected Dictionary<TKey, TValue> _keyDict;

        public override int Count => _keyDict != null ? _keyDict.Count : 0;

        public IReadOnlyList<TValue> AllValueList
        {
            get
            {
                if (_keyDict == null)
                {
                    return null;
                }
                
                if (_valuesCacheList == null)
                {
                    _valuesCacheList = new List<TValue>(_keyDict.Values);
                }
                return _valuesCacheList;
            }
        }
        
        public bool TryGetValueList(out List<TValue> value)
        {
            value = null;
            if (_keyDict == null)
                return false;

            if (_valuesCacheList == null)
                _valuesCacheList = new List<TValue>(_keyDict.Values);

            value = _valuesCacheList;
            return true;
        }
        
        
        public override void ReapplyLocalize(LocalizeLookup lookup)
        {
            if (_keyDict == null)
            {
                return;
            }
            foreach (var pair in _keyDict)
            {
                if (pair.Value is ILocalizeData localizeItem)
                {
                    localizeItem.ApplyLocalize(lookup);
                }
            }
        }

        public virtual TValue Get(TKey key)
        {
            TValue value = null;
            if (_keyDict != null)
            {
                _keyDict.TryGetValue(key, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{key}' 행이 없다");
            }
            return value;
        }

        public bool TryGet(TKey key, out TValue value)
        {
            if (_keyDict == null)
            {
                value = null;
                return false;
            }
            return _keyDict.TryGetValue(key, out value);
        }

        public bool ContainsKey(TKey key)
        {
            return _keyDict != null && _keyDict.ContainsKey(key);
        }

        public override void Clear()
        {
            base.Clear();
            _valuesCacheList = null;
            _keyDict?.Clear();
            SubCollectionConstructor(0);
        }

        protected override void MainCollectionConstructor(int count)
        {
            _valuesCacheList = null;
            _keyDict = new Dictionary<TKey, TValue>(count, GetEqualityComparer());
        }

        protected override void MainCollectionAdd(TKey key, TValue value)
        {
            if (_keyDict.ContainsKey(key))
            {
                Log.Error($"{Name} DB의 id '{key}'가 중복되었습니다");
                return;
            }
            _keyDict.Add(key, value);
        }

        protected override void SubCollectionConstructor(int count)
        {
        }

        protected override void SubCollectionAdd(TKey key, TValue value)
        {
        }

        protected override void OnLoadCompleted()
        {
        }
    }
}

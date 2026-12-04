using Game.Utility;

namespace Game.DataLoader
{
    public abstract class SingleContainer<TKey, TValue>
        : DataContainer<TKey, TValue>
        where TValue : class, IDataKey<TKey>, IData
    {
        protected TValue _data;

        protected int _rowCount;

        public override int Count => _data != null ? 1 : 0;

        public TValue Data
        {
            get
            {
                if (_data == null)
                {
                    Log.Assert(false, $"[{Name}] 행이 없다");
                }
                return _data;
            }
        }

        public override void ReapplyLocalize(LocalizeLookup lookup)
        {
            if (_data is ILocalizeData localizeItem)
            {
                localizeItem.ApplyLocalize(lookup);
            }
        }

        public override bool Validate(out string errorMessage)
        {
            if (_rowCount != 1)
            {
                errorMessage = $"단일 행 테이블인데 {_rowCount}행이다";
                return false;
            }
            return base.Validate(out errorMessage);
        }

        public override void Clear()
        {
            _data = null;
            _rowCount = 0;
            base.Clear();
        }

        protected override void MainCollectionConstructor(int count)
        {
            _data = null;
            _rowCount = 0;
        }

        protected override void MainCollectionAdd(TKey key, TValue value)
        {
            _rowCount++;
            if (_data == null)
            {
                _data = value;
                return;
            }
            Log.Error($"{Name} 는 단일 행 테이블인데 행이 여러 개다");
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

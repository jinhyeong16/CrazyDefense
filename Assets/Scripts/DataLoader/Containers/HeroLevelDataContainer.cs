using System.Collections.Generic;

namespace Game.DataLoader
{
    public class HeroLevelDataContainer : HeroLevelDataDictionaryContainer
    {
        private Dictionary<(GradeType, int), HeroLevelData> _gradeLevelDict;

        public int MaxLevel { get; private set; }

        // 현재 레벨에서 다음 레벨로 올리는 데 드는 값. 최대 레벨이면 null
        public HeroLevelData GetNeed(GradeType grade, int level)
        {
            return _gradeLevelDict.TryGetValue((grade, level), out var data) ? data : null;
        }

        public override void Clear()
        {
            _gradeLevelDict?.Clear();
            MaxLevel = 1;
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _gradeLevelDict = new Dictionary<(GradeType, int), HeroLevelData>(count);
            MaxLevel = 1;
        }

        protected override void SubCollectionAdd(int key, HeroLevelData value)
        {
            base.SubCollectionAdd(key, value);

            _gradeLevelDict[(value.GradeType, value.Level)] = value;
            if (value.Level + 1 > MaxLevel)
            {
                MaxLevel = value.Level + 1;
            }
        }
    }
}

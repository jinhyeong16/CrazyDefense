using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class HeroDataContainer : HeroDataDictionaryContainer
    {
        private Dictionary<GradeType, List<HeroData>> _gradeTypeHeroListDict;
        private List<HeroData> _rouletteHeroList;
        private List<HeroData> _mythicHeroList;

        public IReadOnlyList<HeroData> RouletteHeroList => _rouletteHeroList;
        public IReadOnlyList<HeroData> MythicHeroList => _mythicHeroList;

        public IReadOnlyList<HeroData> GetGradeList(GradeType gradeType)
        {
            return _gradeTypeHeroListDict[gradeType];
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var builder = new StringBuilder();
            for(int i = 0; i < _mythicHeroList.Count; ++i)
            {
                var hero = _mythicHeroList[i];
                if (hero.MaterialHeroIdArray == null || hero.MaterialHeroIdArray.Length == 0)
                {
                    builder.AppendLine($"Id {hero.Id} 신화인데 MaterialHeroIdArray 가 비었다");
                    continue;
                }
                for(int j = 0; j < hero.MaterialHeroIdArray.Length; ++j)
                {
                    if (ContainsKey(hero.MaterialHeroIdArray[j]) == false)
                    {
                        builder.AppendLine($"Id {hero.Id} 재료 {hero.MaterialHeroIdArray[j]} 가 없다");
                    }
                }
            }
            errorMessage = builder.ToString();
            return errorMessage.Length == 0;
        }

        public override void Clear()
        {
            _gradeTypeHeroListDict?.Clear();
            _rouletteHeroList?.Clear();
            _mythicHeroList?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _gradeTypeHeroListDict = new Dictionary<GradeType, List<HeroData>>(5);
            _rouletteHeroList = new List<HeroData>(count);
            _mythicHeroList = new List<HeroData>(count);
        }

        protected override void SubCollectionAdd(int key, HeroData value)
        {
            base.SubCollectionAdd(key, value);

            if (_gradeTypeHeroListDict.TryGetValue(value.GradeType, out var list) == false)
            {
                list = new List<HeroData>(8);
                _gradeTypeHeroListDict.Add(value.GradeType, list);
            }
            list.Add(value);

            if (value.GradeType == GradeType.Mythic)
            {
                _mythicHeroList.Add(value);
                return;
            }
            _rouletteHeroList.Add(value);
        }
    }
}

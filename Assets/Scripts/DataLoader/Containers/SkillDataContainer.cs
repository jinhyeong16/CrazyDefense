using System.Collections.Generic;

namespace Game.DataLoader
{
    public class SkillDataContainer : SkillDataDictionaryContainer
    {
        private static readonly IReadOnlyList<SkillData> EmptyList = new List<SkillData>(0);

        private Dictionary<int, List<SkillData>> _heroIdSkillListDict;

        public IReadOnlyList<SkillData> GetHeroList(int heroId)
        {
            return _heroIdSkillListDict.TryGetValue(heroId, out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _heroIdSkillListDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _heroIdSkillListDict = new Dictionary<int, List<SkillData>>(64);
        }

        protected override void SubCollectionAdd(int key, SkillData value)
        {
            base.SubCollectionAdd(key, value);

            if (_heroIdSkillListDict.TryGetValue(value.HeroId, out var list) == false)
            {
                list = new List<SkillData>(6);
                _heroIdSkillListDict.Add(value.HeroId, list);
            }
            list.Add(value);
        }
    }
}

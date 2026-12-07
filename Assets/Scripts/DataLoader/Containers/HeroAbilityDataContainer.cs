using System.Collections.Generic;

namespace Game.DataLoader
{
    public class HeroAbilityDataContainer : HeroAbilityDataDictionaryContainer
    {
        private static readonly IReadOnlyList<HeroAbilityData> EmptyList = new List<HeroAbilityData>(0);

        private Dictionary<int, List<HeroAbilityData>> _heroIdAbilityListDict;

        public IReadOnlyList<HeroAbilityData> GetHeroList(int heroId)
        {
            return _heroIdAbilityListDict.TryGetValue(heroId, out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _heroIdAbilityListDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _heroIdAbilityListDict = new Dictionary<int, List<HeroAbilityData>>(64);
        }

        protected override void SubCollectionAdd(int key, HeroAbilityData value)
        {
            base.SubCollectionAdd(key, value);

            if (_heroIdAbilityListDict.TryGetValue(value.HeroId, out var list) == false)
            {
                list = new List<HeroAbilityData>(6);
                _heroIdAbilityListDict.Add(value.HeroId, list);
            }
            list.Add(value);
        }
    }
}

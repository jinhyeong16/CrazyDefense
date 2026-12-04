using System.Collections.Generic;

namespace Game.DataLoader
{
    public class RaceDataContainer : RaceDataDictionaryContainer
    {
        private Dictionary<RaceType, RaceData> _raceTypeDict;

        public RaceData Get(RaceType raceType)
        {
            return _raceTypeDict[raceType];
        }

        public override void Clear()
        {
            _raceTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _raceTypeDict = new Dictionary<RaceType, RaceData>(count);
        }

        protected override void SubCollectionAdd(int key, RaceData value)
        {
            base.SubCollectionAdd(key, value);

            _raceTypeDict.Add(value.RaceType, value);
        }
    }
}

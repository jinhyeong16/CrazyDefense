using System.Collections.Generic;

namespace Game.DataLoader
{
    public class RouletteLineDataContainer : RouletteLineDataDictionaryContainer
    {
        private Dictionary<RouletteLineType, RouletteLineData> _lineTypeDict;

        public RouletteLineData Get(RouletteLineType lineType)
        {
            return _lineTypeDict[lineType];
        }

        public override void Clear()
        {
            _lineTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _lineTypeDict = new Dictionary<RouletteLineType, RouletteLineData>(count);
        }

        protected override void SubCollectionAdd(int key, RouletteLineData value)
        {
            base.SubCollectionAdd(key, value);

            _lineTypeDict.Add(value.RouletteLineType, value);
        }
    }
}

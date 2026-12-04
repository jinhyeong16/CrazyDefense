using System.Collections.Generic;

namespace Game.DataLoader
{
    public class WaveGroupDataContainer : WaveGroupDataDictionaryContainer
    {
        private Dictionary<int, List<WaveGroupData>> _waveIdGroupListDict;

        public IReadOnlyList<WaveGroupData> GetWaveList(int waveId)
        {
            return _waveIdGroupListDict[waveId];
        }

        public override void Clear()
        {
            _waveIdGroupListDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _waveIdGroupListDict = new Dictionary<int, List<WaveGroupData>>(16);
        }

        protected override void SubCollectionAdd(int key, WaveGroupData value)
        {
            base.SubCollectionAdd(key, value);

            if (_waveIdGroupListDict.TryGetValue(value.WaveId, out var list) == false)
            {
                list = new List<WaveGroupData>(4);
                _waveIdGroupListDict.Add(value.WaveId, list);
            }
            list.Add(value);
        }
    }
}

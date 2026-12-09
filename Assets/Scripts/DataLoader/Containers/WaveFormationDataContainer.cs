using System.Collections.Generic;

namespace Game.DataLoader
{
    public class WaveFormationDataContainer : WaveFormationDataDictionaryContainer
    {
        private static readonly IReadOnlyList<WaveFormationData> EmptyList = new List<WaveFormationData>(0);

        private Dictionary<(int, int), List<WaveFormationData>> _waveDict;

        public IReadOnlyList<WaveFormationData> GetList(int stageNumber, int wave)
        {
            return _waveDict.TryGetValue((stageNumber, wave), out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _waveDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _waveDict = new Dictionary<(int, int), List<WaveFormationData>>(300);
        }

        protected override void SubCollectionAdd(int key, WaveFormationData value)
        {
            base.SubCollectionAdd(key, value);

            if (_waveDict.TryGetValue((value.StageNumber, value.Wave), out var list) == false)
            {
                list = new List<WaveFormationData>(25);
                _waveDict.Add((value.StageNumber, value.Wave), list);
            }
            list.Add(value);
        }
    }
}

using System.Collections.Generic;

namespace Game.DataLoader
{
    public class AttackStyleDataContainer : AttackStyleDataDictionaryContainer
    {
        private Dictionary<AttackStyleType, AttackStyleData> _attackStyleTypeDict;

        public AttackStyleData Get(AttackStyleType attackStyleType)
        {
            return _attackStyleTypeDict[attackStyleType];
        }

        public override void Clear()
        {
            _attackStyleTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _attackStyleTypeDict = new Dictionary<AttackStyleType, AttackStyleData>(count);
        }

        protected override void SubCollectionAdd(int key, AttackStyleData value)
        {
            base.SubCollectionAdd(key, value);

            _attackStyleTypeDict.Add(value.AttackStyleType, value);
        }
    }
}

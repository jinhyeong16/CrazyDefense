using System.Collections.Generic;

namespace Game.DataLoader
{
    public class GradeDataContainer : GradeDataDictionaryContainer
    {
        private Dictionary<GradeType, GradeData> _gradeTypeDict;

        public GradeData Get(GradeType gradeType)
        {
            return _gradeTypeDict[gradeType];
        }

        public override void Clear()
        {
            _gradeTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _gradeTypeDict = new Dictionary<GradeType, GradeData>(count);
        }

        protected override void SubCollectionAdd(int key, GradeData value)
        {
            base.SubCollectionAdd(key, value);

            _gradeTypeDict.Add(value.GradeType, value);
        }
    }
}

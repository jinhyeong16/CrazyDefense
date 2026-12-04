using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ProjectileDataContainer : ProjectileDataDictionaryContainer
    {
        private Dictionary<ProjectileType, ProjectileData> _projectileTypeDict;

        public ProjectileData Get(ProjectileType projectileType)
        {
            return _projectileTypeDict[projectileType];
        }

        public override void Clear()
        {
            _projectileTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _projectileTypeDict = new Dictionary<ProjectileType, ProjectileData>(count);
        }

        protected override void SubCollectionAdd(int key, ProjectileData value)
        {
            base.SubCollectionAdd(key, value);

            _projectileTypeDict.Add(value.ProjectileType, value);
        }
    }
}

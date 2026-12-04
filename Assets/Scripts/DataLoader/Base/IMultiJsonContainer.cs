using System.Collections.Generic;

namespace Game.DataLoader
{
    public interface IMultiJsonContainer
    {
        void LoadJsonSet(IReadOnlyDictionary<string, string> jsonByName);
    }
}

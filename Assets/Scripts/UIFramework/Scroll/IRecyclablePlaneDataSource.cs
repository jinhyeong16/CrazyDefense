using UnityEngine;

namespace Game.UIFramework
{
    public interface IRecyclablePlaneDataSource
    {
        int GetItemCount();

        void GetItemCell(int index, out Vector2 cell, out Vector2Int span);

        void CreateCell(IRecyclableItem item, int index);
    }
}

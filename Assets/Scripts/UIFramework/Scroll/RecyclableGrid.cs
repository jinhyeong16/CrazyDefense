using UnityEngine;
using UnityEngine.Serialization;

namespace Game.UIFramework
{
    public enum GridConstraintType
    {
        Flexible,

        FixedCount,
    }

    public class RecyclableGrid : RecyclableScrollBase
    {
        [SerializeField] private GridConstraintType _constraint = GridConstraintType.FixedCount;
        [FormerlySerializedAs("_columns")]
        [SerializeField] private int _constraintCount = 2;

        protected override int ResolveCrossCount(float usableCross)
        {
            if (_constraint == GridConstraintType.FixedCount || CellSizeMode != CellSizeModeType.Free)
            {
                return Mathf.Max(1, _constraintCount);
            }

            var step = CellSizeSetting[IsVertical ? 0 : 1] + CrossSpacing;
            if (step <= 0f)
            {
                return 1;
            }
            return Mathf.Max(1, Mathf.FloorToInt((usableCross + CrossSpacing) / step));
        }
    }
}

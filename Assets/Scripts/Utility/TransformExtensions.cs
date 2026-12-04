using UnityEngine;

namespace Game.Utility
{
    public static class TransformExtensions
    {
        public static void ResetAnchoredPos(this RectTransform rectTransform)
        {
            rectTransform.anchoredPosition3D = Vector3.zero;
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.localScale = Vector3.one;
        }
    }
}

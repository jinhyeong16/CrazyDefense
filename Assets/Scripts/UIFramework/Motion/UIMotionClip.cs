using System;
using Game.Utility;
using UnityEngine;

namespace Game.UIFramework
{
    [Serializable]
    public abstract class UIMotionClip
    {
        public abstract TweenHandle PlayOpen(RectTransform root, Vector3 baseScale, Vector2 basePosition);

        public virtual TweenHandle PlayOpen(
            RectTransform root, Vector3 baseScale, Vector2 basePosition, float direction)
        {
            return PlayOpen(root, baseScale, basePosition);
        }

        public abstract TweenHandle PlayClose(RectTransform root, Vector3 baseScale, Vector2 basePosition);
    }
}

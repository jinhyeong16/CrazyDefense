using System;
using Game.Utility;
using UnityEngine;

namespace Game.UIFramework
{
    [Serializable]
    public class SlideSideMotionClip : UIMotionClip
    {
        [SerializeField] private float _duration = 0.2f;

        [SerializeField] private float _fromOffset = 1080f;

        public override TweenHandle PlayOpen(RectTransform root, Vector3 baseScale, Vector2 basePosition)
        {
            return PlayOpen(root, baseScale, basePosition, 0f);
        }

        public override TweenHandle PlayOpen(RectTransform root, Vector3 baseScale, Vector2 basePosition, float direction)
        {
            root.localScale = baseScale;
            root.anchoredPosition = basePosition;
            if (direction == 0f)
            {
                return null;
            }
            var from = basePosition + Vector2.right * (_fromOffset * Mathf.Sign(direction));
            root.anchoredPosition = from;
            return Tween.Play(_duration, t => root.anchoredPosition = Vector2.LerpUnclamped(from, basePosition, t))
                .SetEase(EaseType.OutCubic);
        }

        public override TweenHandle PlayClose(RectTransform root, Vector3 baseScale, Vector2 basePosition)
        {
            return null;
        }
    }
}

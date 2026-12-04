using System;
using Game.Utility;
using UnityEngine;

namespace Game.UIFramework
{
    [Serializable]
    public class SlideUpMotionClip : UIMotionClip
    {
        [SerializeField] private float _duration = 0.22f;

        [SerializeField] private float _closeDuration = 0.13f;

        [SerializeField] private float _fromOffset = 220f;

        public override TweenHandle PlayOpen(RectTransform root, Vector3 baseScale, Vector2 basePosition)
        {
            var from = basePosition + Vector2.down * _fromOffset;
            root.localScale = baseScale;
            root.anchoredPosition = from;
            return Tween.Play(_duration, t => root.anchoredPosition = Vector2.LerpUnclamped(from, basePosition, t))
                .SetEase(EaseType.OutCubic);
        }

        public override TweenHandle PlayClose(RectTransform root, Vector3 baseScale, Vector2 basePosition)
        {
            var from = root.anchoredPosition;
            var to = basePosition + Vector2.down * _fromOffset;
            return Tween.Play(_closeDuration, t => root.anchoredPosition = Vector2.LerpUnclamped(from, to, t))
                .SetEase(EaseType.InQuad);
        }
    }
}

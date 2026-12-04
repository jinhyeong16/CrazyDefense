using System;
using Game.Utility;
using UnityEngine;

namespace Game.UIFramework
{
    [Serializable]
    public class PopMotionClip : UIMotionClip
    {
        [SerializeField] private float _duration = 0.22f;

        [SerializeField] private float _closeDuration = 0.13f;

        [SerializeField] private float _fromScale = 0.86f;

        public override TweenHandle PlayOpen(RectTransform root, Vector3 baseScale, Vector2 basePosition)
        {
            var from = baseScale * _fromScale;
            root.anchoredPosition = basePosition;
            root.localScale = from;
            return Tween.Play(_duration, t => root.localScale = Vector3.LerpUnclamped(from, baseScale, t))
                .SetEase(EaseType.OutBack);
        }

        public override TweenHandle PlayClose(RectTransform root, Vector3 baseScale, Vector2 basePosition)
        {
            var from = root.localScale;
            var to = baseScale * _fromScale;
            return Tween.Play(_closeDuration, t => root.localScale = Vector3.LerpUnclamped(from, to, t))
                .SetEase(EaseType.InQuad);
        }
    }
}

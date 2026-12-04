using System;
using Game.Utility;
using UnityEngine;

namespace Game.UIFramework
{
    [Serializable]
    public class FingerTapMotionClip : UIMotionClip
    {
        [SerializeField] private float _cycleSeconds;

        [SerializeField] private Vector2 _tapOffset;

        [SerializeField] private float _tapScale;

        public override TweenHandle PlayOpen(RectTransform root, Vector3 baseScale, Vector2 basePosition)
        {
            return Tween.Loop(elapsed =>
            {
                var t = Mathf.Repeat(elapsed, _cycleSeconds) / _cycleSeconds;
                var k = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f);
                root.anchoredPosition = basePosition + _tapOffset * k;
                var scale = Mathf.Lerp(1f, _tapScale, k);
                root.localScale = new Vector3(baseScale.x * scale, baseScale.y * scale, baseScale.z);
            });
        }

        public override TweenHandle PlayClose(RectTransform root, Vector3 baseScale, Vector2 basePosition)
        {
            return null;
        }
    }
}

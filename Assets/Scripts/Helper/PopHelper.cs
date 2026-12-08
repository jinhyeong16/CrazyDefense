using UnityEngine;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.UI
{
    // 뽀잉 연출 공용 코드. 0 → 0.8 → 1.2 → 1.0 으로 통통 튀며 자리를 잡는다. 값은 GameConfigData 의 Pop, Press 로 시작하는 것들
    public static class PopHelper
    {
        // shortcut: 곡선을 한 번만 만든다, Pop 값을 바꾸면 도메인 리로드나 에디터 재시작 뒤에 반영된다
        private static AnimationCurve _curve;

        private static GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public static float Seconds => Config.PopSeconds;

        private static AnimationCurve Curve
        {
            get
            {
                if (_curve != null)
                {
                    return _curve;
                }

                var config = Config;
                _curve = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(config.PopMidRate, config.PopMidScale),
                    new Keyframe(config.PopPeakRate, config.PopPeakScale),
                    new Keyframe(1f, 1f));
                for(int i = 0; i < _curve.length; ++i)
                {
                    _curve.SmoothTangents(i, 0f);
                }
                return _curve;
            }
        }

        // rate 0~1 에 해당하는 크기 배율. from 이 0 이면 맨 처음부터 튀어나오고, 0.9 처럼 주면 그 크기에서 살짝만 튄다
        public static float Evaluate(float rate, float from = 0f)
        {
            return from + (1f - from) * Curve.Evaluate(rate);
        }

        public static TweenHandle Play(Transform target, Vector3 baseScale, float from = 0f)
        {
            return Run(target, baseScale, from, Config.PopSeconds);
        }

        public static TweenHandle Press(Transform target, Vector3 baseScale)
        {
            Tween.Kill(target);
            var start = target.localScale;
            var end = baseScale * Config.PressScale;
            return Tween.Play(Config.PressDownSeconds, rate => target.localScale = Vector3.LerpUnclamped(start, end, rate))
                .SetEase(EaseType.OutQuad).SetLink(target);
        }

        public static TweenHandle Release(Transform target, Vector3 baseScale)
        {
            return Run(target, baseScale, target.localScale.x / baseScale.x, Config.PressReleaseSeconds);
        }

        private static TweenHandle Run(Transform target, Vector3 baseScale, float from, float seconds)
        {
            Tween.Kill(target);
            target.localScale = baseScale * Evaluate(0f, from);
            return Tween.Play(seconds, rate => target.localScale = baseScale * Evaluate(rate, from)).SetLink(target);
        }
    }
}

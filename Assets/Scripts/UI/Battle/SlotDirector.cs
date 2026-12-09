using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.UI
{
    public class SlotDirector : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        private static readonly Vector2[] ShakeOffsetArray =
        {
            Vector2.zero, new Vector2(1f, -0.6f), new Vector2(-1f, 1f), new Vector2(0.6f, 0.4f), new Vector2(-0.4f, -0.3f), Vector2.zero,
        };

        [SerializeField] private RectTransform _machine;
        [SerializeField] private CanvasGroup _flashGroup;
        [SerializeField] private CanvasGroup _dimGroup;
        [SerializeField] private CanvasGroup _frameGlow;

        private TweenHandle _glowHandle;
        private Vector2 _origin;
        private float _shakeDistance;
        private float _baseScale = 1f;
        private float _scale = 1f;
        private float _glowPhase;
        private float _glowElapsed;
        private bool _isReach;

        public void ResetView()
        {
            Tween.Kill(this);
            Tween.Kill(_machine);
            Tween.Kill(_flashGroup);
            Tween.Kill(_dimGroup);
            Tween.Kill(_frameGlow);
            _glowHandle?.Kill();
            _glowHandle = null;
            _isReach = false;
            _baseScale = 1f;
            _scale = 1f;
            _machine.anchoredPosition = _origin;
            _machine.localScale = Vector3.one;
            _flashGroup.alpha = 0f;
            _dimGroup.alpha = 0f;
            _frameGlow.alpha = 0f;
        }

        public void BeginSpin()
        {
            _isReach = false;
            SetFocus(Config.SlotDirectorSpinScale, 0f);
            Tween.Kill(_frameGlow);
            if (_glowHandle == null || _glowHandle.Done)
            {
                _glowPhase = 0f;
                _glowElapsed = 0f;
                _glowHandle = Tween.Loop(HandleGlow).SetLink(this);
            }
        }

        public void SetReach(bool isReach)
        {
            _isReach = isReach;
            SetFocus(isReach ? Config.SlotDirectorReachScale : Config.SlotDirectorSpinScale, isReach ? Config.SlotDirectorReachDimAlpha : 0f);
        }

        public void EndSpin()
        {
            _isReach = false;
            SetFocus(1f, 0f);
            EndGlow();
        }

        public void EndGlow()
        {
            if (_glowHandle == null)
            {
                return;
            }
            _glowHandle.Kill();
            _glowHandle = null;
            Tween.Fade(_frameGlow, 0f, Config.SlotDirectorFrameGlowFadeSeconds).SetLink(_frameGlow);
        }

        public void ShakeSmall()
        {
            Shake(Config.SlotDirectorSmallShakeDistance, Config.SlotDirectorSmallShakeSeconds);
        }

        public void ShakeBig()
        {
            Shake(Config.SlotDirectorBigShakeDistance, Config.SlotDirectorBigShakeSeconds);
        }

        public void Flash()
        {
            Tween.Kill(_flashGroup);
            _flashGroup.alpha = Config.SlotDirectorFlashAlpha;
            Tween.Fade(_flashGroup, 0f, Config.SlotDirectorFlashSeconds).SetEase(EaseType.OutQuad).SetLink(_flashGroup);
            Tween.Value(Config.SlotDirectorPunchScale, 1f, Config.SlotDirectorPunchSeconds, HandlePunch).SetEase(EaseType.OutCubic).SetLink(this);
        }

        protected override void Awake()
        {
            base.Awake();
            _origin = _machine.anchoredPosition;
        }

        private void SetFocus(float scale, float dimAlpha)
        {
            Tween.Kill(_machine);
            Tween.Kill(_dimGroup);
            Tween.Value(_baseScale, scale, Config.SlotDirectorFocusSeconds, HandleFocus).SetEase(EaseType.OutCubic).SetLink(_machine);
            Tween.Fade(_dimGroup, dimAlpha, Config.SlotDirectorFocusSeconds).SetLink(_dimGroup);
        }

        private void Shake(float distance, float seconds)
        {
            _shakeDistance = distance;
            Tween.Play(seconds, HandleShake).SetLink(this);
        }

        private void HandleFocus(float scale)
        {
            _baseScale = scale;
            _machine.localScale = Vector3.one * (_baseScale * _scale);
        }

        private void HandlePunch(float scale)
        {
            _scale = scale;
            _machine.localScale = Vector3.one * (_baseScale * _scale);
        }

        private void HandleShake(float rate)
        {
            var position = rate * (ShakeOffsetArray.Length - 1);
            var index = Mathf.Min(ShakeOffsetArray.Length - 2, (int)position);
            _machine.anchoredPosition = _origin + Vector2.Lerp(ShakeOffsetArray[index], ShakeOffsetArray[index + 1], position - index) * _shakeDistance;
        }

        private void HandleGlow(float elapsed)
        {
            _glowPhase += (elapsed - _glowElapsed) / (_isReach ? Config.SlotDirectorReachFrameGlowPulseSeconds : Config.SlotDirectorFrameGlowPulseSeconds);
            _glowElapsed = elapsed;
            _frameGlow.alpha = Mathf.Lerp(Config.SlotDirectorFrameGlowMinimumAlpha, Config.SlotDirectorFrameGlowMaximumAlpha, 0.5f - 0.5f * Mathf.Cos(_glowPhase * Mathf.PI * 2f));
        }
    }
}

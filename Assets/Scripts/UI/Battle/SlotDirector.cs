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
        [SerializeField] private RectTransform _bulbRoot;

        private SlotBulb[] _bulbArray;
        private TweenHandle _bulbHandle;
        private Vector2 _origin;
        private float _shakeDistance;
        private float _baseScale = 1f;
        private float _scale = 1f;
        private float _bulbPhase;
        private float _bulbElapsed;
        private bool _isReach;

        public void ResetView()
        {
            Tween.Kill(this);
            Tween.Kill(_machine);
            Tween.Kill(_flashGroup);
            Tween.Kill(_dimGroup);
            _bulbHandle = null;
            _isReach = false;
            _baseScale = 1f;
            _scale = 1f;
            _machine.anchoredPosition = _origin;
            _machine.localScale = Vector3.one;
            _flashGroup.alpha = 0f;
            _dimGroup.alpha = 0f;
            SetBulbs(0f, false);
        }

        public void BeginSpin()
        {
            _isReach = false;
            SetFocus(Config.SlotDirectorSpinScale, 0f);
            if (_bulbHandle == null || _bulbHandle.Done)
            {
                _bulbPhase = 0f;
                _bulbElapsed = 0f;
                _bulbHandle = Tween.Loop(HandleBulb).SetLink(this);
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
            Tween.Delay(Config.SlotDirectorBulbOffDelaySeconds, HandleBulbOff).SetLink(this);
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

            // 윗줄은 왼쪽에서 오른쪽, 아랫줄은 오른쪽에서 왼쪽으로 놓아 불빛이 한 바퀴 돈다.
            var half = _bulbRoot.rect.size / 2f - new Vector2(Config.SlotDirectorBulbMarginX, Config.SlotDirectorBulbMarginY);
            _bulbArray = new SlotBulb[Config.SlotDirectorBulbRowCount * 2];
            for(int i = 0; i < _bulbArray.Length; ++i)
            {
                var isTop = i < Config.SlotDirectorBulbRowCount;
                var rate = (isTop ? i : _bulbArray.Length - 1 - i) / (float)(Config.SlotDirectorBulbRowCount - 1);
                _bulbArray[i] = SlotBulb.Auto.CreateForUI(_bulbRoot);
                _bulbArray[i].RectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-half.x, half.x, rate), isTop ? half.y : -half.y);
            }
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

        private void SetBulbs(float phase, bool isOn)
        {
            for(int i = 0; i < _bulbArray.Length; ++i)
            {
                var rate = Mathf.Repeat(phase + i / (float)_bulbArray.Length * 2f, 1f);
                _bulbArray[i].SetAlpha(isOn && rate < Config.SlotDirectorBulbOnRate ? 1f : Config.SlotDirectorBulbOffAlpha);
            }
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

        private void HandleBulb(float elapsed)
        {
            _bulbPhase += (elapsed - _bulbElapsed) / (_isReach ? Config.SlotDirectorReachBulbCycleSeconds : Config.SlotDirectorBulbCycleSeconds);
            _bulbElapsed = elapsed;
            SetBulbs(_bulbPhase, true);
        }

        private void HandleBulbOff()
        {
            if (BattleHelper.Manager.IsSpinning)
            {
                return;
            }
            _bulbHandle?.Kill();
            _bulbHandle = null;
            SetBulbs(0f, false);
        }
    }
}

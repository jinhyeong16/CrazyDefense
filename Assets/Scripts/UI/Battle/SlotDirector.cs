using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class SlotDirector : BaseComponent
    {
        private static readonly Vector2[] ShakeOffsetArray =
        {
            Vector2.zero, new Vector2(1f, -0.6f), new Vector2(-1f, 1f), new Vector2(0.6f, 0.4f), new Vector2(-0.4f, -0.3f), Vector2.zero,
        };

        [SerializeField] private RectTransform _machine;
        [SerializeField] private CanvasGroup _flashGroup;
        [SerializeField] private CanvasGroup _dimGroup;
        [SerializeField] private RectTransform _bulbRoot;
        [SerializeField] private int _bulbRowCount = 14;
        [SerializeField] private Vector2 _bulbMargin = new Vector2(26f, 9f);
        [Header("Shake")]
        [SerializeField] private float _smallShakeSeconds = 0.18f;
        [SerializeField] private float _smallShakeDistance = 12f;
        [SerializeField] private float _bigShakeSeconds = 0.45f;
        [SerializeField] private float _bigShakeDistance = 30f;
        [Header("Focus")]
        [SerializeField] private float _spinScale = 1.02f;
        [SerializeField] private float _reachScale = 1.05f;
        [SerializeField] private float _focusSeconds = 0.35f;
        [SerializeField] private float _reachDimAlpha = 0.5f;
        [SerializeField] private float _punchScale = 1.08f;
        [SerializeField] private float _punchSeconds = 0.3f;
        [Header("Flash")]
        [SerializeField] private float _flashAlpha = 0.7f;
        [SerializeField] private float _flashSeconds = 0.35f;
        [Header("Bulb")]
        [SerializeField] private float _bulbCycleSeconds = 0.7f;
        [SerializeField] private float _reachBulbCycleSeconds = 0.28f;
        [SerializeField] private float _bulbOnRate = 0.3f;
        [SerializeField] private float _bulbOffAlpha = 0.2f;
        [SerializeField] private float _bulbOffDelaySeconds = 0.9f;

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
            SetFocus(_spinScale, 0f);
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
            SetFocus(isReach ? _reachScale : _spinScale, isReach ? _reachDimAlpha : 0f);
        }

        public void EndSpin()
        {
            _isReach = false;
            SetFocus(1f, 0f);
            Tween.Delay(_bulbOffDelaySeconds, HandleBulbOff).SetLink(this);
        }

        public void ShakeSmall()
        {
            Shake(_smallShakeDistance, _smallShakeSeconds);
        }

        public void ShakeBig()
        {
            Shake(_bigShakeDistance, _bigShakeSeconds);
        }

        public void Flash()
        {
            Tween.Kill(_flashGroup);
            _flashGroup.alpha = _flashAlpha;
            Tween.Fade(_flashGroup, 0f, _flashSeconds).SetEase(EaseType.OutQuad).SetLink(_flashGroup);
            Tween.Value(_punchScale, 1f, _punchSeconds, HandlePunch).SetEase(EaseType.OutCubic).SetLink(this);
        }

        protected override void Awake()
        {
            base.Awake();
            _origin = _machine.anchoredPosition;

            // 윗줄은 왼쪽에서 오른쪽, 아랫줄은 오른쪽에서 왼쪽으로 놓아 불빛이 한 바퀴 돈다.
            var half = _bulbRoot.rect.size / 2f - _bulbMargin;
            _bulbArray = new SlotBulb[_bulbRowCount * 2];
            for(int i = 0; i < _bulbArray.Length; ++i)
            {
                var isTop = i < _bulbRowCount;
                var rate = (isTop ? i : _bulbArray.Length - 1 - i) / (float)(_bulbRowCount - 1);
                _bulbArray[i] = SlotBulb.Auto.CreateForUI(_bulbRoot);
                _bulbArray[i].RectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-half.x, half.x, rate), isTop ? half.y : -half.y);
            }
        }

        private void SetFocus(float scale, float dimAlpha)
        {
            Tween.Kill(_machine);
            Tween.Kill(_dimGroup);
            Tween.Value(_baseScale, scale, _focusSeconds, HandleFocus).SetEase(EaseType.OutCubic).SetLink(_machine);
            Tween.Fade(_dimGroup, dimAlpha, _focusSeconds).SetLink(_dimGroup);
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
                _bulbArray[i].SetAlpha(isOn && rate < _bulbOnRate ? 1f : _bulbOffAlpha);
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
            _bulbPhase += (elapsed - _bulbElapsed) / (_isReach ? _reachBulbCycleSeconds : _bulbCycleSeconds);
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

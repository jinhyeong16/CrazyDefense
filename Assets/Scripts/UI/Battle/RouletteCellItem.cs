using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class RouletteCellItem : BaseComponent
    {
        public static readonly PrefabAuto<RouletteCellItem> Auto = PrefabAuto.Get<RouletteCellItem>("UI/Components/RouletteCellItem");

        [SerializeField] private Image _icon;
        [SerializeField] private Image _winGlow;
        [SerializeField] private GameObject _hotMark;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Color _idleColor = new Color(0.6f, 0.6f, 0.66f, 1f);
        [SerializeField] private Color _litColor = Color.white;
        [SerializeField] private float _loseAlpha = 0.4f;
        [SerializeField] private float _popScale = 0.8f;
        [SerializeField] private float _winScale = 1.05f;
        [SerializeField] private float _popSeconds = 0.5f;
        [SerializeField] private float _hotPulseSeconds = 0.32f;
        [SerializeField] private float _hotPulseScale = 1.06f;
        [SerializeField] private float _glowPulseSeconds = 0.9f;
        [SerializeField] private float _glowMinimumAlpha = 0.65f;
        [SerializeField] private float _blurStretch = 1.5f;
        [SerializeField] private float _blurAlpha = 0.6f;

        private bool _isBlur;

        public void SetSymbol(Sprite sprite)
        {
            _icon.sprite = sprite;
            _icon.color = _idleColor;
        }

        public void SetBlur(bool isBlur)
        {
            if (_isBlur == isBlur)
            {
                return;
            }
            _isBlur = isBlur;
            _icon.rectTransform.localScale = new Vector3(1f, isBlur ? _blurStretch : 1f, 1f);
            _icon.canvasRenderer.SetAlpha(isBlur ? _blurAlpha : 1f);
        }

        public void SetState(bool isWin, bool isHot, bool isLose)
        {
            Tween.Kill(this);
            RectTransform.localScale = Vector3.one;
            _winGlow.gameObject.SetActive(isWin);
            _hotMark.SetActive(isHot);
            _icon.color = isWin || isHot ? _litColor : _idleColor;
            _group.alpha = isLose ? _loseAlpha : 1f;
            if (isWin)
            {
                Tween.Value(_popScale, _winScale, _popSeconds, HandleScale).SetEase(EaseType.OutBack).SetLink(this);
                Tween.Loop(HandleGlow).SetLink(this);
            }
            if (isHot)
            {
                Tween.Loop(HandleHotPulse).SetLink(this);
            }
        }

        private void HandleScale(float scale)
        {
            RectTransform.localScale = Vector3.one * scale;
        }

        private void HandleGlow(float elapsed)
        {
            var color = _winGlow.color;
            color.a = Mathf.Lerp(_glowMinimumAlpha, 1f, 0.5f + 0.5f * Mathf.Cos(elapsed / _glowPulseSeconds * Mathf.PI * 2f));
            _winGlow.color = color;
        }

        private void HandleHotPulse(float elapsed)
        {
            RectTransform.localScale = Vector3.one * Mathf.Lerp(1f, _hotPulseScale, Mathf.PingPong(elapsed / _hotPulseSeconds, 1f));
        }
    }
}

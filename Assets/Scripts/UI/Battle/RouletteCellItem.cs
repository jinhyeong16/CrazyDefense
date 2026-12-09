using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.UI
{
    public class RouletteCellItem : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public static readonly PrefabAuto<RouletteCellItem> Auto = PrefabAuto.Get<RouletteCellItem>("UI/Components/RouletteCellItem");

        [SerializeField] private Image _icon;
        [SerializeField] private Image _winGlow;
        [SerializeField] private GameObject _hotMark;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Color _idleColor = new Color(0.6f, 0.6f, 0.66f, 1f);
        [SerializeField] private Color _litColor = Color.white;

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
            _icon.rectTransform.localScale = new Vector3(1f, isBlur ? Config.RouletteCellBlurStretch : 1f, 1f);
            _icon.canvasRenderer.SetAlpha(isBlur ? Config.RouletteCellBlurAlpha : 1f);
        }

        public void SetState(bool isWin, bool isHot, bool isLose)
        {
            Tween.Kill(this);
            RectTransform.localScale = Vector3.one;
            _winGlow.gameObject.SetActive(isWin);
            _hotMark.SetActive(isHot);
            _icon.color = isWin || isHot ? _litColor : _idleColor;
            _group.alpha = isLose ? Config.RouletteCellLoseAlpha : 1f;
            if (isWin)
            {
                Tween.Value(Config.RouletteCellPopScale, Config.RouletteCellWinScale, Config.PopSeconds, HandleScale).SetEase(EaseType.OutBack).SetLink(this);
                Tween.Loop(HandleGlow).SetLink(this);
            }
            if (isHot)
            {
                Tween.Loop(HandleHotPulse).SetLink(this);
            }
        }

        public void FadeOut()
        {
            if (_winGlow.gameObject.activeSelf == false && _hotMark.activeSelf == false && _group.alpha >= 1f && RectTransform.localScale == Vector3.one)
            {
                return;
            }
            Tween.Kill(this);
            var glowAlpha = _winGlow.color.a;
            var groupAlpha = _group.alpha;
            var scale = RectTransform.localScale.x;
            _hotMark.SetActive(false);
            Tween.Value(1f, 0f, Config.RouletteCellFadeSeconds, rate =>
            {
                var color = _winGlow.color;
                color.a = glowAlpha * rate;
                _winGlow.color = color;
                _group.alpha = Mathf.Lerp(1f, groupAlpha, rate);
                RectTransform.localScale = Vector3.one * Mathf.Lerp(1f, scale, rate);
            }).SetOnComplete(() =>
            {
                _winGlow.gameObject.SetActive(false);
                _icon.color = _idleColor;
            }).SetLink(this);
        }

        private void HandleScale(float scale)
        {
            RectTransform.localScale = Vector3.one * scale;
        }

        private void HandleGlow(float elapsed)
        {
            var color = _winGlow.color;
            color.a = Mathf.Lerp(Config.RouletteCellGlowMinimumAlpha, 1f, 0.5f + 0.5f * Mathf.Cos(elapsed / Config.RouletteCellGlowPulseSeconds * Mathf.PI * 2f));
            _winGlow.color = color;
        }

        private void HandleHotPulse(float elapsed)
        {
            RectTransform.localScale = Vector3.one * Mathf.Lerp(1f, Config.RouletteCellHotPulseScale, Mathf.PingPong(elapsed / Config.RouletteCellHotPulseSeconds, 1f));
        }
    }
}

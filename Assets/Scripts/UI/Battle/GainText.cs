using TMPro;
using UnityEngine;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class GainText : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public const string Path = "UI/Components/GainText";

        [SerializeField] private TextMeshProUGUI _text;

        private Vector3 _origin;
        private float _rise;
        private Color _color;

        public void Play(string value, Vector3 position)
        {
            _text.text = value;
            _color = HeroHelper.ParseColor(Config.GainTextColor);
            _origin = position;
            _rise = Config.GainTextRise * CachedTransform.parent.lossyScale.y;
            Apply(0f);
            Tween.Kill(this);
            Tween.Play(Config.GainTextSeconds, Apply).SetLink(this).SetOnComplete(HandleComplete);
        }

        private void Apply(float rate)
        {
            var eased = 1f - (1f - rate) * (1f - rate);
            CachedTransform.position = _origin + Vector3.up * Mathf.Lerp(-_rise * 0.5f, _rise * 0.5f, eased);
            var fadeIn = Config.GainTextFadeInRate;
            _color.a = rate < fadeIn ? rate / fadeIn : 1f - (rate - fadeIn) / (1f - fadeIn);
            _text.color = _color;
        }

        private void HandleComplete()
        {
            PrefabLoader.Release(this);
        }
    }
}

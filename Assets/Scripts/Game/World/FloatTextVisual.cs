using TMPro;
using UnityEngine;
using Game.Battle;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.World
{
    public class FloatTextVisual : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public const string Path = "World/FloatTextVisual";

        [SerializeField] private TextMeshPro _text;

        private Vector3 _origin;
        private float _spread;

        public void Play(BattleFloatText floatText, Color color)
        {
            _spread = Random.Range(-Config.FloatTextSpreadX, Config.FloatTextSpreadX);
            _origin = BattleWorld.ToPlane(floatText.X, floatText.Y);
            _text.text = floatText.Text;
            _text.color = color;
            _text.outlineWidth = Config.FloatTextOutlineWidth;
            _text.outlineColor = Color.black;
            CachedTransform.localPosition = _origin;
            Tween.Play(Config.FloatTextSeconds, HandleProgress).SetLink(this).SetOnComplete(HandleComplete);
        }

        private void HandleProgress(float rate)
        {
            var time = rate * Config.FloatTextSeconds;
            var pop = Tween.Ease(Mathf.Clamp01(time / Config.FloatTextPopSeconds), EaseType.OutBack);
            CachedTransform.localScale = Vector3.one * Mathf.LerpUnclamped(Config.FloatTextPopStartScale, 1f, pop);
            var rise = 1f - (1f - rate) * (1f - rate);
            CachedTransform.localPosition = _origin + new Vector3(_spread * rise, Config.FloatTextRiseDistance * rise, 0f);
            _text.alpha = 1f - Mathf.Clamp01((rate - Config.FloatTextFadeStartRate) / (1f - Config.FloatTextFadeStartRate));
        }

        private void HandleComplete()
        {
            PrefabLoader.Release(this);
        }
    }
}

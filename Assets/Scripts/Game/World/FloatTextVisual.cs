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

        public void Play(BattleFloatText floatText, Color color)
        {
            _origin = new Vector3((float)floatText.X, -(float)floatText.Y, 0f);
            _text.text = floatText.Text;
            _text.color = color;
            CachedTransform.localPosition = _origin;
            Tween.Play(Config.FloatTextSeconds, HandleProgress).SetLink(this).SetOnComplete(HandleComplete);
        }

        private void HandleProgress(float rate)
        {
            CachedTransform.localPosition = _origin + Vector3.up * (Config.FloatTextRiseDistance * rate);
            _text.alpha = 1f - Mathf.Clamp01((rate - Config.FloatTextFadeStartRate) / (1f - Config.FloatTextFadeStartRate));
        }

        private void HandleComplete()
        {
            PrefabLoader.Release(this);
        }
    }
}

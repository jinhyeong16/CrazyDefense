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

        private const string WarmText = "0123456789+-,.%!?";

        private static Material _sharedMaterial;

        private Vector3 _origin;
        private float _spread;
        private bool _isWarmed;

        public static void Warm(FloatTextVisual visual)
        {
            visual.Prepare();
            visual._text.text = WarmText;
            visual._text.ForceMeshUpdate();
            visual._text.text = string.Empty;
        }

        private void Prepare()
        {
            if (_isWarmed)
            {
                return;
            }
            _isWarmed = true;
            if (_sharedMaterial == null)
            {
                _text.outlineWidth = Config.FloatTextOutlineWidth;
                _text.outlineColor = Color.black;
                _sharedMaterial = _text.fontMaterial;
            }
            _text.fontSharedMaterial = _sharedMaterial;
        }

        public void Play(BattleFloatText floatText, Color color)
        {
            Prepare();
            _spread = Random.Range(-Config.FloatTextSpreadX, Config.FloatTextSpreadX);
            _origin = BattleWorld.ToPlane(floatText.X, floatText.Y);
            _text.text = floatText.Text;
            _text.color = color;
            CachedTransform.localPosition = _origin;
            Tween.Play(Config.FloatTextSeconds, HandleProgress).SetLink(this).SetOnComplete(HandleComplete);
        }

        private void HandleProgress(float rate)
        {
            var time = rate * Config.FloatTextSeconds;
            CachedTransform.localScale = Vector3.one * PopHelper.Evaluate(Mathf.Clamp01(time / Config.PopSeconds));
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

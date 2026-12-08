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
            // 처음에 크게 튀어나왔다가 제 크기로 돌아오고, 빠르게 솟았다 느려지며 옆으로 흩어진다
            // 메이플 키우기식: 0.05초 만에 두 배로 튀고 0.2초에 제 크기로 돌아온다. 정점은 돌아오는 시간의 1/4 지점
            var time = rate * Config.FloatTextSeconds;
            var peak = Config.FloatTextPopSeconds * 0.25f;
            var pop = time < peak ? time / peak : 1f - Mathf.Clamp01((time - peak) / (Config.FloatTextPopSeconds - peak));
            CachedTransform.localScale = Vector3.one * (1f + (Config.FloatTextPopScale - 1f) * pop);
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

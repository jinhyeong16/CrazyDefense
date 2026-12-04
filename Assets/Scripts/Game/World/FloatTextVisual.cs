using TMPro;
using UnityEngine;
using Game.Battle;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.World
{
    public class FloatTextVisual : BaseComponent
    {
        public const string Path = "World/FloatTextVisual";

        [SerializeField] private TextMeshPro _text;
        [SerializeField] private float _seconds = 0.9f;
        [SerializeField] private float _riseDistance = 32f;
        [SerializeField] private float _fadeStartRate = 0.55f;

        private Vector3 _origin;

        public void Play(BattleFloatText floatText, Color color)
        {
            _origin = new Vector3((float)floatText.X, -(float)floatText.Y, 0f);
            _text.text = floatText.Text;
            _text.color = color;
            CachedTransform.localPosition = _origin;
            Tween.Play(_seconds, HandleProgress).SetLink(this).SetOnComplete(HandleComplete);
        }

        private void HandleProgress(float rate)
        {
            CachedTransform.localPosition = _origin + Vector3.up * (_riseDistance * rate);
            _text.alpha = 1f - Mathf.Clamp01((rate - _fadeStartRate) / (1f - _fadeStartRate));
        }

        private void HandleComplete()
        {
            PrefabLoader.Release(this);
        }
    }
}

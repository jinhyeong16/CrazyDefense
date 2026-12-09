using System;
using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.UI
{
    public class FlyIcon : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public const string Path = "UI/Components/FlyIcon";

        [SerializeField] private Image _image;
        [SerializeField] private Sprite _orbSprite;

        private Action _onLand;
        private Vector3 _from;
        private Vector3 _to;
        private float _trailRate;
        private float _arc;

        public void Play(Sprite sprite, Vector3 from, Vector3 to, float delay, Action onLand, float sizeRate = 1f)
        {
            Launch(sprite, Config.FlyIconIconSize * sizeRate, from, to, delay, onLand);
        }

        public void PlayOrb(Vector3 from, Vector3 to, float delay, Action onLand)
        {
            Launch(_orbSprite, Config.FlyIconOrbSize, from, to, delay, onLand);
        }

        private void Launch(Sprite sprite, float size, Vector3 from, Vector3 to, float delay, Action onLand)
        {
            RectTransform.sizeDelta = new Vector2(size, size);
            _from = from;
            _to = to;
            _onLand = onLand;
            _trailRate = 0f;
            _arc = Config.FlyIconArcHeight * CachedTransform.parent.lossyScale.y;
            _image.sprite = sprite;
            _image.enabled = false;
            CachedTransform.position = from;
            Tween.Kill(this);
            Tween.Play(Config.FlyIconSeconds, HandleProgress).SetDelay(delay).SetLink(this).SetOnComplete(HandleComplete);
        }

        private void HandleProgress(float rate)
        {
            _image.enabled = true;
            var t = rate * rate;
            var control = (_from + _to) * 0.5f + Vector3.up * (_arc * 2f);
            var position = (1f - t) * (1f - t) * _from + 2f * (1f - t) * t * control + t * t * _to;
            CachedTransform.position = position;
            CachedTransform.localScale = Vector3.one * Mathf.Lerp(Config.FlyIconStartScale, Config.FlyIconEndScale, rate);
            if (rate - _trailRate >= Config.FlyIconTrailSeconds / Config.FlyIconSeconds)
            {
                _trailRate = rate;
                EffectHelper.PlayUI(EffectHelper.UITrail, CachedTransform.parent, position, Config.FlyIconTrailSize);
            }
        }

        private void HandleComplete()
        {
            var onLand = _onLand;
            _onLand = null;
            PrefabLoader.Release(this);
            onLand?.Invoke();
        }
    }
}

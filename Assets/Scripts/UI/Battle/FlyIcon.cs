using System;
using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class FlyIcon : BaseComponent
    {
        public const string Path = "UI/Components/FlyIcon";

        [SerializeField] private Image _image;
        [SerializeField] private Sprite _orbSprite;
        [SerializeField] private float _iconSize = 150f;
        [SerializeField] private float _orbSize = 110f;
        [SerializeField] private float _seconds = 0.45f;
        [SerializeField] private float _arcHeight = 210f;
        [SerializeField] private float _startScale = 1.2f;
        [SerializeField] private float _endScale = 0.7f;
        [SerializeField] private float _trailSeconds = 0.04f;
        [SerializeField] private float _trailSize = 90f;

        private Action _onLand;
        private Vector3 _from;
        private Vector3 _to;
        private float _trailRate;

        public void Play(Sprite sprite, Vector3 from, Vector3 to, float delay, Action onLand)
        {
            Launch(sprite, _iconSize, from, to, delay, onLand);
        }

        public void PlayOrb(Vector3 from, Vector3 to, float delay, Action onLand)
        {
            Launch(_orbSprite, _orbSize, from, to, delay, onLand);
        }

        private void Launch(Sprite sprite, float size, Vector3 from, Vector3 to, float delay, Action onLand)
        {
            RectTransform.sizeDelta = new Vector2(size, size);
            _from = from;
            _to = to;
            _onLand = onLand;
            _trailRate = 0f;
            _image.sprite = sprite;
            _image.enabled = false;
            CachedTransform.position = from;
            Tween.Kill(this);
            Tween.Play(_seconds, HandleProgress).SetDelay(delay).SetLink(this).SetOnComplete(HandleComplete);
        }

        private void HandleProgress(float rate)
        {
            _image.enabled = true;
            var arc = Mathf.Sin(rate * Mathf.PI) * _arcHeight * CachedTransform.lossyScale.y / Mathf.Max(0.0001f, CachedTransform.localScale.y);
            var position = Vector3.LerpUnclamped(_from, _to, rate * rate) + Vector3.up * arc;
            CachedTransform.position = position;
            CachedTransform.localScale = Vector3.one * Mathf.Lerp(_startScale, _endScale, rate);
            if (rate - _trailRate >= _trailSeconds / _seconds)
            {
                _trailRate = rate;
                EffectHelper.PlayUI(EffectHelper.UITrail, CachedTransform.parent, position, _trailSize);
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

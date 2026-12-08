using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class FlipbookEffect : BaseComponent
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Image _image;
        [SerializeField] private Sprite[] _frameArray;
        [SerializeField] private float _frameSeconds = 0.04f;

        public bool IsCounted { get; set; }

        private int _frameIndex;
        private Transform _follow;

        public void Play(float size, bool isScaled = false)
        {
            if (_image != null)
            {
                RectTransform.sizeDelta = new Vector2(size, size);
            }
            else
            {
                CachedTransform.localScale = Vector3.one * (size / _frameArray[0].bounds.size.x);
            }

            Tween.Kill(this);
            _follow = null;
            _frameIndex = -1;
            HandleProgress(0f);
            var handle = Tween.Play(_frameArray.Length * _frameSeconds, HandleProgress).SetLink(this).SetOnComplete(HandleComplete);
            handle.UnscaledTime = !isScaled;
        }

        public void Follow(Transform target)
        {
            _follow = target;
        }

        private void HandleProgress(float rate)
        {
            if (_follow != null && _follow.gameObject.activeInHierarchy)
            {
                CachedTransform.localPosition = _follow.localPosition;
            }

            var index = Mathf.Min(_frameArray.Length - 1, (int)(rate * _frameArray.Length));
            if (index == _frameIndex)
            {
                return;
            }
            _frameIndex = index;
            if (_image != null)
            {
                _image.sprite = _frameArray[index];
                return;
            }
            _renderer.sprite = _frameArray[index];
        }

        private void HandleComplete()
        {
            if (IsCounted)
            {
                IsCounted = false;
                --EffectHelper.WorldActiveCount;
            }
            PrefabLoader.Release(this);
        }
    }
}

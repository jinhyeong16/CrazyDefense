using UnityEngine;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class LoopFlipbook : BaseComponent
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Sprite[] _frameArray;
        [SerializeField] private float _frameSeconds = 0.06f;

        public void Play(float size, float alpha)
        {
            _renderer.color = new Color(1f, 1f, 1f, alpha);
            CachedTransform.localScale = Vector3.one * (size / _frameArray[0].bounds.size.x);
            Tween.Kill(this);
            Tween.Loop(HandleLoop).SetLink(this);
        }

        private void HandleLoop(float elapsed)
        {
            _renderer.sprite = _frameArray[(int)(elapsed / _frameSeconds) % _frameArray.Length];
        }
    }
}

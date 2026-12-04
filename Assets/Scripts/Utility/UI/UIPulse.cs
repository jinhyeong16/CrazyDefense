using UnityEngine;

namespace Game.Utility
{
    public class UIPulse : MonoBehaviour
    {
        [SerializeField] private float _maxScale = 1.08f;

        [SerializeField] private float _cycleSeconds = 1.6f;

        private TweenHandle _loop;

        public void SetPlaying(bool playing)
        {
            _loop?.Kill();
            _loop = null;
            transform.localScale = Vector3.one;
            if (playing == false)
            {
                return;
            }
            _loop = Tween.Loop(elapsed =>
            {
                var wave = 0.5f + 0.5f * Mathf.Sin(elapsed * Mathf.PI * 2f / Mathf.Max(0.1f, _cycleSeconds));
                var scale = Mathf.Lerp(1f, _maxScale, wave);
                transform.localScale = new Vector3(scale, scale, 1f);
            }).SetLink(this);
        }
    }
}

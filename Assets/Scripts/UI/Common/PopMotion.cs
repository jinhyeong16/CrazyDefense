using UnityEngine;
using Game.Utility;
using Game.UIFramework;

namespace Game.UI
{
    // 켜질 때마다 뽀잉 하고 튀어나온다. 프리팹에 붙이면 끝이다. 다시 하고 싶으면 Play()
    // PressMotion 과 한 오브젝트에 같이 붙이지 않는다(둘 다 자기 크기를 기준으로 잡는다)
    public class PopMotion : BaseComponent
    {
        private Vector3 _baseScale;

        protected override void Awake()
        {
            base.Awake();
            _baseScale = CachedTransform.localScale;
        }

        private void OnEnable()
        {
            Play();
        }

        private void OnDisable()
        {
            Tween.Kill(CachedTransform);
            CachedTransform.localScale = _baseScale;
        }

        public void Play()
        {
            PopHelper.Play(CachedTransform, _baseScale);
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Utility;
using Game.UIFramework;

namespace Game.UI
{
    // 누르면 쏙 작아지고 떼면 뽀잉 하고 돌아온다. 버튼에 붙이면 끝이다
    // PopMotion 과 한 오브젝트에 같이 붙이지 않는다(둘 다 자기 크기를 기준으로 잡는다)
    public class PressMotion : BaseComponent, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Vector3 _baseScale;
        private Selectable _selectable;
        private bool _isPressed;

        protected override void Awake()
        {
            base.Awake();
            _baseScale = CachedTransform.localScale;
            _selectable = GetComponent<Selectable>();
        }

        private void OnDisable()
        {
            _isPressed = false;
            Tween.Kill(CachedTransform);
            CachedTransform.localScale = _baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_selectable != null && _selectable.IsInteractable() == false)
            {
                return;
            }
            _isPressed = true;
            PopHelper.Press(CachedTransform, _baseScale);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release();
        }

        private void Release()
        {
            if (_isPressed == false)
            {
                return;
            }
            _isPressed = false;
            PopHelper.Release(CachedTransform, _baseScale);
        }
    }
}

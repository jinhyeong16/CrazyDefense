using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;

namespace Game.UI
{
    // 누를 수 없는 버튼은 색을 흐리지 않고 같은 모양의 회색 버튼으로 바꾼다 (테두리가 같아야 한다)
    [RequireComponent(typeof(Button))]
    public class ButtonSkin : BaseComponent
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _image;
        [SerializeField] private Sprite _disabledSprite;

        private Sprite _normalSprite;
        private bool _isDisabled;

        private void Awake()
        {
            _normalSprite = _image.sprite;
        }

        private void OnEnable()
        {
            Apply();
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            var isDisabled = _button.IsInteractable() == false;
            if (isDisabled == _isDisabled && _normalSprite != null)
            {
                return;
            }
            if (_normalSprite == null)
            {
                _normalSprite = _image.sprite;
            }
            _isDisabled = isDisabled;
            _image.sprite = isDisabled ? _disabledSprite : _normalSprite;
        }
    }
}

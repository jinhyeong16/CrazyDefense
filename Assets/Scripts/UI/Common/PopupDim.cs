using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;

namespace Game.UI
{
    // 팝업 뒤 어두운 바탕. 바깥을 누르면 팝업이 닫힌다 (닫을 수 없는 팝업은 OnDimClicked 를 비운다)
    [RequireComponent(typeof(Button))]
    public class PopupDim : BaseComponent
    {
        [SerializeField] private Button _button;

        private BaseWindow _window;

        private void Awake()
        {
            _window = GetComponentInParent<BaseWindow>();
            _button.onClick.AddListener(HandleClicked);
        }

        private void HandleClicked()
        {
            _window?.HandleDimClicked();
        }
    }
}

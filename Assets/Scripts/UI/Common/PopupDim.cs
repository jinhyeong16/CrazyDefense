using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;

namespace Game.UI
{
    [RequireComponent(typeof(Button))]
    public class PopupDim : BaseComponent
    {
        [SerializeField] private Button _button;

        private BaseWindow _window;

        protected override void Awake()
        {
            base.Awake();
            _window = GetComponentInParent<BaseWindow>();
            _button.onClick.AddListener(HandleClicked);
        }

        private void HandleClicked()
        {
            _window?.HandleDimClicked();
        }
    }
}

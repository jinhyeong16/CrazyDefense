using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class MessagePopup : BaseWindow
    {
        public static readonly WindowKey<MessagePopup> Key = new WindowKey<MessagePopup>("UI/Popup/MessagePopup");
        public const string RibbonDefault = "Default";
        public const string RibbonClear = "Clear";
        public const string RibbonDefeat = "Defeat";

        [SerializeField] private UISpriteList _ribbonList;

        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private TextMeshProUGUI _confirmText;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private TextMeshProUGUI _cancelText;

        private Action _onConfirm;
        private Action _onCancel;
        private float _fixedHeight;

        public void Open(string title, string description, string confirmLabel, Action onConfirm, string cancelLabel, Action onCancel, string ribbon = RibbonDefault)
        {
            OpenInternal();
            _ribbonList.Set(ribbon);

            _onConfirm = onConfirm;
            _onCancel = onCancel;
            _titleText.text = title;
            _descriptionText.text = description;
            var descriptionRect = _descriptionText.rectTransform;
            var descriptionHeight = _descriptionText.GetPreferredValues(description, descriptionRect.rect.width, 0f).y;
            descriptionRect.sizeDelta = new Vector2(descriptionRect.sizeDelta.x, descriptionHeight);
            _panel.sizeDelta = new Vector2(_panel.sizeDelta.x, _fixedHeight + descriptionHeight);
            _confirmText.text = confirmLabel;
            _cancelButton.gameObject.SetActive(cancelLabel != null);
            _cancelText.text = cancelLabel;
        }

        protected override void Awake()
        {
            base.Awake();
            _fixedHeight = _panel.sizeDelta.y - _descriptionText.rectTransform.sizeDelta.y;
            _confirmButton.onClick.AddListener(HandleConfirmClicked);
            _cancelButton.onClick.AddListener(HandleCancelClicked);
        }

        protected override void OnDimClicked()
        {
            if (_cancelButton.gameObject.activeSelf)
            {
                HandleCancelClicked();
            }
        }

        private void HandleConfirmClicked()
        {
            var onConfirm = _onConfirm;
            ForcedClose();
            onConfirm?.Invoke();
        }

        private void HandleCancelClicked()
        {
            var onCancel = _onCancel;
            ForcedClose();
            onCancel?.Invoke();
        }
    }
}

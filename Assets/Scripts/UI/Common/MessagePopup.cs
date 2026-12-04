using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;

namespace Game.UI
{
    public class MessagePopup : BaseWindow
    {
        public static readonly WindowKey<MessagePopup> Key = new WindowKey<MessagePopup>("UI/Popup/MessagePopup");

        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private GameObject _gemIcon;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private TextMeshProUGUI _confirmText;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private TextMeshProUGUI _cancelText;

        private Action _onConfirm;
        private Action _onCancel;

        public void Open(string title, string description, bool showGem, string confirmLabel, Action onConfirm, string cancelLabel, Action onCancel)
        {
            OpenInternal();

            _onConfirm = onConfirm;
            _onCancel = onCancel;
            _titleText.text = title;
            _descriptionText.text = description;
            _gemIcon.SetActive(showGem);
            _confirmText.text = confirmLabel;
            _cancelButton.gameObject.SetActive(cancelLabel != null);
            _cancelText.text = cancelLabel;
        }

        protected override void Awake()
        {
            base.Awake();
            _confirmButton.onClick.AddListener(HandleConfirmClicked);
            _cancelButton.onClick.AddListener(HandleCancelClicked);
        }

        protected override void OnDimClicked()
        {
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

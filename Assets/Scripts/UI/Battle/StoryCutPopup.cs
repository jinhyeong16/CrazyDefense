using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.UIFramework;

namespace Game.UI
{
    public class StoryCutPopup : BaseWindow
    {
        public static readonly WindowKey<StoryCutPopup> Key = new WindowKey<StoryCutPopup>("UI/Popup/StoryCutPopup");

        [SerializeField] private Image _cutImage;
        [SerializeField] private TextMeshProUGUI _lineText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private TextMeshProUGUI _confirmText;
        [SerializeField] private Sprite _startSprite;
        [SerializeField] private Sprite _clearSprite;
        [SerializeField] private Sprite _defeatSprite;

        private Action _onDone;

        public void OpenStart(Action onDone)
        {
            Open(_startSprite, Localization.GetString(LocalKey.Cut_StartLine), onDone);
        }

        public void OpenClear(Action onDone)
        {
            Open(_clearSprite, Localization.GetString(LocalKey.Cut_ClearLine), onDone);
        }

        public void OpenDefeat(Action onDone)
        {
            Open(_defeatSprite, Localization.GetString(LocalKey.Cut_DefeatLine), onDone);
        }

        protected override void Awake()
        {
            base.Awake();
            _confirmButton.onClick.AddListener(HandleConfirmClicked);
        }

        protected override void OnDimClicked()
        {
        }

        private void Open(Sprite sprite, string line, Action onDone)
        {
            OpenInternal();
            _onDone = onDone;
            _cutImage.sprite = sprite;
            _lineText.text = line;
            _confirmText.text = Localization.GetString(LocalKey.Common_Confirm);
        }

        private void HandleConfirmClicked()
        {
            var onDone = _onDone;
            _onDone = null;
            ForcedClose();
            onDone?.Invoke();
        }
    }
}

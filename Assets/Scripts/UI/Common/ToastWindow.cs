using UnityEngine;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public class ToastWindow : BaseWindow, INonBlockingWindow
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public static readonly WindowKey<ToastWindow> Key = new WindowKey<ToastWindow>("UI/Windows/ToastWindow");

        [SerializeField] private ToastPanel _slotPanel;
        [SerializeField] private ToastPanel _centerPanel;

        public void Open()
        {
            OpenInternal();
        }

        public void ShowSlot(string text, Vector3 worldPosition, bool isHold)
        {
            var rect = _slotPanel.RectTransform;
            rect.position = new Vector3(worldPosition.x, worldPosition.y, rect.position.z);
            _slotPanel.Show(text, 0f, isHold ? 0f : Config.RoulettePanelNoticeSeconds);
        }

        public void PulseSlot()
        {
            _slotPanel.Pulse(Config.RoulettePanelNoticePulseScale, Config.RoulettePanelNoticePulseSeconds);
        }

        public void FadeSlot()
        {
            _slotPanel.Fade(Config.RoulettePanelNoticeSeconds);
        }

        public void HideSlot()
        {
            _slotPanel.Hide();
        }

        public void ShowCenter(string title, string subTitle)
        {
            var text = string.IsNullOrEmpty(subTitle) ? title : title + "\n<size=45%>" + subTitle + "</size>";
            _centerPanel.Show(text, Config.ToastCenterHoldSeconds, Config.BattleWindowBannerSeconds);
        }

        protected override void OnOpening()
        {
            _slotPanel.Hide();
            _centerPanel.Hide();
        }
    }
}

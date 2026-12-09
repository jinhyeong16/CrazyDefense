using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Battle;
using Game.Core;
using Game.UIFramework;

namespace Game.UI
{
    public class ShopPopup : BaseWindow, IUpdate
    {
        public static readonly WindowKey<ShopPopup> Key = new WindowKey<ShopPopup>("UI/Popup/ShopPopup");

        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private ShopPanel _shopPanel;
        [SerializeField] private TextMeshProUGUI _coinText;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TextMeshProUGUI _closeText;

        private ToastWindow _toastWindow;
        private int _key = -1;

        public void Open(ToastWindow toastWindow)
        {
            OpenInternal();
            _toastWindow = toastWindow;
            _key = -1;
            _titleText.text = Localization.GetString(LocalKey.Lobby_TabShop);
            _closeText.text = Localization.GetString(LocalKey.Common_Close);
            AddUpdate(this);
            Refresh(BattleHelper.Manager);
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            Refresh(BattleHelper.Manager);
        }

        protected override void Awake()
        {
            base.Awake();
            _shopPanel.CardClicked += HandleCardClicked;
            _closeButton.onClick.AddListener(ForcedClose);
        }

        protected override void OnClose()
        {
            RemoveUpdate(this);
        }

        private void Refresh(BattleManager manager)
        {
            var list = manager.ShopCardList;
            var key = manager.Coin;
            for(int i = 0; i < list.Count; ++i)
            {
                key = key * 31 + (list[i] == null ? 0 : list[i].Id);
            }
            if (_key == key)
            {
                return;
            }
            _key = key;
            _coinText.SetText("{0}", manager.Coin);
            for(int i = 0; i < _shopPanel.CardCount; ++i)
            {
                var card = _shopPanel.GetCard(i);
                var hero = i < list.Count ? list[i] : null;
                if (hero == null)
                {
                    card.SetSold();
                    continue;
                }
                var price = manager.GetShopPrice(hero);
                card.Set(hero, price, manager.Coin >= price, false);
            }
        }

        private void HandleCardClicked(int index)
        {
            var result = BattleHelper.Manager.BuyShop(index);
            if (result == ShopBuyResult.NoGold)
            {
                _shopPanel.GetCard(index).ShakePrice();
            }
            else if (result == ShopBuyResult.Full)
            {
                _toastWindow.ShowCenter(Localization.GetString(LocalKey.Battle_SpinFull), string.Empty);
            }
        }
    }
}

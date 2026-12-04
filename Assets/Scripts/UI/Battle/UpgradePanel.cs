using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.UIFramework;

namespace Game.UI
{
    public class UpgradePanel : BaseComponent
    {
        [SerializeField] private Transform _cardRoot;

        private List<UpgradeCard> _cardList = new List<UpgradeCard>(4);

        public void Open()
        {
            gameObject.SetActive(true);
            var upgradeList = GameRoot.Instance.UpgradeDataContainer.AllValueList;
            for(int i = 0; i <= upgradeList.Count; ++i)
            {
                var card = UpgradeCard.Auto.CreateForUI(_cardRoot);
                card.SetUpgrade(i < upgradeList.Count ? upgradeList[i] : null);
                card.Clicked += HandleCardClicked;
                _cardList.Add(card);
            }
            Refresh();
        }

        public void Close()
        {
            for(int i = 0; i < _cardList.Count; ++i)
            {
                _cardList[i].Clicked -= HandleCardClicked;
                UpgradeCard.Auto.Release(_cardList[i]);
            }
            _cardList.Clear();
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            for(int i = 0; i < _cardList.Count; ++i)
            {
                _cardList[i].Refresh();
            }
        }

        private void HandleCardClicked(UpgradeCard card)
        {
            if (card.Upgrade != null)
            {
                BattleHelper.Manager.Upgrade(card.Upgrade);
            }
            else
            {
                BattleHelper.Manager.UpgradeLuck();
            }
            Refresh();
        }
    }
}

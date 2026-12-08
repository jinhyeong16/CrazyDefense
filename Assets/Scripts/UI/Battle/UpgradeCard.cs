using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public class UpgradeCard : BaseComponent
    {
        public static readonly PrefabAuto<UpgradeCard> Auto = PrefabAuto.Get<UpgradeCard>("UI/Components/UpgradeCard");

        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private SlicedFilledImage _levelFill;
        [SerializeField] private TextMeshProUGUI _statText;
        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _costText;
        [SerializeField] private GameObject _coinIcon;

        private StringBuilder _builder = new StringBuilder(128);
        private int _signature;

        public event Action<UpgradeCard> Clicked;

        public UpgradeData Upgrade { get; private set; }

        public void SetUpgrade(UpgradeData upgrade)
        {
            Upgrade = upgrade;
            _signature = -1;
            _nameText.text = upgrade != null ? upgrade.Name : Localization.GetString(LocalKey.Battle_LuckName);
        }

        public void Refresh()
        {
            var manager = BattleHelper.Manager;
            var level = Upgrade != null ? manager.GetUpgradeLevel(Upgrade.Id) : manager.LuckLevel;
            var maxLevel = Upgrade != null ? Upgrade.MaxLevel : GameRoot.Instance.RouletteConfigDataContainer.Data.LuckMaxLevel;
            var cost = Upgrade != null ? manager.GetUpgradeCost(Upgrade) : manager.LuckCost;
            var isMax = level >= maxLevel;
            var canBuy = manager.CanAct && isMax == false && manager.Coin >= cost;
            var signature = level * 4 + (canBuy ? 1 : 0) + (isMax ? 2 : 0);
            if (signature == _signature)
            {
                return;
            }
            _signature = signature;

            _levelText.text = Localization.GetString(LocalKey.Battle_UpgradeLevel, level, maxLevel);
            _levelFill.fillAmount = maxLevel > 0 ? Mathf.Clamp01((float)level / maxLevel) : 0f;
            _statText.text = Upgrade != null
                ? Localization.GetString(LocalKey.Battle_UpgradeStat, Mathf.RoundToInt(level * Upgrade.StatStep * 100f))
                : BuildLuckText();
            _costText.text = isMax ? Localization.GetString(LocalKey.Battle_Max) : cost.ToString();
            _coinIcon.SetActive(isMax == false);
            _button.interactable = canBuy;
        }

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        private string BuildLuckText()
        {
            var gradeList = GameRoot.Instance.GradeDataContainer.AllValueList;
            _builder.Clear();
            for(int i = 0; i < gradeList.Count; ++i)
            {
                var grade = gradeList[i];
                if (grade.LuckRateMaximum <= 0d)
                {
                    continue;
                }
                if (_builder.Length > 0)
                {
                    _builder.Append('\n');
                }
                _builder.Append("<color=").Append(grade.Color).Append('>');
                _builder.Append(Localization.GetString(LocalKey.Battle_LuckRate, grade.Name, BattleHelper.Manager.GetLuckRate(grade).ToString("0.00")));
                _builder.Append("</color>");
            }
            return _builder.ToString();
        }

        private void HandleClick()
        {
            Clicked?.Invoke(this);
        }
    }
}

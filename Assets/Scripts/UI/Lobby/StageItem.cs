using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public class StageItem : BaseComponent
    {
        public static readonly PrefabAuto<StageItem> Auto = PrefabAuto.Get<StageItem>("UI/Components/StageItem");

        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _numberText;
        [SerializeField] private Image _bossIcon;
        [SerializeField] private GameObject _lockMark;
        [SerializeField] private GameObject _selectMark;

        public event Action<StageItem> Clicked;

        public StageData Stage { get; private set; }

        public void SetStage(StageData stage, bool isOpen, bool isSelected)
        {
            Stage = stage;
            _button.interactable = isOpen;
            _numberText.text = stage.Id.ToString();
            _numberText.gameObject.SetActive(isOpen);
            _lockMark.SetActive(isOpen == false);
            _selectMark.SetActive(isSelected);
            _bossIcon.sprite = BattleHelper.GetSprite(GameRoot.Instance.EnemyDataContainer.Get(stage.BossEnemyId).IconPath);
        }

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            Clicked?.Invoke(this);
        }
    }
}

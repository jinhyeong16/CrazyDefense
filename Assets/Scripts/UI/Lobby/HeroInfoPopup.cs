using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public class HeroInfoPopup : BaseWindow
    {
        public static readonly WindowKey<HeroInfoPopup> Key = new WindowKey<HeroInfoPopup>("UI/Popup/HeroInfoPopup");

        [SerializeField] private Image _icon;
        [SerializeField] private Image _frame;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private Image _gradeChip;
        [SerializeField] private TextMeshProUGUI _gradeText;
        [SerializeField] private TextMeshProUGUI _attackTypeText;
        [SerializeField] private GameObject _raceChip;
        [SerializeField] private TextMeshProUGUI _raceText;
        [SerializeField] private TextMeshProUGUI _firstLabelText;
        [SerializeField] private TextMeshProUGUI _firstValueText;
        [SerializeField] private TextMeshProUGUI _secondLabelText;
        [SerializeField] private TextMeshProUGUI _secondValueText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private Button _closeButton;

        public void Open(HeroData hero)
        {
            OpenInternal();

            var root = GameRoot.Instance;
            var color = HeroHelper.GetGradeColor(hero);
            _icon.sprite = BattleHelper.GetHeroSprite(hero);
            _frame.color = color;
            _gradeChip.color = color;
            _nameText.text = hero.Name;
            _gradeText.text = HeroHelper.GetGrade(hero).Name;
            _attackTypeText.text = HeroHelper.GetAttackTypeName(hero);
            _raceChip.SetActive(true);
            _raceText.text = root.RaceDataContainer.Get(hero.RaceType).Name;
            _firstLabelText.text = Localization.GetString(LocalKey.Hero_Attack);
            _firstValueText.text = hero.Attack.ToString("0");
            _secondLabelText.text = Localization.GetString(LocalKey.Hero_AttackSpeed);
            _secondValueText.text = hero.AttackSpeed.ToString("0.##");
            _descriptionText.text = GetHealText(hero);
        }

        public void OpenGreatHero()
        {
            OpenInternal();

            var root = GameRoot.Instance;
            var config = root.GreatHeroConfigDataContainer.Data;
            var color = HeroHelper.ParseColor(root.GradeDataContainer.Get(GradeType.Legendary).Color);
            _icon.sprite = BattleHelper.GetGreatHeroSprite();
            _frame.color = color;
            _gradeChip.color = color;
            _nameText.text = config.Name;
            _gradeText.text = config.Name;
            _attackTypeText.text = Localization.GetString(LocalKey.Hero_Ranged);
            _raceChip.SetActive(false);
            _firstLabelText.text = Localization.GetString(LocalKey.GreatHero_AutoAttack);
            _firstValueText.text = config.Attack.ToString("0");
            _secondLabelText.text = Localization.GetString(LocalKey.GreatHero_RangeCooldown);
            _secondValueText.text = Localization.GetString(LocalKey.GreatHero_RangeCooldownValue, config.Range, config.Cooldown);
            _descriptionText.text = Localization.GetString(LocalKey.GreatHero_Description) + "\n"
                + Localization.GetString(LocalKey.GreatHero_Ultimate, config.UltimateName, config.UltimateRange, config.UltimateDamage, config.UltimateCooldown);
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
        }

        private static string GetHealText(HeroData hero)
        {
            if (hero.HealTargetCount <= 0)
            {
                return string.Empty;
            }

            var cellCount = 0;
            var columnArray = GameRoot.Instance.BattleConfigDataContainer.Data.FieldColumnCountArray;
            for(int i = 0; i < columnArray.Length; ++i)
            {
                cellCount += columnArray[i];
            }
            var percent = Mathf.RoundToInt(hero.HealRate * 100f);
            if (hero.IsHealAround)
            {
                return Localization.GetString(LocalKey.Hero_HealAroundDescription, percent);
            }

            return hero.HealTargetCount >= cellCount
                ? Localization.GetString(LocalKey.Hero_HealAllDescription, percent)
                : Localization.GetString(LocalKey.Hero_HealDescription, hero.HealTargetCount, percent);
        }
    }
}

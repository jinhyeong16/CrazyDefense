using System.Collections.Generic;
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

        [SerializeField] private IconTile _portraitTile;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private Image _gradeChip;
        [SerializeField] private Image _gradeBadge;
        [SerializeField] private TextMeshProUGUI _gradeText;
        [SerializeField] private TextMeshProUGUI _attackTypeText;
        [SerializeField] private GameObject _raceChip;
        [SerializeField] private TextMeshProUGUI _raceText;
        [SerializeField] private TextMeshProUGUI _firstLabelText;
        [SerializeField] private TextMeshProUGUI _firstValueText;
        [SerializeField] private TextMeshProUGUI _secondLabelText;
        [SerializeField] private TextMeshProUGUI _secondValueText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private PagePager _pager;
        [SerializeField] private GameObject _tabRoot;
        [SerializeField] private GameObject _abilityPageRoot;
        [SerializeField] private GameObject _skillRoot;
        [SerializeField] private Transform _skillContent;
        [SerializeField] private RectTransform _abilityContent;
        [SerializeField] private ScrollRect _abilityScroll;
        [SerializeField] private GameObject _levelRoot;
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private Image _cardFill;
        [SerializeField] private TextMeshProUGUI _cardText;
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private TextMeshProUGUI _upgradeText;
        [SerializeField] private Button _closeButton;

        private HeroData _hero;

        private readonly List<HeroAbilityRow> _abilityRowList = new List<HeroAbilityRow>(8);
        private readonly List<HeroAbilityRow> _skillRowList = new List<HeroAbilityRow>(4);

        public void Open(HeroData hero)
        {
            OpenInternal();

            _hero = hero;
            var root = GameRoot.Instance;
            var color = HeroHelper.GetGradeColor(hero);
            _portraitTile.SetHero(hero);
            _gradeChip.color = color;
            _gradeBadge.color = color;
            _nameText.text = hero.Name;
            _gradeText.text = HeroHelper.GetGrade(hero).Name;
            _attackTypeText.text = HeroHelper.GetAttackTypeName(hero);
            _raceChip.SetActive(true);
            _raceText.text = root.RaceDataContainer.Get(hero.RaceType).Name;
            _firstLabelText.text = Localization.GetString(LocalKey.Hero_Attack);
            _levelRoot.SetActive(true);
            _upgradeButton.gameObject.SetActive(true);
            _tabRoot.SetActive(true);
            _abilityPageRoot.SetActive(true);
            _pager.IsLocked = false;
            _pager.SetPage(0, true);
            SetCloseX(-210f);
            _secondLabelText.text = Localization.GetString(LocalKey.Hero_AttackSpeed);
            _secondValueText.text = hero.AttackSpeed.ToString("0.##");
            _descriptionText.text = GetHealText(hero);
            RefreshLevel();
        }

        public void OpenGreatHero()
        {
            OpenInternal();
            _hero = null;
            ClearAbilityList();
            ClearSkillList();
            _skillRoot.SetActive(false);
            _tabRoot.SetActive(false);
            _abilityPageRoot.SetActive(false);
            _pager.IsLocked = true;
            _pager.SetPage(0, true);
            _levelRoot.SetActive(false);
            _upgradeButton.gameObject.SetActive(false);
            SetCloseX(0f);

            var root = GameRoot.Instance;
            var config = root.GreatHero;
            var color = HeroHelper.ParseColor(root.GradeDataContainer.Get(GradeType.Legendary).Color);
            _portraitTile.SetGreatHero(config);
            _gradeChip.color = color;
            _gradeBadge.color = color;
            _nameText.text = config.Name;
            _gradeText.text = Localization.GetString(LocalKey.Lobby_GreatHero);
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
            _upgradeButton.onClick.AddListener(HandleUpgradeClicked);
        }

        private void RefreshLevel()
        {
            var save = GameManager.Instance.SaveMgr;
            var container = GameRoot.Instance.HeroLevelDataContainer;
            var level = HeroHelper.GetLevel(_hero);
            var need = container.GetNeed(_hero.GradeType, level);
            var card = save.GetHeroCard(_hero);
            _firstValueText.text = HeroHelper.GetLevelAttack(_hero).ToString("0");
            _secondValueText.text = (_hero.AttackSpeed * (1f + (float)HeroHelper.GetLevelRate(_hero, true))).ToString("0.##");
            _levelText.text = Localization.GetString(LocalKey.Hero_LevelValue, level, container.MaxLevel);
            if (need == null)
            {
                _cardFill.fillAmount = 1f;
                _cardText.text = string.Empty;
                _upgradeButton.interactable = false;
                _upgradeText.text = Localization.GetString(LocalKey.Hero_MaxLevel);
            }
            else
            {
                _cardFill.fillAmount = Mathf.Clamp01(card / (float)need.NeedCard);
                _cardText.text = card + "/" + need.NeedCard;
                _upgradeButton.interactable = save.CanLevelUp(_hero);
                _upgradeText.text = Localization.GetString(LocalKey.Hero_Upgrade) + "\n" + need.NeedGold;
            }
            SetSkillList(_hero);
            SetAbilityList(_hero);
        }

        private void HandleUpgradeClicked()
        {
            if (_hero != null && GameManager.Instance.SaveMgr.TryLevelUp(_hero))
            {
                RefreshLevel();
            }
        }

        private void SetCloseX(float x)
        {
            var rect = (RectTransform)_closeButton.transform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        // 스킬은 풀리는 레벨순으로, 레벨이 모자라면 잠긴 줄로 보인다
        private void SetSkillList(HeroData hero)
        {
            ClearSkillList();
            var list = new List<SkillData>(GameRoot.Instance.SkillDataContainer.GetHeroList(hero.Id));
            list.Sort((a, b) => a.UnlockLevel.CompareTo(b.UnlockLevel));
            _skillRoot.SetActive(list.Count > 0);
            var level = HeroHelper.GetLevel(hero);
            for (int i = 0; i < list.Count; ++i)
            {
                var row = HeroAbilityRow.Auto.CreateForUI(_skillContent);
                row.Set(list[i].UnlockLevel, list[i].Name + ": " + list[i].Description, list[i].UnlockLevel <= level);
                _skillRowList.Add(row);
            }
        }

        private void SetAbilityList(HeroData hero)
        {
            ClearAbilityList();
            var list = new List<HeroAbilityData>(GameRoot.Instance.HeroAbilityDataContainer.GetHeroList(hero.Id));
            list.Sort((a, b) => a.NeedLevel.CompareTo(b.NeedLevel));
            var level = HeroHelper.GetLevel(hero);
            for (int i = 0; i < list.Count; ++i)
            {
                var row = HeroAbilityRow.Auto.CreateForUI(_abilityContent);
                row.Set(list[i], list[i].NeedLevel <= level);
                _abilityRowList.Add(row);
            }
            _abilityScroll.verticalNormalizedPosition = 1f;
        }

        private void ClearSkillList()
        {
            for (int i = 0; i < _skillRowList.Count; ++i)
            {
                HeroAbilityRow.Auto.Release(_skillRowList[i]);
            }
            _skillRowList.Clear();
        }

        private void ClearAbilityList()
        {
            for (int i = 0; i < _abilityRowList.Count; ++i)
            {
                HeroAbilityRow.Auto.Release(_abilityRowList[i]);
            }
            _abilityRowList.Clear();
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

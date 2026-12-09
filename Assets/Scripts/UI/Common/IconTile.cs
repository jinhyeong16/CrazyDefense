using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class IconTile : BaseComponent, IRecyclableItem
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public static readonly PrefabAuto<IconTile> Auto = PrefabAuto.Get<IconTile>("UI/Components/IconTile");

        [SerializeField] private Image _frame;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private GameObject _readyMark;
        [SerializeField] private RectTransform _levelUpMark;
        [SerializeField] private GameObject _selectMark;
        [SerializeField] private Button _button;
        [SerializeField] private CanvasGroup _group;

        private Vector2 _levelUpOrigin;

        public event Action<IconTile> Clicked;

        public HeroData Hero { get; private set; }

        public void SetHero(HeroData hero)
        {
            Hero = hero;
            SetIcon(BattleHelper.GetHeroSprite(hero), HeroHelper.GetGradeColor(hero), hero.Name);
        }

        public void SetIcon(Sprite sprite, Color frameColor, string name)
        {
            _icon.sprite = sprite;
            _frame.color = frameColor;
            _nameText.text = name;
            SetState(false, false, false);
            SetLevelUp(false);
        }

        public void SetLevelUp(bool isLevelUp)
        {
            Tween.Kill(_levelUpMark);
            _levelUpMark.anchoredPosition = _levelUpOrigin;
            _levelUpMark.gameObject.SetActive(isLevelUp);
            if (isLevelUp)
            {
                Tween.Loop(HandleLevelUp).SetLink(_levelUpMark);
            }
        }

        public void SetName(string name)
        {
            _nameText.text = name;
        }

        public void SetState(bool isReady, bool isSelected, bool isDim)
        {
            _readyMark.SetActive(isReady);
            _selectMark.SetActive(isSelected);
            _group.alpha = isDim ? Config.IconTileDimAlpha : 1f;
        }

        protected override void Awake()
        {
            base.Awake();
            _levelUpOrigin = _levelUpMark.anchoredPosition;
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleLevelUp(float elapsed)
        {
            _levelUpMark.anchoredPosition = _levelUpOrigin + new Vector2(0f, Config.IconTileLevelUpBobDistance * (0.5f - 0.5f * Mathf.Cos(elapsed / Config.IconTileLevelUpBobSeconds * Mathf.PI * 2f)));
        }

        private void HandleClick()
        {
            Clicked?.Invoke(this);
        }
    }
}

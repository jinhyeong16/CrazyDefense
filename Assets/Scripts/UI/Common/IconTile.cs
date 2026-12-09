using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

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
        [SerializeField] private GameObject _selectMark;
        [SerializeField] private Button _button;
        [SerializeField] private CanvasGroup _group;

        public event Action<IconTile> Clicked;

        public HeroData Hero { get; private set; }

        public void SetHero(HeroData hero)
        {
            Hero = hero;
            SetIcon(BattleHelper.GetHeroSprite(hero), HeroHelper.GetGradeColor(hero), hero.Name);
        }

        public GreatHeroData GreatHero { get; private set; }

        public void SetGreatHero(GreatHeroData greatHero)
        {
            Hero = null;
            GreatHero = greatHero;
            SetIcon(BattleHelper.GetSprite(greatHero.IconPath), HeroHelper.ParseColor(GameRoot.Instance.GradeDataContainer.Get(GradeType.Legendary).Color),
                greatHero.Name);
        }

        public void SetIcon(Sprite sprite, Color frameColor, string name)
        {
            _icon.sprite = sprite;
            _frame.color = frameColor;
            _nameText.text = name;
            SetState(false, false, false);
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
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            Clicked?.Invoke(this);
        }
    }
}

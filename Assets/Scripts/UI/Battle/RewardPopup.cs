using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Battle;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class RewardPopup : BaseWindow
    {
        public static readonly WindowKey<RewardPopup> Key = new WindowKey<RewardPopup>("UI/Popup/RewardPopup");

        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private GameObject _cardRoot;
        [SerializeField] private IconTile _rouletteTile;
        [SerializeField] private GameObject _gambleRoot;
        [SerializeField] private Image _gambleIcon;
        [SerializeField] private TextMeshProUGUI _gambleText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Sprite _rouletteSprite;
        [SerializeField] private Sprite _missSprite;
        [SerializeField] private Color _rouletteColor = Color.gray;
        [SerializeField] private float _flickerSeconds = 0.07f;
        [SerializeField] private int _flickerCount = 8;

        private List<IconTile> _tileList = new List<IconTile>(2);
        private IReadOnlyList<HeroData> _poolList;
        private HeroData _result;
        private int _flickerIndex;

        public void Open(BattleRewardOffer offer)
        {
            OpenInternal();

            _titleText.text = Localization.GetString(LocalKey.Reward_Title);
            _cardRoot.SetActive(true);
            _gambleRoot.SetActive(false);
            for(int i = 0; i < offer.HeroList.Count; ++i)
            {
                var tile = IconTile.Auto.CreateForUI(_cardRoot.transform);
                tile.transform.SetSiblingIndex(i); // 룰렛 타일 앞에 같은 레이아웃으로
                tile.SetHero(offer.HeroList[i]);
                tile.SetState(true, false, false);
                tile.Clicked += HandleHeroClicked;
                _tileList.Add(tile);
            }
            _rouletteTile.SetIcon(_rouletteSprite, _rouletteColor, $"{offer.Roulette.Name}\n{Mathf.RoundToInt(offer.Roulette.WinRate * 100f)}%");
            _poolList = GameRoot.Instance.HeroDataContainer.GetGradeList(offer.Roulette.GradeType);
        }

        protected override void Awake()
        {
            base.Awake();
            _rouletteTile.Clicked += HandleRouletteClicked;
            _confirmButton.onClick.AddListener(HandleConfirmClicked);
        }

        protected override void OnClose()
        {
            Tween.Kill(this);
            for(int i = 0; i < _tileList.Count; ++i)
            {
                _tileList[i].Clicked -= HandleHeroClicked;
                IconTile.Auto.Release(_tileList[i]);
            }
            _tileList.Clear();
        }

        protected override void OnDimClicked()
        {
        }

        private void HandleHeroClicked(IconTile tile)
        {
            if (BattleHelper.Manager.RewardOffer == null)
            {
                return;
            }
            BattleHelper.Manager.ClaimRewardHero(tile.Hero);
            ForcedClose();
        }

        private void HandleRouletteClicked(IconTile tile)
        {
            if (BattleHelper.Manager.RewardOffer == null || _cardRoot.activeSelf == false)
            {
                return;
            }
            _titleText.text = BattleHelper.Manager.RewardOffer.Roulette.Name;
            _result = BattleHelper.Manager.RollRewardRoulette();
            _cardRoot.SetActive(false);
            _gambleRoot.SetActive(true);
            _gambleText.text = string.Empty;
            _confirmButton.interactable = false;
            _flickerIndex = 0;
            HandleFlicker();
        }

        private void HandleFlicker()
        {
            if (_flickerIndex >= _flickerCount)
            {
                _gambleIcon.sprite = _result != null ? BattleHelper.GetHeroSprite(_result) : _missSprite;
                _gambleText.text = _result != null ? _result.Name : Localization.GetString(LocalKey.Reward_Miss);
                _confirmButton.interactable = true;
                return;
            }
            ++_flickerIndex;
            _gambleIcon.sprite = RandomUtil.Chance(0.5d) ? _missSprite : BattleHelper.GetHeroSprite(RandomUtil.Pick(_poolList));
            Tween.Delay(_flickerSeconds, HandleFlicker).SetLink(this);
        }

        private void HandleConfirmClicked()
        {
            if (BattleHelper.Manager.RewardOffer == null)
            {
                return;
            }
            BattleHelper.Manager.ClaimRewardRoulette(_result);
            ForcedClose();
        }
    }
}

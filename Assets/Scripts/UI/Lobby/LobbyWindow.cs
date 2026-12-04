using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public enum LobbyTabType
    {
        Shop,
        Hero,
        Lobby,
        Relic,
        Locked,
    }

    public class LobbyWindow : BaseWindow
    {
        public static readonly WindowKey<LobbyWindow> Key = new WindowKey<LobbyWindow>("UI/Windows/LobbyWindow");

        [SerializeField] private TextMeshProUGUI _gemText;
        [Header("Lobby")]
        [SerializeField] private GameObject _lobbyBody;
        [SerializeField] private Transform _stageRoot;
        [SerializeField] private Image _greatHeroIcon;
        [SerializeField] private TextMeshProUGUI _bestWaveText;
        [SerializeField] private Button _startButton;
        [Header("Hero")]
        [SerializeField] private GameObject _heroBody;
        [SerializeField] private Image _heroBanner;
        [SerializeField] private Button _greatHeroTabButton;
        [SerializeField] private Button _heroTabButton;
        [SerializeField] private GameObject _greatHeroTabOnMark;
        [SerializeField] private GameObject _heroTabOnMark;
        [SerializeField] private Transform _heroGridRoot;
        [SerializeField] private Button _resetButton;
        [Header("Navigation")]
        [SerializeField] private Button[] _navigationButtonArray;
        [SerializeField] private GameObject[] _navigationOnMarkArray;

        private List<StageItem> _stageItemList = new List<StageItem>(4);
        private List<IconTile> _heroTileList = new List<IconTile>(24);
        private LobbyTabType _tabType = LobbyTabType.Lobby;
        private int _stageId;
        private bool _isGreatHeroTab = true;

        public event Action<int> StartClicked;
        public event Action<HeroData> HeroClicked;
        public event Action ResetClicked;

        public void Open()
        {
            OpenInternal();
        }

        public void Refresh()
        {
            var save = GameManager.Instance.SaveMgr;
            _stageId = Math.Min(Math.Max(_stageId, 1), save.OpenStageId);
            _gemText.text = save.Gem.ToString();
            _lobbyBody.SetActive(_tabType == LobbyTabType.Lobby);
            _heroBody.SetActive(_tabType == LobbyTabType.Hero);
            for(int i = 0; i < _navigationOnMarkArray.Length; ++i)
            {
                _navigationOnMarkArray[i].SetActive(i == (int)_tabType);
            }

            ReleaseItems();
            if (_tabType == LobbyTabType.Lobby)
            {
                RefreshLobby(save);
            }
            if (_tabType == LobbyTabType.Hero)
            {
                RefreshHero();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _startButton.onClick.AddListener(HandleStartClicked);
            _resetButton.onClick.AddListener(HandleResetClicked);
            _greatHeroTabButton.onClick.AddListener(HandleGreatHeroTabClicked);
            _heroTabButton.onClick.AddListener(HandleHeroTabClicked);
            for(int i = 0; i < _navigationButtonArray.Length; ++i)
            {
                var tabType = (LobbyTabType)i;
                _navigationButtonArray[i].onClick.AddListener(() => HandleNavigationClicked(tabType));
            }
        }

        protected override void OnOpening()
        {
            _tabType = LobbyTabType.Lobby;
            _stageId = GameManager.Instance.SaveMgr.OpenStageId;
            Refresh();
        }

        protected override void OnClose()
        {
            ReleaseItems();
        }

        private void RefreshLobby(SaveManager save)
        {
            var stageList = GameRoot.Instance.StageDataContainer.AllValueList;
            for(int i = stageList.Count - 1; i >= 0; --i)
            {
                var stage = stageList[i];
                var item = StageItem.Auto.CreateForUI(_stageRoot);
                item.SetStage(stage, stage.Id <= save.OpenStageId, stage.Id == _stageId);
                item.Clicked += HandleStageClicked;
                _stageItemList.Add(item);
            }
            _greatHeroIcon.sprite = BattleHelper.GetGreatHeroSprite();
            _bestWaveText.text = Localization.GetString(LocalKey.Lobby_BestWave, save.GetBestWave(_stageId));
        }

        private void RefreshHero()
        {
            _greatHeroTabOnMark.SetActive(_isGreatHeroTab);
            _heroTabOnMark.SetActive(_isGreatHeroTab == false);
            if (_isGreatHeroTab)
            {
                var tile = IconTile.Auto.CreateForUI(_heroGridRoot);
                tile.SetGreatHero();
                tile.Clicked += HandleHeroTileClicked;
                _heroTileList.Add(tile);
                _heroBanner.sprite = BattleHelper.GetGreatHeroSprite();
                return;
            }

            var heroList = GameRoot.Instance.HeroDataContainer.RouletteHeroList;
            for(int i = 0; i < heroList.Count; ++i)
            {
                var tile = IconTile.Auto.CreateForUI(_heroGridRoot);
                tile.SetHero(heroList[i]);
                tile.Clicked += HandleHeroTileClicked;
                _heroTileList.Add(tile);
            }
            _heroBanner.sprite = BattleHelper.GetHeroSprite(heroList[0]);
        }

        private void ReleaseItems()
        {
            for(int i = 0; i < _stageItemList.Count; ++i)
            {
                _stageItemList[i].Clicked -= HandleStageClicked;
                StageItem.Auto.Release(_stageItemList[i]);
            }
            _stageItemList.Clear();
            for(int i = 0; i < _heroTileList.Count; ++i)
            {
                _heroTileList[i].Clicked -= HandleHeroTileClicked;
                IconTile.Auto.Release(_heroTileList[i]);
            }
            _heroTileList.Clear();
        }

        private void HandleNavigationClicked(LobbyTabType tabType)
        {
            _tabType = tabType;
            Refresh();
        }

        private void HandleStageClicked(StageItem item)
        {
            _stageId = item.Stage.Id;
            Refresh();
        }

        private void HandleGreatHeroTabClicked()
        {
            _isGreatHeroTab = true;
            Refresh();
        }

        private void HandleHeroTabClicked()
        {
            _isGreatHeroTab = false;
            Refresh();
        }

        private void HandleHeroTileClicked(IconTile tile)
        {
            _heroBanner.sprite = tile.Hero != null ? BattleHelper.GetHeroSprite(tile.Hero) : BattleHelper.GetGreatHeroSprite();
            HeroClicked?.Invoke(tile.Hero);
        }

        private void HandleStartClicked()
        {
            StartClicked?.Invoke(_stageId);
        }

        private void HandleResetClicked()
        {
            ResetClicked?.Invoke();
        }
    }
}

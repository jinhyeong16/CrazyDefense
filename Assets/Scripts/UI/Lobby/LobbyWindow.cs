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
        [SerializeField] private TextMeshProUGUI _goldText;
        [Header("Lobby")]
        [SerializeField] private GameObject _lobbyBody;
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
            _gemText.text = save.Gem.ToString();
            _goldText.text = save.Gold.ToString();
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
            var stageCount = GameRoot.Instance.BattleConfigDataContainer.Data.ChapterStageCount;
            _greatHeroIcon.sprite = BattleHelper.GetGreatHeroSprite();
            _bestWaveText.text = Localization.GetString(LocalKey.Lobby_BestWave, (_stageId - 1) / stageCount + 1, (_stageId - 1) % stageCount + 1, save.GetBestWave(_stageId));
        }

        private void RefreshHero()
        {
            _greatHeroTabOnMark.SetActive(_isGreatHeroTab);
            _heroTabOnMark.SetActive(_isGreatHeroTab == false);
            if (_isGreatHeroTab)
            {
                var selected = GameRoot.Instance.GreatHero;
                var greatHeroList = GameRoot.Instance.GreatHeroDataContainer.AllValueList;
                for(int i = 0; i < greatHeroList.Count; ++i)
                {
                    var tile = IconTile.Auto.CreateForUI(_heroGridRoot);
                    tile.SetGreatHero(greatHeroList[i]);
                    tile.SetState(false, greatHeroList[i] == selected, false);
                    tile.Clicked += HandleHeroTileClicked;
                    _heroTileList.Add(tile);
                }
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
            var hero = tile.Hero;
            if (hero == null)
            {
                // 대영웅 카드는 누르면 그 대영웅으로 바뀐다. Refresh 가 띠와 선택 표시를 다시 그린다.
                GameManager.Instance.SaveMgr.SelectGreatHero(tile.GreatHero.Id);
                Refresh();
            }
            else
            {
                _heroBanner.sprite = BattleHelper.GetHeroSprite(hero);
            }
            HeroClicked?.Invoke(hero);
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

using UnityEngine;
using UnityEngine.EventSystems;
using Game.Battle;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using Game.World;

namespace Game.UI
{
    public class BattleManagement : BaseManagement, IUpdate
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        private const float ClearResultDelay = 1.4f;

        private Transform _objectRoot;
        private BattleWindow _window;
        private ToastWindow _toastWindow;
        private BattleWorld _world;
        private BattleManager _manager;
        private BattleUnit _selectedUnit;
        private BattleUnit _pressedUnit;
        private int _hotCellIndex = -1;
        private bool _isDragging;

        public void BindObjectRoot(Transform objectRoot)
        {
            _objectRoot = objectRoot;
        }

        public void EnterBattle(int stageId)
        {
            PrefabLoader.Prewarm<SlotReel>(SlotReel.Auto.Path, Config.PoolUiCount);
            PrefabLoader.Prewarm<SlotCell>(SlotCell.Auto.Path, Config.PoolUiCount);
            PrefabLoader.Prewarm<IconTile>(IconTile.Auto.Path, Config.PoolUiCount);
            PrefabLoader.Prewarm<FlyIcon>(FlyIcon.Path, Config.PoolUiCount);
            PrefabLoader.Prewarm<GainText>(GainText.Path, Config.PoolGainTextCount);
            PrefabLoader.Prewarm<ParticleFx>(EffectHelper.UISummon, Config.PoolUiCount);
            PrefabLoader.Prewarm<ParticleFx>(EffectHelper.UITrail, Config.PoolUiCount);
            PrefabLoader.Prewarm<ParticleFx>(EffectHelper.UISlotWin, Config.PoolUiCount);
            PrefabLoader.Prewarm<FieldCellVisual>(FieldCellVisual.Path, Config.PoolUiCount);
            if (_window == null)
            {
                _window = GetWindow(BattleWindow.Key);
                _window.FieldPressed += HandleFieldPressed;
                _window.FieldDragged += HandleFieldDragged;
                _window.FieldReleased += HandleFieldReleased;
                _window.SellClicked += HandleSellClicked;
                _window.MergeClicked += HandleMergeClicked;
                _window.SettingClicked += HandleSettingClicked;
                _window.StartClicked += HandleStartClicked;
                _window.ShopClicked += HandleShopClicked;
                _window.WorldShakeRequested += HandleWorldShakeRequested;
            }
            _toastWindow = GetWindow(ToastWindow.Key);
            _window.BindToast(_toastWindow);
            _window.Open();
            _toastWindow.Open();
            Canvas.ForceUpdateCanvases();

            _manager = BattleHelper.Manager;
            _world = PrefabLoader.Get<BattleWorld>(BattleWorld.Path);
            _world.CachedTransform.SetParent(_objectRoot, false);
            _world.gameObject.SetActive(true);
            _manager.StartBattle(stageId);
            _world.Bind(_window.FieldArea);
            _world.Begin();

            _manager.BannerRaised += _window.ShowBanner;
            _manager.WaveCleared += HandleWaveCleared;
            _manager.CoinDropped += HandleCoinDropped;
            _manager.RewardOffered += HandleRewardOffered;
            _manager.Ended += HandleEnded;
            _manager.HeroSummoned += HandleHeroSummoned;
            _manager.PlaceOutBegan += HandlePlaceOutBegan;
            _manager.PlaceHeroAppeared += HandlePlaceHeroAppeared;
            _manager.HeroMerged += HandleHeroMerged;
            ClearSelection();
        }

        public void PlayIntro()
        {
            GetWindow(StoryCutPopup.Key).OpenStart(_window.PlayIntro);
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            if (_world == null)
            {
                return;
            }

            _manager.IsPaused = IsAnyPopupOpen();
            if (_selectedUnit != null && _selectedUnit.IsDead)
            {
                _selectedUnit = null;
            }

            _world.SetSelection(_selectedUnit, _hotCellIndex);
            if (_isDragging && _selectedUnit != null && _hotCellIndex >= 0)
            {
                var arrowCell = _manager.CellList[_hotCellIndex];
                _world.SetDragArrow(true, _selectedUnit.X, _selectedUnit.Y, arrowCell.X, arrowCell.Y);
            }
            else
            {
                _world.SetDragArrow(false, 0d, 0d, 0d, 0d);
            }
            _world.Tick(deltaTime);

            var canSell = _selectedUnit != null && _selectedUnit.IsMythic == false && _isDragging == false;
            var sellPosition = Vector3.zero;
            if (canSell)
            {
                _manager.GetButtonAnchor(_selectedUnit, out var anchorX, out var anchorY);
                sellPosition = _world.GetButtonWorld(anchorX, anchorY);
            }
            var canMerge = canSell && _manager.HasMerge(_selectedUnit.Hero);
            _window.SetSelection(canSell, sellPosition, canMerge, canMerge && _manager.CanMerge(_selectedUnit.Hero));
        }

        protected override void AddWindows()
        {
            RegisterWindow(BattleWindow.Key, WindowType.Normal);
            RegisterWindow(ToastWindow.Key, WindowType.Toast);
            RegisterWindow(RewardPopup.Key, WindowType.Popup);
            RegisterWindow(StoryCutPopup.Key, WindowType.Popup);
            RegisterWindow(ShopPopup.Key, WindowType.Popup);
            RegisterWindow(MessagePopup.Key, WindowType.Popup);
            RegisterWindow(LoadingWindow.Key, WindowType.GlobalPopup);
        }

        private void HandleCoinDropped(BattleUnit unit, int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            var tier = unit.Enemy.Tier;
            var count = tier == EnemyTierType.Boss ? Config.DropBossPelletCount : 1;
            var rate = tier == EnemyTierType.Grunt ? Config.DropSmallRate : Config.DropBigRate;
            _window.PlayCoinDrop(_world.ToWorld(unit.X, unit.Y), amount, count, rate);
        }

        private void HandleWaveCleared(int gold)
        {
            _window.ShowBanner(Localization.GetString(LocalKey.Battle_WaveClear, gold), string.Empty);
        }

        private void PlayDefeat()
        {
            Time.timeScale = Config.DefeatSlowScale;
            Tween.Delay(Config.DefeatSlowSeconds, () => Time.timeScale = 1f).SetLink(this);
            _world.PlayDefeat(_window.PlayScreenFlash);
        }

        private void HandleShopClicked()
        {
            GetWindow(ShopPopup.Key).Open(_toastWindow);
        }

        private void HandleStartClicked()
        {
            if (_manager.StartWave())
            {
                ClearSelection();
            }
        }

        private void ClearSelection()
        {
            _selectedUnit = null;
            _pressedUnit = null;
            _hotCellIndex = -1;
            _isDragging = false;
        }

        private void LeaveBattle()
        {
            GetWindow(LoadingWindow.Key).Play(HandleLeaveCovered);
        }

        private void HandleLeaveCovered()
        {
            Time.timeScale = 1f;
            Tween.Kill(this);
            _manager.BannerRaised -= _window.ShowBanner;
            _manager.WaveCleared -= HandleWaveCleared;
            _manager.CoinDropped -= HandleCoinDropped;
            _manager.RewardOffered -= HandleRewardOffered;
            _manager.Ended -= HandleEnded;
            _manager.HeroSummoned -= HandleHeroSummoned;
            _manager.PlaceOutBegan -= HandlePlaceOutBegan;
            _manager.PlaceHeroAppeared -= HandlePlaceHeroAppeared;
            _manager.HeroMerged -= HandleHeroMerged;
            _manager.StopBattle();
            _world.End();
            PrefabLoader.Release(_world);
            _world = null;
            _toastWindow.Close();
            _window.Close();
            Get<LobbyManagement>().EnterLobby();
        }

        private Vector2 GetLogicPoint(PointerEventData eventData)
        {
            return _world.ToLogic(_window.GetWorldPoint(eventData));
        }

        private void HandleFieldPressed(PointerEventData eventData)
        {
            _pressedUnit = null;
            if (_manager.CanAct == false)
            {
                return;
            }

            var point = GetLogicPoint(eventData);
            var unit = _manager.FindAlly(point.x, point.y);
            if (unit != null)
            {
                _pressedUnit = unit;
                _isDragging = false;
                return;
            }

            _selectedUnit = null;
        }

        private void HandleFieldDragged(PointerEventData eventData)
        {
            var point = GetLogicPoint(eventData);
            if (_pressedUnit == null)
            {
                return;
            }
            _isDragging = true;
            _selectedUnit = _pressedUnit;
            _hotCellIndex = _manager.FindNearestCell(point.x, point.y, false);
        }

        private void HandleFieldReleased(PointerEventData eventData)
        {
            if (_pressedUnit == null)
            {
                return;
            }

            var unit = _pressedUnit;
            _pressedUnit = null;
            if (_isDragging)
            {
                _manager.MoveField(unit, _hotCellIndex);
                _hotCellIndex = -1;
                _isDragging = false;
                return;
            }

            _selectedUnit = _selectedUnit == unit ? null : unit;
        }

        private void HandleSellClicked()
        {
            if (_manager.SellField(_selectedUnit))
            {
                _selectedUnit = null;
            }
        }

        private void HandleMergeClicked()
        {
            if (_selectedUnit != null)
            {
                _manager.Merge(_selectedUnit.Hero, _selectedUnit.CellIndex);
            }
        }

        private void HandleSettingClicked()
        {
            GetWindow(MessagePopup.Key).Open(Localization.GetString(LocalKey.Setting_Title), string.Empty,
                Localization.GetString(LocalKey.Common_Close), null, Localization.GetString(LocalKey.Setting_ToLobby), LeaveBattle);
        }

        private void HandleWorldShakeRequested(float amount)
        {
            if (_world != null)
            {
                _world.AddShake(amount, amount);
            }
        }

        private void HandlePlaceOutBegan()
        {
            var data = GameRoot.Instance.BattleConfigDataContainer.Data;
            _world.BeginPlaceIn(data.PlaceFirstDelay, data.PlaceGridSeconds);
        }

        private void HandlePlaceHeroAppeared(BattleUnit unit)
        {
            _world.AppearUnit(unit);
            _window.PlaySummonPillar(_world.ToWorld(unit.X, unit.Y));
        }

        private void HandleHeroSummoned(BattleUnit unit, int benchIndex, RouletteCell cell)
        {
            _world.SetUnitHidden(unit);
            _window.PlaySummon(cell, _world.ToWorld(unit.X, unit.Y), () =>
            {
                if (_world != null)
                {
                    _world.RevealUnit(unit);
                }
            });
        }

        private void HandleHeroMerged(BattleUnit unit)
        {
            _world.SetUnitHidden(unit);
            _world.PlayMerge(unit);
            Tween.Delay(Config.MergeRevealSeconds, () =>
            {
                if (_world != null)
                {
                    _world.RevealUnit(unit);
                }
            }).SetLink(this);
        }

        private void HandleRewardOffered(BattleRewardOffer offer)
        {
            GetWindow(RewardPopup.Key).Open(offer);
        }

        private void HandleEnded(bool isClear, int gem)
        {
            ClearSelection();
            if (isClear == false)
            {
                PlayDefeat();
            }
            if (isClear)
            {
                Tween.Delay(ClearResultDelay, () => GetWindow(StoryCutPopup.Key).OpenClear(() => ShowResult(Localization.GetString(LocalKey.Result_ClearTitle, _manager.Stage.Id, _manager.ChapterStage), _manager.RewardText, MessagePopup.RibbonClear))).SetLink(this);
                return;
            }
            Tween.Delay(Config.DefeatResultDelay, () => GetWindow(StoryCutPopup.Key).OpenDefeat(() => ShowResult(Localization.GetString(LocalKey.Result_DefeatTitle),
                Localization.GetString(LocalKey.Result_DefeatDescription, _manager.Stage.Id, _manager.ChapterStage, _manager.WaveIndex + 1, _manager.WaveCount), MessagePopup.RibbonDefeat))).SetLink(this);
        }

        private void ShowResult(string title, string description, string ribbon)
        {
            GetWindow(MessagePopup.Key).Open(title, description, Localization.GetString(LocalKey.Result_ToLobby), LeaveBattle, null, null, ribbon);
        }
    }
}

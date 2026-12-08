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
        private bool _isGreatHeroSelected;
        private bool _isGreatHeroPressed;
        private double _greatHeroTargetX;
        private double _greatHeroTargetY;
        private bool _isDragging;

        public void BindObjectRoot(Transform objectRoot)
        {
            _objectRoot = objectRoot;
        }

        public void EnterBattle(int stageId)
        {
            if (_window == null)
            {
                _window = GetWindow(BattleWindow.Key);
                _window.FieldPressed += HandleFieldPressed;
                _window.FieldDragged += HandleFieldDragged;
                _window.FieldReleased += HandleFieldReleased;
                _window.SellClicked += HandleSellClicked;
                _window.MergeClicked += HandleMergeClicked;
                _window.SettingClicked += HandleSettingClicked;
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
            _manager.StartBattle(stageId, _world.Bind(_window.FieldArea));
            _world.Begin();

            _manager.BannerRaised += _window.ShowBanner;
            _manager.RewardOffered += HandleRewardOffered;
            _manager.Ended += HandleEnded;
            _manager.HeroSummoned += HandleHeroSummoned;
            _manager.HeroMerged += HandleHeroMerged;
            ClearSelection();
        }

        public void PlayIntro()
        {
            _window.PlayIntro();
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

            _world.SetSelection(_selectedUnit, _isGreatHeroSelected, _hotCellIndex);
            if (_isDragging && _isGreatHeroPressed)
            {
                _world.SetDragArrow(true, _manager.GreatHeroX, _manager.GreatHeroY, _greatHeroTargetX, _greatHeroTargetY);
            }
            else if (_isDragging && _selectedUnit != null && _hotCellIndex >= 0)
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
            RegisterWindow(MessagePopup.Key, WindowType.Popup);
            RegisterWindow(LoadingWindow.Key, WindowType.GlobalPopup);
        }

        private void PlayCoreBreak()
        {
            Time.timeScale = Config.CoreBreakSlowScale;
            Tween.Delay(Config.CoreBreakSlowSeconds, () => Time.timeScale = 1f).SetLink(this);
            _world.PlayCoreBreak(_window.PlayScreenFlash);
        }

        private void ClearSelection()
        {
            _selectedUnit = null;
            _pressedUnit = null;
            _hotCellIndex = -1;
            _isGreatHeroSelected = false;
            _isGreatHeroPressed = false;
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
            _manager.RewardOffered -= HandleRewardOffered;
            _manager.Ended -= HandleEnded;
            _manager.HeroSummoned -= HandleHeroSummoned;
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
            _isGreatHeroPressed = false;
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
                _isGreatHeroSelected = false;
                return;
            }
            if (_manager.IsGreatHeroAt(point.x, point.y))
            {
                _isGreatHeroPressed = true;
                _isDragging = false;
                return;
            }

            _isGreatHeroSelected = false;
            _selectedUnit = null;
        }

        private void HandleFieldDragged(PointerEventData eventData)
        {
            var point = GetLogicPoint(eventData);
            if (_isGreatHeroPressed)
            {
                _isDragging = true;
                _greatHeroTargetX = point.x;
                _greatHeroTargetY = point.y;
                return;
            }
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
            if (_isGreatHeroPressed)
            {
                _isGreatHeroPressed = false;
                if (_isDragging)
                {
                    _manager.SendGreatHero(_greatHeroTargetX, _greatHeroTargetY);
                    _isDragging = false;
                    return;
                }
                _isGreatHeroSelected = _isGreatHeroSelected == false;
                _selectedUnit = null;
                return;
            }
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
                PlayCoreBreak();
            }
            if (isClear)
            {
                Tween.Delay(ClearResultDelay, () => ShowResult(Localization.GetString(LocalKey.Result_ClearTitle, _manager.Stage.Id, _manager.ChapterStage), _manager.RewardText, MessagePopup.RibbonClear)).SetLink(this);
                return;
            }
            Tween.Delay(Config.CoreBreakResultDelay, () => ShowResult(Localization.GetString(LocalKey.Result_DefeatTitle),
                Localization.GetString(LocalKey.Result_DefeatDescription, _manager.Stage.Id, _manager.ChapterStage, _manager.WaveIndex + 1, _manager.WaveCount), MessagePopup.RibbonDefeat)).SetLink(this);
        }

        private void ShowResult(string title, string description, string ribbon)
        {
            GetWindow(MessagePopup.Key).Open(title, description, Localization.GetString(LocalKey.Result_ToLobby), LeaveBattle, null, null, ribbon);
        }
    }
}

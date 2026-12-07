using UnityEngine;
using UnityEngine.EventSystems;
using Game.Battle;
using Game.UIFramework;
using Game.Utility;
using Game.World;

namespace Game.UI
{
    public class BattleManagement : BaseManagement, IUpdate
    {
        private const float ClearResultDelay = 1.4f;
        private const float DefeatResultDelay = 0.7f;

        private Transform _objectRoot;
        private BattleWindow _window;
        private BattleWorld _world;
        private BattleManager _manager;
        private BattleUnit _selectedUnit;
        private BattleUnit _pressedUnit;
        private int _selectedBenchIndex = -1;
        private int _hotCellIndex = -1;
        private bool _isGreatHeroSelected;
        private bool _isDragging;
        private bool _isBenchDragging;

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
                _window.BenchClicked += HandleBenchClicked;
                _window.BenchDragMoved += HandleBenchDragMoved;
                _window.BenchDragEnded += HandleBenchDragEnded;
                _window.TrashClicked += HandleTrashClicked;
                _window.SellClicked += HandleSellClicked;
                _window.MergeClicked += HandleMergeClicked;
                _window.SettingClicked += HandleSettingClicked;
                _window.WorldShakeRequested += HandleWorldShakeRequested;
            }
            _window.Open();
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
            if (_selectedBenchIndex >= 0 && _manager.BenchList[_selectedBenchIndex] == null)
            {
                _selectedBenchIndex = -1;
            }

            // 웨이브 중에는 병사를 옮길 수 없으니 병사를 골라도 칸을 보이지 않는다. 대기석 병사를 출전시킬 때만 보인다
            var isGridVisible = _hotCellIndex >= 0 || (_selectedUnit != null && _manager.Phase != BattlePhaseType.Wave) || _selectedBenchIndex >= 0 || _isBenchDragging;
            _world.SetSelection(_selectedUnit, _isGreatHeroSelected, isGridVisible, _hotCellIndex);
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
                sellPosition = _world.ToWorld(anchorX, anchorY);
            }
            var canMerge = canSell && _manager.HasMerge(_selectedUnit.Hero);
            _window.SetSelection(_selectedBenchIndex, canSell, sellPosition, canMerge, canMerge && _manager.CanMerge(_selectedUnit.Hero));
        }

        protected override void AddWindows()
        {
            RegisterWindow(BattleWindow.Key, WindowType.Normal);
            RegisterWindow(RewardPopup.Key, WindowType.Popup);
            RegisterWindow(MessagePopup.Key, WindowType.Popup);
            RegisterWindow(LoadingWindow.Key, WindowType.GlobalPopup);
        }

        private void ClearSelection()
        {
            _selectedUnit = null;
            _pressedUnit = null;
            _selectedBenchIndex = -1;
            _hotCellIndex = -1;
            _isGreatHeroSelected = false;
            _isDragging = false;
            _isBenchDragging = false;
        }

        private void LeaveBattle()
        {
            GetWindow(LoadingWindow.Key).Play(HandleLeaveCovered);
        }

        private void HandleLeaveCovered()
        {
            Tween.Kill(this);
            _manager.BannerRaised -= _window.ShowBanner;
            _manager.RewardOffered -= HandleRewardOffered;
            _manager.Ended -= HandleEnded;
            _manager.HeroSummoned -= HandleHeroSummoned;
            _manager.StopBattle();
            _world.End();
            PrefabLoader.Release(_world);
            _world = null;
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
                _isGreatHeroSelected = false;
                return;
            }
            if (_manager.IsGreatHeroAt(point.x, point.y))
            {
                _isGreatHeroSelected = _isGreatHeroSelected == false;
                _selectedUnit = null;
                _selectedBenchIndex = -1;
                return;
            }

            _isGreatHeroSelected = false;
            if (_selectedBenchIndex >= 0)
            {
                _manager.DeployBench(_selectedBenchIndex, _manager.FindNearestCell(point.x, point.y, true, _manager.BenchList[_selectedBenchIndex].Hero));
                return;
            }
            _selectedUnit = null;
        }

        private void HandleFieldDragged(PointerEventData eventData)
        {
            // 웨이브 중에는 병사를 끌어 자리를 바꿀 수 없다. 출전은 대기석에서만 한다
            if (_pressedUnit == null || _manager.Phase == BattlePhaseType.Wave)
            {
                return;
            }
            var point = GetLogicPoint(eventData);
            _isDragging = true;
            _selectedUnit = _pressedUnit;
            _selectedBenchIndex = -1;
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
                if (_window.IsOverBench(eventData))
                {
                    if (_manager.ReturnToBench(unit))
                    {
                        _selectedUnit = null;
                    }
                }
                else
                {
                    _manager.MoveField(unit, _hotCellIndex);
                }
                _hotCellIndex = -1;
                _isDragging = false;
                return;
            }

            _selectedUnit = _selectedUnit == unit ? null : unit;
            if (_selectedUnit != null)
            {
                _selectedBenchIndex = -1;
            }
        }

        private void HandleBenchClicked(int benchIndex)
        {
            if (_manager.IsPaused)
            {
                return;
            }
            _selectedBenchIndex = _selectedBenchIndex == benchIndex ? -1 : benchIndex;
            _selectedUnit = null;
            _isGreatHeroSelected = false;
        }

        private void HandleBenchDragMoved(int benchIndex, PointerEventData eventData)
        {
            var point = GetLogicPoint(eventData);
            _isBenchDragging = true;
            _hotCellIndex = _window.IsOverField(eventData) ? _manager.FindNearestCell(point.x, point.y, true, _manager.BenchList[benchIndex].Hero) : -1;
            _window.ShowDragGhost(BattleHelper.GetHeroSprite(_manager.BenchList[benchIndex].Hero), eventData);
        }

        private void HandleBenchDragEnded(int benchIndex, PointerEventData eventData)
        {
            var point = GetLogicPoint(eventData);
            var cellIndex = _window.IsOverField(eventData) ? _manager.FindNearestCell(point.x, point.y, true, _manager.BenchList[benchIndex].Hero) : -1;
            _isBenchDragging = false;
            _hotCellIndex = -1;
            _window.HideDragGhost();
            if (cellIndex >= 0)
            {
                _manager.DeployBench(benchIndex, cellIndex);
            }
        }

        private void HandleTrashClicked()
        {
            if (_selectedBenchIndex >= 0 && _manager.SellBench(_selectedBenchIndex))
            {
                _selectedBenchIndex = -1;
            }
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
                _manager.Merge(_selectedUnit.Hero);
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
            var sprite = BattleHelper.GetHeroSprite(unit.Hero);
            if (benchIndex >= 0)
            {
                var position = _window.GetBenchPosition(benchIndex);
                _window.SetBenchHidden(unit, true);
                _window.PlayFlight(sprite, cell, position, 0f, () =>
                {
                    _window.SetBenchHidden(unit, false);
                    _window.PlayLandEffect(position);
                });
                return;
            }

            _world.SetUnitHidden(unit);
            _window.PlayFlight(sprite, cell, _world.ToWorld(unit.X, unit.Y), 0f, () =>
            {
                if (_world != null)
                {
                    _world.RevealUnit(unit);
                }
            });
        }

        private void HandleRewardOffered(BattleRewardOffer offer)
        {
            GetWindow(RewardPopup.Key).Open(offer);
        }

        private void HandleEnded(bool isClear, int gem)
        {
            ClearSelection();
            if (isClear)
            {
                Tween.Delay(ClearResultDelay, () => ShowResult(Localization.GetString(LocalKey.Result_ClearTitle, _manager.Stage.Id, _manager.ChapterStage), _manager.RewardText, MessagePopup.RibbonClear)).SetLink(this);
                return;
            }
            Tween.Delay(DefeatResultDelay, () => ShowResult(Localization.GetString(LocalKey.Result_DefeatTitle),
                Localization.GetString(LocalKey.Result_DefeatDescription, _manager.Stage.Id, _manager.ChapterStage, _manager.WaveIndex + 1, _manager.WaveCount), MessagePopup.RibbonDefeat)).SetLink(this);
        }

        private void ShowResult(string title, string description, string ribbon)
        {
            GetWindow(MessagePopup.Key).Open(title, description, Localization.GetString(LocalKey.Result_ToLobby), LeaveBattle, null, null, ribbon);
        }
    }
}

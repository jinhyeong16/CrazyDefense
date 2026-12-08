using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Battle;
using Game.Core;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public enum BattleTabType
    {
        Roulette,
        Mythic,
        Upgrade,
    }

    public class BattleWindow : BaseWindow, IUpdate
    {
        public static readonly WindowKey<BattleWindow> Key = new WindowKey<BattleWindow>("UI/Windows/BattleWindow");

        [Header("Field")]
        [SerializeField] private RectTransform _fieldArea;
        [SerializeField] private FieldInput _fieldInput;
        [SerializeField] private TextMeshProUGUI _waveText;
        [SerializeField] private TextMeshProUGUI _phaseText;
        [SerializeField] private TextMeshProUGUI _luckText;
        [SerializeField] private CanvasGroup _bannerGroup;
        [SerializeField] private TextMeshProUGUI _bannerText;
        [SerializeField] private TextMeshProUGUI _bannerSubText;
        [SerializeField] private Button _ultimateButton;
        [SerializeField] private Image _ultimateIcon;
        [SerializeField] private Image _ultimateFill;
        [SerializeField] private TextMeshProUGUI _ultimateText;
        [SerializeField] private Button _sellButton;
        [SerializeField] private Button _mergeFieldButton;
        [SerializeField] private float _selectButtonGap = 8f;
        [SerializeField] private TextMeshProUGUI _sellText;
        [Header("Bench")]
        [SerializeField] private RectTransform _benchArea;
        [SerializeField] private float _benchSlotPitch = 149f;
        [SerializeField] private Button _trashButton;
        [SerializeField] private Image _dragGhost;
        [Header("Machine")]
        [SerializeField] private RoulettePanel _roulettePanel;
        [SerializeField] private CraftPanel _craftPanel;
        [SerializeField] private UpgradePanel _upgradePanel;
        [SerializeField] private SlotDirector _slotDirector;
        [SerializeField] private RectTransform _effectRoot;
        [SerializeField] private Image _coinIcon;
        [SerializeField] private Button _mythicButton;
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private Button _spinButton;
        [SerializeField] private Button _settingButton;
        [SerializeField] private GameObject _mythicRedDot;
        [SerializeField] private GameObject[] _tabOnMarkArray;
        [SerializeField] private TextMeshProUGUI _spinText;
        [SerializeField] private GameObject _spinCostRoot;
        [SerializeField] private TextMeshProUGUI _spinCostText;
        [SerializeField] private TextMeshProUGUI _coinText;
        [Header("Motion")]
        [SerializeField] private float _introReadySeconds = 0.3f;
        [SerializeField] private float _introOpenSeconds = 0.45f;
        [SerializeField] private float _introGoSeconds = 0.95f;
        [SerializeField] private float _introEndSeconds = 0.45f;
        [SerializeField] private float _bannerSeconds = 1.4f;
        [Header("Effect")]
        [SerializeField] private float _winEffectSize = 420f;
        [SerializeField] private float _slotWinEffectSize = 230f;
        [SerializeField] private float _pillarWidth = 220f;
        [SerializeField] private float _pillarHeight = 440f;
        [SerializeField] private float _summonRevealSeconds = 0.3f;
        [SerializeField] private float _confettiEffectSize = 1080f;
        [SerializeField] private float _coinFlyInterval = 0.035f;
        [SerializeField] private float _jackpotShake = 20f;

        private BenchSlot[] _benchSlotArray;
        private List<CraftEntry> _entryList = new List<CraftEntry>(32);
        private HashSet<BattleUnit> _hiddenUnitSet = new HashSet<BattleUnit>();
        private BattleTabType _tabType;
        private int _revision = -1;
        private int _selectedBenchIndex = -1;
        private int _waveKey = -1;
        private int _phaseKey = -1;
        private int _luckKey = -1;
        private int _coinKey = -1;
        private int _costKey = -1;
        private int _ultimateKey = -1;
        private bool _isSpinLabelStop;

        public event Action<PointerEventData> FieldPressed;
        public event Action<PointerEventData> FieldDragged;
        public event Action<PointerEventData> FieldReleased;
        public event Action<int> BenchClicked;
        public event Action<int, PointerEventData> BenchDragMoved;
        public event Action<int, PointerEventData> BenchDragEnded;
        public event Action TrashClicked;
        public event Action SellClicked;
        public event Action MergeClicked;
        public event Action SettingClicked;
        public event Action<float> WorldShakeRequested;

        public RectTransform FieldArea => _fieldArea;

        public void Open()
        {
            OpenInternal();
        }

        public void PlayIntro()
        {
            _roulettePanel.ResetView();
            _slotDirector.ResetView();
            SetTab(BattleTabType.Roulette);
            Tween.Delay(_introReadySeconds, HandleIntroReady).SetLink(this);
        }

        public void ShowBanner(string title, string subTitle)
        {
            _bannerText.text = title;
            _bannerSubText.text = subTitle;
            _bannerGroup.alpha = 1f;
            Tween.Kill(_bannerGroup);
            Tween.Fade(_bannerGroup, 0f, _bannerSeconds).SetEase(EaseType.InQuad).SetLink(_bannerGroup);
        }

        public bool IsOverBench(PointerEventData eventData)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(_benchArea, eventData.position, eventData.pressEventCamera);
        }

        public bool IsOverField(PointerEventData eventData)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(_fieldArea, eventData.position, eventData.pressEventCamera);
        }

        public Vector3 GetWorldPoint(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle(_fieldArea, eventData.position, eventData.pressEventCamera, out var point);
            return point;
        }

        public void SetSelection(int selectedBenchIndex, bool canSellField, Vector3 sellWorldPosition, bool canMerge, bool isMergeReady)
        {
            if (_selectedBenchIndex != selectedBenchIndex)
            {
                _selectedBenchIndex = selectedBenchIndex;
                RefreshBench();
            }

            _sellButton.gameObject.SetActive(canSellField);
            if (canSellField)
            {
                var position = _sellButton.transform.position;
                _sellButton.transform.position = new Vector3(sellWorldPosition.x, sellWorldPosition.y, position.z);
            }

            _mergeFieldButton.gameObject.SetActive(canMerge);
            if (canMerge)
            {
                // 판매 버튼 바로 위에 쌓는다. 누를 수 있으면 노란색, 아니면 회색
                var sellRect = (RectTransform)_sellButton.transform;
                var lift = (sellRect.rect.height + _selectButtonGap) * sellRect.lossyScale.y;
                var mergePosition = _sellButton.transform.position;
                _mergeFieldButton.transform.position = new Vector3(mergePosition.x, mergePosition.y + lift, mergePosition.z);
                _mergeFieldButton.interactable = isMergeReady;
            }

            ClampSelectButtons(canSellField, canMerge);
        }

        private readonly Vector3[] _screenCorners = new Vector3[4];
        private readonly Vector3[] _buttonCorners = new Vector3[4];

        // 맨 윗줄 병사면 버튼이 화면 위로 잘리니, 잘린 만큼만 내린다
        private void ClampSelectButtons(bool hasSell, bool hasMerge)
        {
            if (hasSell == false)
            {
                return;
            }
            ((RectTransform)transform).GetWorldCorners(_screenCorners);
            var button = (RectTransform)(hasMerge ? _mergeFieldButton.transform : _sellButton.transform);
            button.GetWorldCorners(_buttonCorners);
            var overflow = _buttonCorners[1].y - _screenCorners[1].y;
            if (overflow <= 0f)
            {
                return;
            }
            _sellButton.transform.position -= new Vector3(0f, overflow, 0f);
            if (hasMerge)
            {
                _mergeFieldButton.transform.position -= new Vector3(0f, overflow, 0f);
            }
        }

        public void ShowDragGhost(Sprite sprite, PointerEventData eventData)
        {
            var point = GetWorldPoint(eventData);
            _dragGhost.gameObject.SetActive(true);
            _dragGhost.sprite = sprite;
            _dragGhost.transform.position = new Vector3(point.x, point.y, _dragGhost.transform.position.z);
        }

        public void HideDragGhost()
        {
            _dragGhost.gameObject.SetActive(false);
        }

        public Vector3 GetBenchPosition(int benchIndex)
        {
            return _benchSlotArray[benchIndex].RectTransform.position;
        }

        public void SetBenchHidden(BattleUnit unit, bool isHidden)
        {
            if (isHidden)
            {
                _hiddenUnitSet.Add(unit);
                return;
            }
            _hiddenUnitSet.Remove(unit);
            RefreshBench();
        }

        public void PlayFlight(Sprite sprite, RouletteCell cell, Vector3 worldPosition, float delay, Action onLand)
        {
            GetFly(cell, worldPosition, out var from, out var to).Play(sprite, from, to, delay, onLand);
        }

        // 칸에서 구체가 날아가 자리에 빛기둥이 내려오고, 잠깐 뒤 병사가 나온다
        public void PlaySummon(RouletteCell cell, Vector3 worldPosition, Action onReveal)
        {
            GetFly(cell, worldPosition, out var from, out var to).PlayOrb(from, to, 0f, () => HandleOrbLanded(worldPosition, onReveal));
        }

        private FlyIcon GetFly(RouletteCell cell, Vector3 worldPosition, out Vector3 from, out Vector3 to)
        {
            var fly = PrefabLoader.Get<FlyIcon>(FlyIcon.Path);
            fly.CachedTransform.SetParent(_effectRoot, false);
            fly.gameObject.SetActive(true);
            var z = _effectRoot.position.z;
            var start = _roulettePanel.GetCellPosition(cell);
            from = new Vector3(start.x, start.y, z);
            to = new Vector3(worldPosition.x, worldPosition.y, z);
            return fly;
        }

        private void HandleOrbLanded(Vector3 worldPosition, Action onReveal)
        {
            var pillar = EffectHelper.PlayUI(EffectHelper.UISummon, _effectRoot, worldPosition, _pillarWidth);
            pillar.RectTransform.sizeDelta = new Vector2(_pillarWidth, _pillarHeight);
            Tween.Delay(_summonRevealSeconds, onReveal).SetLink(this);
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var manager = BattleHelper.Manager;
            RefreshTexts(manager);

            var isLocked = manager.IsLocked || _roulettePanel.IsBusy;
            _mythicButton.interactable = isLocked == false;
            _upgradeButton.interactable = isLocked == false;
            _spinButton.interactable = _tabType != BattleTabType.Roulette || manager.IsSpinning || (manager.CanSpin && _roulettePanel.IsBusy == false);

            if (_revision == manager.Revision)
            {
                return;
            }
            _revision = manager.Revision;
            RefreshBench();
            manager.BuildCraftList(_entryList);
            _mythicRedDot.SetActive(_entryList.Count > 0 && _entryList[0].IsReady);
            if (_tabType == BattleTabType.Mythic)
            {
                _craftPanel.Refresh();
            }
            if (_tabType == BattleTabType.Upgrade)
            {
                _upgradePanel.Refresh();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _fieldInput.Pressed += HandleFieldPressed;
            _fieldInput.Dragged += HandleFieldDragged;
            _fieldInput.Released += HandleFieldReleased;
            _benchSlotArray = new BenchSlot[GameRoot.Instance.BattleConfigDataContainer.Data.BenchCount];
            ((RectTransform)_trashButton.transform).anchoredPosition = new Vector2(_benchSlotArray.Length * _benchSlotPitch, 0f);
            for(int i = 0; i < _benchSlotArray.Length; ++i)
            {
                _benchSlotArray[i] = BenchSlot.Auto.CreateForUI(_benchArea);
                _benchSlotArray[i].RectTransform.anchoredPosition = new Vector2(i * _benchSlotPitch, 0f);
                _benchSlotArray[i].Index = i;
                _benchSlotArray[i].Clicked += HandleBenchClicked;
                _benchSlotArray[i].DragMoved += HandleBenchDragMoved;
                _benchSlotArray[i].DragEnded += HandleBenchDragEnded;
            }
            _roulettePanel.SpinStarted += _slotDirector.BeginSpin;
            _roulettePanel.ReelStopped += HandleReelStopped;
            _roulettePanel.ReachStarted += HandleReachStarted;
            _roulettePanel.ReachBeat += _slotDirector.ShakeSmall;
            _roulettePanel.ReachEnded += HandleReachEnded;
            _roulettePanel.WinStarted += HandleWinStarted;
            _roulettePanel.PatternPresented += HandlePatternPresented;
            _roulettePanel.BigWinPresented += HandleBigWinPresented;
            _roulettePanel.SpinFinished += HandleSpinFinished;
            _mythicButton.onClick.AddListener(HandleMythicClicked);
            _mergeFieldButton.onClick.AddListener(HandleFieldMergeClicked);
            _upgradeButton.onClick.AddListener(HandleUpgradeClicked);
            _spinButton.onClick.AddListener(HandleSpinClicked);
            _settingButton.onClick.AddListener(HandleSettingClicked);
            _trashButton.onClick.AddListener(HandleTrashClicked);
            _sellButton.onClick.AddListener(HandleSellClicked);
            _ultimateButton.onClick.AddListener(HandleUltimateClicked);
        }

        protected override void OnOpening()
        {
            _revision = -1;
            _waveKey = -1;
            _phaseKey = -1;
            _luckKey = -1;
            _coinKey = -1;
            _costKey = -1;
            _ultimateKey = -1;
            _ultimateIcon.sprite = BattleHelper.GetGreatHeroSprite();
            _selectedBenchIndex = -1;
            _hiddenUnitSet.Clear();
            _bannerGroup.alpha = 0f;
            _sellButton.gameObject.SetActive(false);
            _mergeFieldButton.gameObject.SetActive(false);
            _dragGhost.gameObject.SetActive(false);
            _spinText.text = Localization.GetString(LocalKey.Battle_Spin);
            _sellText.text = Localization.GetString(LocalKey.Battle_Sell, GameRoot.Instance.BattleConfigDataContainer.Data.SellCoin);
            _isSpinLabelStop = false;
            AddUpdate(this);
        }

        protected override void OnClose()
        {
            RemoveUpdate(this);
            Tween.Kill(this);
            CloseTab();
        }

        private void RefreshTexts(BattleManager manager)
        {
            var waveKey = manager.WaveIndex;
            if (_waveKey != waveKey)
            {
                _waveKey = waveKey;
                _waveText.text = Localization.GetString(LocalKey.Battle_Wave, manager.WaveIndex + 1, manager.WaveCount);
            }

            var seconds = (int)manager.WaveSeconds;
            if (_phaseKey != seconds)
            {
                _phaseKey = seconds;
                _phaseText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }

            var luckKey = (int)Math.Round(manager.DryRate * 100d);
            if (_luckKey != luckKey)
            {
                _luckKey = luckKey;
                _luckText.text = luckKey > 0 ? Localization.GetString(LocalKey.Battle_Luck, luckKey) : string.Empty;
            }

            var isCoinChanged = _coinKey != manager.Coin;
            if (isCoinChanged)
            {
                _coinKey = manager.Coin;
                _coinText.text = manager.Coin.ToString();
            }

            var costKey = manager.IsFreeSpin ? 0 : manager.SpinCost;
            if (_costKey != costKey || isCoinChanged)
            {
                _costKey = costKey;
                var need = manager.IsFreeSpin ? Localization.GetString(LocalKey.Battle_Free) : costKey.ToString();
                _spinCostText.text = need + " / " + manager.Coin;
            }

            var isStop = manager.IsSpinning && _tabType == BattleTabType.Roulette;
            if (_isSpinLabelStop != isStop)
            {
                _isSpinLabelStop = isStop;
                _spinText.text = Localization.GetString(isStop ? LocalKey.Battle_Stop : LocalKey.Battle_Spin);
                _spinCostRoot.SetActive(isStop == false);
            }

            var ultimateKey = Mathf.CeilToInt((float)manager.UltimateSeconds);
            _ultimateFill.fillAmount = (float)(manager.UltimateSeconds / GameRoot.Instance.GreatHero.UltimateCooldown);
            if (_ultimateKey != ultimateKey)
            {
                _ultimateKey = ultimateKey;
                _ultimateText.text = ultimateKey > 0 ? ultimateKey.ToString() : string.Empty;
            }
        }

        private void RefreshBench()
        {
            var benchList = BattleHelper.Manager.BenchList;
            for(int i = 0; i < _benchSlotArray.Length; ++i)
            {
                var unit = i < benchList.Count ? benchList[i] : null;
                _benchSlotArray[i].SetUnit(unit != null && _hiddenUnitSet.Contains(unit) ? null : unit, i == _selectedBenchIndex);
            }
            var selected = _selectedBenchIndex >= 0 ? benchList[_selectedBenchIndex] : null;
            _trashButton.interactable = selected != null && selected.IsMythic == false;
        }

        private void SetTab(BattleTabType tabType)
        {
            CloseTab();
            _tabType = tabType;
            _roulettePanel.gameObject.SetActive(tabType == BattleTabType.Roulette);
            if (tabType == BattleTabType.Mythic)
            {
                _craftPanel.Open();
            }
            if (tabType == BattleTabType.Upgrade)
            {
                _upgradePanel.Open();
            }
            for(int i = 0; i < _tabOnMarkArray.Length; ++i)
            {
                if (_tabOnMarkArray[i] != null)
                {
                    _tabOnMarkArray[i].SetActive(i == (int)tabType);
                }
            }
        }

        private void CloseTab()
        {
            if (_tabType == BattleTabType.Mythic)
            {
                _craftPanel.Close();
            }
            if (_tabType == BattleTabType.Upgrade)
            {
                _upgradePanel.Close();
            }
            _tabType = BattleTabType.Roulette;
        }

        private void HandleIntroReady()
        {
            ShowBanner(Localization.GetString(LocalKey.Battle_Ready), string.Empty);
            Tween.Delay(_introOpenSeconds, HandleIntroOpen).SetLink(this);
        }

        private void HandleIntroOpen()
        {
            _roulettePanel.OpenShutter();
            Tween.Delay(_introGoSeconds, HandleIntroGo).SetLink(this);
        }

        private void HandleIntroGo()
        {
            ShowBanner(Localization.GetString(LocalKey.Battle_Go), string.Empty);
            Tween.Delay(_introEndSeconds, BattleHelper.Manager.EndIntro).SetLink(this);
        }

        private void HandleReelStopped(int column)
        {
            _slotDirector.ShakeSmall();
        }

        private void HandleReachStarted()
        {
            _slotDirector.SetReach(true);
        }

        private void HandleReachEnded(bool isHit)
        {
            _slotDirector.SetReach(false);
            if (isHit)
            {
                _slotDirector.Flash();
                PlayConfetti();
            }
        }

        private void HandleWinStarted()
        {
            _slotDirector.Flash();
            _slotDirector.ShakeBig();
        }

        private void HandlePatternPresented(RoulettePattern pattern)
        {
            var cellList = pattern.CellList;
            for(int i = 0; i < cellList.Count; ++i)
            {
                EffectHelper.PlayUI(EffectHelper.UISlotWin, _effectRoot, _roulettePanel.GetCellPosition(cellList[i]), _slotWinEffectSize);
            }
            _slotDirector.ShakeSmall();
            if (pattern.Symbol != RouletteEvaluator.CoinSymbol)
            {
                return;
            }
            for(int i = 0; i < cellList.Count; ++i)
            {
                PlayFlight(_coinIcon.sprite, cellList[i], _coinIcon.rectTransform.position, i * _coinFlyInterval, null);
            }
        }

        private void HandleBigWinPresented(int lineCount, bool isJackpot)
        {
            _slotDirector.Flash();
            _slotDirector.ShakeBig();
            PlayConfetti();
            if (isJackpot)
            {
                WorldShakeRequested?.Invoke(_jackpotShake);
            }
        }

        private void PlayConfetti()
        {
            EffectHelper.PlayUI(EffectHelper.UIConfetti, _effectRoot, _slotDirector.RectTransform.position, _confettiEffectSize);
        }

        private void HandleSpinFinished(SpinOutcome outcome)
        {
            _slotDirector.EndSpin();
            if (outcome.UnitCount == 0)
            {
                return;
            }
            var count = outcome.PatternList.Count;
            var title = outcome.IsJackpot
                ? Localization.GetString(LocalKey.Battle_Jackpot)
                : count >= 2 ? Localization.GetString(LocalKey.Battle_BingoLines, count) : Localization.GetString(LocalKey.Battle_Bingo);
            ShowBanner(title, Localization.GetString(outcome.IsFiveLine ? LocalKey.Battle_UnitDeployed : LocalKey.Battle_UnitGained, outcome.UnitCount));
        }

        private void HandleMythicClicked()
        {
            if (_tabType == BattleTabType.Mythic)
            {
                _craftPanel.Execute();
                return;
            }
            SetTab(BattleTabType.Mythic);
        }

        private void HandleUpgradeClicked()
        {
            if (_tabType != BattleTabType.Upgrade)
            {
                SetTab(BattleTabType.Upgrade);
            }
        }

        private void HandleSpinClicked()
        {
            if (_tabType != BattleTabType.Roulette)
            {
                SetTab(BattleTabType.Roulette);
                return;
            }
            if (BattleHelper.Manager.IsSpinning)
            {
                _roulettePanel.Slam();
                return;
            }
            _roulettePanel.Spin();
        }

        private void HandleUltimateClicked()
        {
            BattleHelper.Manager.CastUltimate();
        }

        private void HandleFieldPressed(PointerEventData eventData)
        {
            FieldPressed?.Invoke(eventData);
        }

        private void HandleFieldDragged(PointerEventData eventData)
        {
            FieldDragged?.Invoke(eventData);
        }

        private void HandleFieldReleased(PointerEventData eventData)
        {
            FieldReleased?.Invoke(eventData);
        }

        private void HandleBenchClicked(BenchSlot slot)
        {
            BenchClicked?.Invoke(slot.Index);
        }

        private void HandleBenchDragMoved(BenchSlot slot, PointerEventData eventData)
        {
            BenchDragMoved?.Invoke(slot.Index, eventData);
        }

        private void HandleBenchDragEnded(BenchSlot slot, PointerEventData eventData)
        {
            BenchDragEnded?.Invoke(slot.Index, eventData);
        }

        private void HandleTrashClicked()
        {
            TrashClicked?.Invoke();
        }

        private void HandleSellClicked()
        {
            SellClicked?.Invoke();
        }

        private void HandleFieldMergeClicked()
        {
            MergeClicked?.Invoke();
        }

        private void HandleSettingClicked()
        {
            SettingClicked?.Invoke();
        }
    }
}

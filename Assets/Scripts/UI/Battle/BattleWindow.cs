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

using Game.DataLoader;
namespace Game.UI
{
    public enum BattleTabType
    {
        Slot,
        Mythic,
        Upgrade,
    }

    public class BattleWindow : BaseWindow, IUpdate
    {
        private const string EnemyIconName = "enemy_f_slime_idle_0";

        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public static readonly WindowKey<BattleWindow> Key = new WindowKey<BattleWindow>("UI/Windows/BattleWindow");

        [Header("Field")]
        [SerializeField] private RectTransform _fieldArea;
        [SerializeField] private FieldInput _fieldInput;
        [SerializeField] private TextMeshProUGUI _waveText;
        [SerializeField] private TextMeshProUGUI _phaseText;
        [SerializeField] private TextMeshProUGUI _luckText;
        [SerializeField] private Image _enemyIcon;
        [SerializeField] private TextMeshProUGUI _enemyText;
        [SerializeField] private Image _screenFlash;
        [SerializeField] private Button _coinButton;
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _luckButton;
        [SerializeField] private Button _countButton;
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _previewButton;
        [SerializeField] private Image _previewIcon;
        [SerializeField] private Sprite _previewSprite;
        [SerializeField] private Sprite _previewBackSprite;
        [SerializeField] private GameObject[] _previewHideArray;
        [SerializeField] private TextMeshProUGUI _countText;
        [SerializeField] private RectTransform _tooltip;
        [SerializeField] private TextMeshProUGUI _tooltipText;
        [SerializeField] private Button _sellButton;
        [SerializeField] private Button _mergeFieldButton;
        [SerializeField] private LocalizeText _sellLabel;
        [Header("Machine")]
        [SerializeField] private SlotPanel _slotPanel;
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
        [SerializeField] private GameObject _spinRoot;
        [SerializeField] private GameObject _spinShine;
        [SerializeField] private GameObject _stopRoot;
        [SerializeField] private GameObject _spinCostIcon;
        [SerializeField] private TextMeshProUGUI _spinCostText;
        [SerializeField] private TextMeshProUGUI _coinText;

        private List<ParticleFx> _slotWinList = new List<ParticleFx>(16);
        private List<CraftEntry> _entryList = new List<CraftEntry>(32);
        private BattleTabType _tabType;
        private int _revision = -1;
        private int _waveKey = -1;
        private int _phaseKey = -1;
        private int _luckKey = -1;
        private int _coinKey = -1;
        private int _costKey = -1;
        private int _countKey = -1;
        private int _enemyKey = -1;
        private int _previewKey = -1;
        private readonly Dictionary<TextMeshProUGUI, (Vector2 Position, Color Color)> _denyBaseDict = new Dictionary<TextMeshProUGUI, (Vector2, Color)>();
        private bool _isSpinLabelStop;
        private RectTransform _tooltipTarget;
        private ToastWindow _toastWindow;

        public event Action<PointerEventData> FieldPressed;
        public event Action<PointerEventData> FieldDragged;
        public event Action<PointerEventData> FieldReleased;
        public event Action SellClicked;
        public event Action MergeClicked;
        public event Action SettingClicked;
        public event Action StartClicked;
        public event Action ShopClicked;
        public event Action<float> WorldShakeRequested;

        public RectTransform FieldArea => _fieldArea;

        private Vector3 CoinIconCenter => _coinIcon.rectTransform.TransformPoint(_coinIcon.rectTransform.rect.center);

        public void Open()
        {
            OpenInternal();
        }

        public void PlayIntro()
        {
            _slotPanel.ResetView();
            _slotDirector.ResetView();
            SetTab(BattleTabType.Slot);
            Tween.Delay(Config.BattleWindowIntroReadySeconds, () => _slotPanel.PlayIntroSpin(HandleIntroStopped)).SetLink(this);
        }

        public void PlayScreenFlash()
        {
            _screenFlash.gameObject.SetActive(true);
            SetScreenFlash(0f);
            Tween.Delay(Config.DefeatFlashDelay, () => Tween.Value(0f, 1f, Config.DefeatFlashFadeIn, SetScreenFlash).SetEase(EaseType.OutQuad).SetLink(this)
                .SetOnComplete(() => Tween.Value(1f, 0f, Config.DefeatFlashFadeOut, SetScreenFlash).SetEase(EaseType.InQuad).SetLink(this)
                    .SetOnComplete(() => _screenFlash.gameObject.SetActive(false)))).SetLink(this);
        }

        private void SetScreenFlash(float alpha)
        {
            var color = _screenFlash.color;
            color.a = alpha;
            _screenFlash.color = color;
        }

        public void BindToast(ToastWindow toastWindow)
        {
            _toastWindow = toastWindow;
            _slotPanel.BindToast(toastWindow);
        }

        public void ShowBanner(string title, string subTitle)
        {
            _toastWindow.ShowCenter(title, subTitle);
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

        public void SetSelection(bool canSellField, Vector3 sellWorldPosition, bool canMerge, bool isMergeReady)
        {
            _sellButton.gameObject.SetActive(canSellField);
            if (canSellField)
            {
                var position = _sellButton.transform.position;
                _sellButton.transform.position = new Vector3(sellWorldPosition.x, sellWorldPosition.y, position.z);
            }

            _mergeFieldButton.gameObject.SetActive(canMerge);
            if (canMerge)
            {
                var sellRect = (RectTransform)_sellButton.transform;
                var lift = (sellRect.rect.height + Config.BattleWindowSelectButtonGap) * sellRect.lossyScale.y;
                var mergePosition = _sellButton.transform.position;
                _mergeFieldButton.transform.position = new Vector3(mergePosition.x, mergePosition.y + lift, mergePosition.z);
                _mergeFieldButton.interactable = isMergeReady;
            }

            ClampSelectButtons(canSellField, canMerge);
        }

        private readonly Vector3[] _screenCorners = new Vector3[4];
        private readonly Vector3[] _buttonCorners = new Vector3[4];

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

        public void PlayFlight(Sprite sprite, RouletteCell cell, Vector3 worldPosition, float delay, Action onLand)
        {
            GetFly(cell, worldPosition, out var from, out var to).Play(sprite, from, to, delay, onLand);
        }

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
            var start = _slotPanel.GetCellPosition(cell);
            from = new Vector3(start.x, start.y, z);
            to = new Vector3(worldPosition.x, worldPosition.y, z);
            return fly;
        }

        public void PlaySummonPillar(Vector3 worldPosition)
        {
            EffectHelper.PlayUI(EffectHelper.UISummon, _effectRoot, worldPosition, Config.BattleWindowPillarWidth);
        }

        private void HandleOrbLanded(Vector3 worldPosition, Action onReveal)
        {
            PlaySummonPillar(worldPosition);
            Tween.Delay(Config.BattleWindowSummonRevealSeconds, onReveal).SetLink(this);
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var manager = BattleHelper.Manager;
            RefreshTexts(manager);

            var isLocked = manager.IsLocked || _slotPanel.IsBusy || manager.CanAct == false;
            _mythicButton.interactable = isLocked == false;
            _upgradeButton.interactable = isLocked == false;
            _shopButton.interactable = manager.CanAct;
            RefreshPreview(manager);
            _startButton.interactable = manager.CanStartWave && _slotPanel.IsBusy == false;
            _spinShine.SetActive(_tabType == BattleTabType.Slot && manager.CanSpin && _slotPanel.IsBusy == false);
            _spinButton.interactable = _tabType != BattleTabType.Slot || manager.IsSpinning || _slotPanel.IsBusy || manager.CanAct;

            if (_revision == manager.Revision)
            {
                return;
            }
            _revision = manager.Revision;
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
            _slotPanel.SpinStarted += _slotDirector.BeginSpin;
            _slotPanel.SpinStarted += StopSlotWin;
            _slotPanel.SpinStopped += _slotDirector.EndGlow;
            _slotPanel.ReelStopped += HandleReelStopped;
            _slotPanel.ReachStarted += HandleReachStarted;
            _slotPanel.ReachBeat += _slotDirector.ShakeSmall;
            _slotPanel.ReachEnded += HandleReachEnded;
            _slotPanel.WinStarted += HandleWinStarted;
            _slotPanel.PatternPresented += HandlePatternPresented;
            _slotPanel.BigWinPresented += HandleBigWinPresented;
            _slotPanel.SpinFinished += HandleSpinFinished;
            _mythicButton.onClick.AddListener(HandleMythicClicked);
            _mergeFieldButton.onClick.AddListener(HandleFieldMergeClicked);
            _upgradeButton.onClick.AddListener(HandleUpgradeClicked);
            _spinButton.onClick.AddListener(HandleSpinClicked);
            _settingButton.onClick.AddListener(HandleSettingClicked);
            _coinButton.onClick.AddListener(HandleCoinClicked);
            _startButton.onClick.AddListener(HandleStartClicked);
            _luckButton.onClick.AddListener(HandleLuckClicked);
            _countButton.onClick.AddListener(HandleCountClicked);
            _previewButton.onClick.AddListener(HandlePreviewClicked);
            _shopButton.onClick.AddListener(HandleShopClicked);
            _sellButton.onClick.AddListener(HandleSellClicked);
        }

        protected override void OnOpening()
        {
            _revision = -1;
            _waveKey = -1;
            _previewKey = -1;
            _screenFlash.gameObject.SetActive(false);
            _phaseKey = -1;
            _luckKey = -1;
            _coinKey = -1;
            _costKey = -1;
            _countKey = -1;
            _enemyIcon.sprite = BattleHelper.GetSprite(EnemyIconName);
            HideTooltip();
            _sellButton.gameObject.SetActive(false);
            _mergeFieldButton.gameObject.SetActive(false);
            _sellLabel.SetArgs(GameRoot.Instance.BattleConfigDataContainer.Data.SellCoin);
            _isSpinLabelStop = false;
            _spinRoot.SetActive(true);
            _stopRoot.SetActive(false);
            AddUpdate(this);
        }

        protected override void OnClose()
        {
            RemoveUpdate(this);
            Tween.Kill(this);
            Tween.Kill(_tooltip);
            foreach (var pair in _denyBaseDict)
            {
                Tween.Kill(pair.Key);
                pair.Key.rectTransform.anchoredPosition = pair.Value.Position;
                pair.Key.color = pair.Value.Color;
            }
            CloseTab();
        }

        private void RefreshPreview(BattleManager manager)
        {
            var isFight = manager.IsFightStep;
            _startButton.gameObject.SetActive(isFight == false && manager.IsPreview == false);
            var key = (isFight ? 1 : 0) + (manager.IsPreview ? 2 : 0);
            if (_previewKey == key)
            {
                return;
            }
            _previewKey = key;
            _previewButton.gameObject.SetActive(isFight == false);
            _previewIcon.sprite = manager.IsPreview ? _previewBackSprite : _previewSprite;
            for(int i = 0; i < _previewHideArray.Length; ++i)
            {
                _previewHideArray[i].SetActive(manager.IsPreview == false);
            }
        }

        private void HandleShopClicked()
        {
            ShopClicked?.Invoke();
        }

        private void HandlePreviewClicked()
        {
            var manager = BattleHelper.Manager;
            manager.SetPreview(manager.IsPreview == false);
        }

        private void RefreshTexts(BattleManager manager)
        {
            var waveKey = manager.WaveIndex;
            if (_waveKey != waveKey)
            {
                _waveKey = waveKey;
                _waveText.SetText(Localization.GetString(LocalKey.Battle_Wave), manager.WaveIndex + 1, manager.WaveCount);
            }

            var seconds = (int)Math.Ceiling(manager.IsFightStep ? Math.Max(0d, manager.FightLimit - manager.FightSeconds) : manager.FightLimit);
            if (_phaseKey != seconds)
            {
                _phaseKey = seconds;
                _phaseText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }

            var luckKey = (int)Math.Round(manager.DryRate * 100d);
            if (_luckKey != luckKey)
            {
                _luckKey = luckKey;
                _luckText.SetText(Localization.GetString(LocalKey.Battle_Luck), luckKey);
            }

            var countKey = manager.HeroCount * 1000 + manager.MaxHeroCount;
            if (_countKey != countKey)
            {
                _countKey = countKey;
                _countText.SetText(Localization.GetString(LocalKey.Battle_Count), manager.HeroCount, manager.MaxHeroCount);
            }

            var enemyKey = manager.WaveEnemyLeft * 100000 + manager.WaveEnemyTotal;
            if (_enemyKey != enemyKey)
            {
                _enemyKey = enemyKey;
                _enemyText.SetText(Localization.GetString(LocalKey.Battle_Count), manager.WaveEnemyLeft, manager.WaveEnemyTotal);
            }

            var isCoinChanged = _coinKey != manager.Coin;
            if (isCoinChanged)
            {
                _coinKey = manager.Coin;
                _coinText.SetText("{0}", manager.Coin);
            }

            var costKey = manager.IsFreeSpin ? 0 : manager.SpinCost;
            if (_costKey != costKey)
            {
                _costKey = costKey;
                _spinCostIcon.SetActive(manager.IsFreeSpin == false);
                _spinCostText.text = manager.IsFreeSpin ? Localization.GetString(LocalKey.Battle_Free) : costKey.ToString();
            }

            var isStop = (manager.IsSpinning || _slotPanel.IsBusy) && _tabType == BattleTabType.Slot;
            if (_isSpinLabelStop != isStop)
            {
                _isSpinLabelStop = isStop;
                _spinRoot.SetActive(isStop == false);
                _stopRoot.SetActive(isStop);
            }
        }

        private void SetTab(BattleTabType tabType)
        {
            CloseTab();
            _tabType = tabType;
            _slotPanel.gameObject.SetActive(tabType == BattleTabType.Slot);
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
            _tabType = BattleTabType.Slot;
        }

        private void HandleIntroStopped()
        {
            _slotDirector.ShakeBig();
            ShowBanner(Localization.GetString(LocalKey.Battle_Block), string.Empty);
            Tween.Delay(Config.SlotIntroBlockSeconds, HandleIntroWave).SetLink(this);
        }

        private void HandleIntroWave()
        {
            ShowBanner(Localization.GetString(LocalKey.Battle_WaveStart, BattleHelper.Manager.WaveIndex + 1), string.Empty);
            Tween.Delay(Config.BattleWindowIntroEndSeconds, BattleHelper.Manager.EndIntro).SetLink(this);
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

        private void StopSlotWin()
        {
            for(int i = _slotWinList.Count - 1; i >= 0; --i)
            {
                _slotWinList[i].Stop();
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
                var cellRect = _slotPanel.GetCellRect(cellList[i]);
                var effect = EffectHelper.PlayUIAttached(EffectHelper.UISlotWin, cellRect, cellRect.rect.height);
                effect.Completed = () => _slotWinList.Remove(effect);
                _slotWinList.Add(effect);
            }
            _slotDirector.ShakeSmall();
            if (_slotPanel.IsJackpot)
            {
                return;
            }
            var coinCount = GameRoot.Instance.RouletteLineDataContainer.Get(pattern.LineType).CoinCount;
            PlayCoinFlight(cellList, coinCount);
        }

        private void PlayCoinFlight(List<RouletteCell> cellList, int coinCount)
        {
            for(int i = 0; i < coinCount; ++i)
            {
                PlayFlight(_coinIcon.sprite, cellList[i % cellList.Count], CoinIconCenter, i * Config.BattleWindowCoinFlyInterval, ShowCoinGain);
            }
        }

        private void ShowCoinGain()
        {
            ShowCoinGain(1);
        }

        public void PlayCoinDrop(Vector3 from, int amount, int pelletCount, float sizeRate)
        {
            var z = _effectRoot.position.z;
            for(int i = 0; i < pelletCount; ++i)
            {
                var spread = (Vector3)(UnityEngine.Random.insideUnitCircle * Config.DropSpread * _effectRoot.lossyScale.x);
                var fly = PrefabLoader.Get<FlyIcon>(FlyIcon.Path);
                fly.CachedTransform.SetParent(_effectRoot, false);
                fly.gameObject.SetActive(true);
                var isLast = i == pelletCount - 1;
                fly.Play(_coinIcon.sprite, new Vector3(from.x + spread.x, from.y + spread.y, z), new Vector3(CoinIconCenter.x, CoinIconCenter.y, z),
                    Config.DropFlyDelay + i * Config.DropFlyInterval, isLast ? () => ShowCoinGain(amount) : (Action)null, sizeRate);
            }
        }

        private void ShowCoinGain(int amount)
        {
            var text = PrefabLoader.Get<GainText>(GainText.Path);
            text.CachedTransform.SetParent(_effectRoot, false);
            text.gameObject.SetActive(true);
            var position = CoinIconCenter;
            text.Play("+" + amount, new Vector3(position.x, position.y, _effectRoot.position.z));
        }

        private void HandleBigWinPresented(int lineCount, bool isJackpot)
        {
            var key = isJackpot ? LocalKey.Battle_Jackpot : lineCount == 2 ? LocalKey.Battle_Double : lineCount == 3 ? LocalKey.Battle_Triple : LocalKey.Battle_Lines;
            ShowBanner(Localization.GetString(key, lineCount), Localization.GetString(LocalKey.Battle_UnitGained, _slotPanel.UnitCount));
            _slotDirector.Flash();
            _slotDirector.ShakeBig();
            PlayConfetti();
            if (isJackpot)
            {
                var cellList = new List<RouletteCell> { new RouletteCell(1, 2) };
                PlayCoinFlight(cellList, GameRoot.Instance.RouletteConfigDataContainer.Data.JackpotCoinCount);
                WorldShakeRequested?.Invoke(Config.BattleWindowJackpotShake);
            }
        }

        private void PlayConfetti()
        {
            EffectHelper.PlayUI(EffectHelper.UIConfetti, _effectRoot, _slotDirector.RectTransform.position, Config.BattleWindowConfettiEffectSize);
        }

        private void HandleSpinFinished(SpinOutcome outcome)
        {
            _slotDirector.EndSpin();
            if (outcome.UnitCount == 0)
            {
                return;
            }
            if (outcome.IsJackpot || outcome.PatternList.Count >= 2)
            {
                return;
            }
            ShowBanner(Localization.GetString(LocalKey.Battle_UnitGained, outcome.UnitCount), string.Empty);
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
            if (_tabType != BattleTabType.Slot)
            {
                SetTab(BattleTabType.Slot);
                return;
            }
            var manager = BattleHelper.Manager;
            if (manager.IsSpinning || _slotPanel.IsBusy)
            {
                _slotPanel.Skip();
                return;
            }
            if (manager.CanAct && manager.SpinBlock != SpinBlockType.None)
            {
                DenySpin(manager.SpinBlock);
                return;
            }
            _slotPanel.Spin();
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

        private void HandleCoinClicked()
        {
            ShowTooltip((RectTransform)_coinButton.transform, Localization.GetString(LocalKey.Battle_GoldTip));
        }

        private void HandleCountClicked()
        {
            ShowTooltip((RectTransform)_countButton.transform, Localization.GetString(LocalKey.Battle_CountTip));
        }

        private void DenySpin(SpinBlockType block)
        {
            if (block == SpinBlockType.Full)
            {
                Deny(_countText);
                ShowToast(Localization.GetString(LocalKey.Battle_SpinFull));
                return;
            }
            Deny(_coinText);
            Deny(_spinCostText);
            ShowToast(Localization.GetString(LocalKey.Battle_SpinNoCoin));
        }

        private void Deny(TextMeshProUGUI text)
        {
            var rect = text.rectTransform;
            if (_denyBaseDict.TryGetValue(text, out var origin))
            {
                Tween.Kill(text);
                rect.anchoredPosition = origin.Position;
                text.color = origin.Color;
            }
            else
            {
                origin = (rect.anchoredPosition, text.color);
                _denyBaseDict[text] = origin;
            }
            text.color = Color.red;
            Tween.Value(0f, 1f, Config.BattleWindowDenyShakeSeconds, t =>
            {
                var offset = Mathf.Sin(t * Mathf.PI * 2f * Config.BattleWindowDenyShakeCount) * Config.BattleWindowDenyShakeDistance * (1f - t);
                rect.anchoredPosition = origin.Position + Vector2.right * offset;
            }).SetLink(text).SetOnComplete(() =>
            {
                rect.anchoredPosition = origin.Position;
                text.color = origin.Color;
            });
        }

        private void ShowToast(string text)
        {
            _toastWindow.ShowCenter(text, string.Empty);
        }

        private void HandleLuckClicked()
        {
            ShowTooltip((RectTransform)_luckButton.transform, Localization.GetString(LocalKey.Battle_LuckTip));
        }

        private void ShowTooltip(RectTransform target, string text)
        {
            Tween.Kill(_tooltip);
            if (_tooltip.gameObject.activeSelf && _tooltipTarget == target)
            {
                HideTooltip();
                return;
            }
            _tooltipTarget = target;
            _tooltipText.text = text;
            var padding = Config.BattleWindowTooltipPadding;
            var size = _tooltipText.GetPreferredValues(text);
            _tooltip.sizeDelta = new Vector2(size.x + padding * 2f, size.y + padding);
            _tooltip.gameObject.SetActive(true);

            target.GetWorldCorners(_buttonCorners);
            ((RectTransform)transform).GetWorldCorners(_screenCorners);
            var half = _tooltip.rect.width * _tooltip.lossyScale.x / 2f;
            var x = Mathf.Clamp((_buttonCorners[0].x + _buttonCorners[2].x) / 2f, _screenCorners[0].x + half, _screenCorners[2].x - half);
            var y = _buttonCorners[1].y + Config.BattleWindowTooltipGap * _tooltip.lossyScale.y;
            _tooltip.position = new Vector3(x, y, _tooltip.position.z);
            Tween.Delay(Config.BattleWindowTooltipSeconds, HideTooltip).SetLink(_tooltip);
        }

        private void HideTooltip()
        {
            _tooltipTarget = null;
            _tooltip.gameObject.SetActive(false);
        }

        private void HandleStartClicked()
        {
            StartClicked?.Invoke();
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

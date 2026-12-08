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
        Roulette,
        Mythic,
        Upgrade,
    }

    public class BattleWindow : BaseWindow, IUpdate
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public static readonly WindowKey<BattleWindow> Key = new WindowKey<BattleWindow>("UI/Windows/BattleWindow");

        [Header("Field")]
        [SerializeField] private RectTransform _fieldArea;
        [SerializeField] private FieldInput _fieldInput;
        [SerializeField] private TextMeshProUGUI _waveText;
        [SerializeField] private TextMeshProUGUI _phaseText;
        [SerializeField] private TextMeshProUGUI _luckText;
        [SerializeField] private TextMeshProUGUI _enemyText;
        [SerializeField] private SlicedFilledImage _coreFill;
        [SerializeField] private TextMeshProUGUI _coreText;
        [SerializeField] private Image _screenFlash;
        [SerializeField] private Button _coinButton;
        [SerializeField] private Button _luckButton;
        [SerializeField] private Button _countButton;
        [SerializeField] private TextMeshProUGUI _countText;
        [SerializeField] private RectTransform _toast;
        [SerializeField] private CanvasGroup _toastGroup;
        [SerializeField] private TextMeshProUGUI _toastText;
        [SerializeField] private RectTransform _tooltip;
        [SerializeField] private TextMeshProUGUI _tooltipText;
        [SerializeField] private CanvasGroup _bannerGroup;
        [SerializeField] private TextMeshProUGUI _bannerText;
        [SerializeField] private TextMeshProUGUI _bannerSubText;
        [SerializeField] private Button _ultimateButton;
        [SerializeField] private Image _ultimateIcon;
        [SerializeField] private Image _ultimateFill;
        [SerializeField] private TextMeshProUGUI _ultimateText;
        [SerializeField] private Button _sellButton;
        [SerializeField] private Button _mergeFieldButton;
        [SerializeField] private TextMeshProUGUI _sellText;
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
        [SerializeField] private GameObject _spinRoot;
        [SerializeField] private GameObject _spinShine;
        [SerializeField] private GameObject _stopRoot;
        [SerializeField] private TextMeshProUGUI _spinText;
        [SerializeField] private TextMeshProUGUI _stopText;
        [SerializeField] private GameObject _spinCostIcon;
        [SerializeField] private TextMeshProUGUI _spinCostText;
        [SerializeField] private TextMeshProUGUI _coinText;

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
        private int _coreKey = -1;
        private readonly Dictionary<TextMeshProUGUI, (Vector2 Position, Color Color)> _denyBaseDict = new Dictionary<TextMeshProUGUI, (Vector2, Color)>();
        private int _ultimateKey = -1;
        private bool _isSpinLabelStop;
        private RectTransform _tooltipTarget;

        public event Action<PointerEventData> FieldPressed;
        public event Action<PointerEventData> FieldDragged;
        public event Action<PointerEventData> FieldReleased;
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
            Tween.Delay(Config.BattleWindowIntroReadySeconds, HandleIntroReady).SetLink(this);
        }

        public void PlayScreenFlash()
        {
            _screenFlash.gameObject.SetActive(true);
            SetScreenFlash(0f);
            Tween.Delay(Config.CoreBreakFlashDelay, () => Tween.Value(0f, 1f, Config.CoreBreakFlashFadeIn, SetScreenFlash).SetEase(EaseType.OutQuad).SetLink(this)
                .SetOnComplete(() => Tween.Value(1f, 0f, Config.CoreBreakFlashFadeOut, SetScreenFlash).SetEase(EaseType.InQuad).SetLink(this)
                    .SetOnComplete(() => _screenFlash.gameObject.SetActive(false)))).SetLink(this);
        }

        private void SetScreenFlash(float alpha)
        {
            var color = _screenFlash.color;
            color.a = alpha;
            _screenFlash.color = color;
        }

        public void ShowBanner(string title, string subTitle)
        {
            _bannerText.text = title;
            _bannerSubText.text = subTitle;
            _bannerGroup.alpha = 1f;
            Tween.Kill(_bannerGroup);
            Tween.Value(Config.BattleWindowBannerPopScale, 1f, Config.BattleWindowBannerPopSeconds, scale => _bannerGroup.transform.localScale = Vector3.one * scale).SetEase(EaseType.OutBack).SetLink(_bannerGroup);
            Tween.Fade(_bannerGroup, 0f, Config.BattleWindowBannerSeconds).SetEase(EaseType.InQuad).SetLink(_bannerGroup);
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
            var start = _roulettePanel.GetCellPosition(cell);
            from = new Vector3(start.x, start.y, z);
            to = new Vector3(worldPosition.x, worldPosition.y, z);
            return fly;
        }

        private void HandleOrbLanded(Vector3 worldPosition, Action onReveal)
        {
            var pillar = EffectHelper.PlayUI(EffectHelper.UISummon, _effectRoot, worldPosition, Config.BattleWindowPillarWidth);
            pillar.RectTransform.sizeDelta = new Vector2(Config.BattleWindowPillarWidth, Config.BattleWindowPillarHeight);
            Tween.Delay(Config.BattleWindowSummonRevealSeconds, onReveal).SetLink(this);
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var manager = BattleHelper.Manager;
            RefreshTexts(manager);

            var isLocked = manager.IsLocked || _roulettePanel.IsBusy;
            _mythicButton.interactable = isLocked == false;
            _upgradeButton.interactable = isLocked == false;
            _spinShine.SetActive(_tabType == BattleTabType.Roulette && manager.CanSpin && _roulettePanel.IsBusy == false);
            _spinButton.interactable = _tabType != BattleTabType.Roulette || manager.IsSpinning || (manager.CanAct && _roulettePanel.IsBusy == false);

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
            _coinButton.onClick.AddListener(HandleCoinClicked);
            _luckButton.onClick.AddListener(HandleLuckClicked);
            _countButton.onClick.AddListener(HandleCountClicked);
            _sellButton.onClick.AddListener(HandleSellClicked);
            _ultimateButton.onClick.AddListener(HandleUltimateClicked);
        }

        protected override void OnOpening()
        {
            _revision = -1;
            _waveKey = -1;
            _coreKey = -1;
            _screenFlash.gameObject.SetActive(false);
            _phaseKey = -1;
            _luckKey = -1;
            _coinKey = -1;
            _costKey = -1;
            _countKey = -1;
            _toast.gameObject.SetActive(false);
            _ultimateKey = -1;
            _ultimateIcon.sprite = BattleHelper.GetGreatHeroSprite();
            _bannerGroup.alpha = 0f;
            HideTooltip();
            _sellButton.gameObject.SetActive(false);
            _mergeFieldButton.gameObject.SetActive(false);
            _spinText.text = Localization.GetString(LocalKey.Battle_Spin);
            _stopText.text = Localization.GetString(LocalKey.Battle_Stop);
            _sellText.text = Localization.GetString(LocalKey.Battle_Sell, GameRoot.Instance.BattleConfigDataContainer.Data.SellCoin);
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
            Tween.Kill(_toastGroup);
            foreach (var pair in _denyBaseDict)
            {
                Tween.Kill(pair.Key);
                pair.Key.rectTransform.anchoredPosition = pair.Value.Position;
                pair.Key.color = pair.Value.Color;
            }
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
                _luckText.text = Localization.GetString(LocalKey.Battle_Luck, luckKey);
            }

            var countKey = manager.HeroCount * 1000 + manager.MaxHeroCount;
            if (_countKey != countKey)
            {
                _countKey = countKey;
                _countText.text = Localization.GetString(LocalKey.Battle_Count, manager.HeroCount, manager.MaxHeroCount);
            }

            var enemyKey = manager.WaveEnemyLeft * 100000 + manager.WaveEnemyTotal;
            if (_enemyKey != enemyKey)
            {
                _enemyKey = enemyKey;
                _enemyText.text = Localization.GetString(LocalKey.Battle_Count, manager.WaveEnemyLeft, manager.WaveEnemyTotal);
            }

            var coreKey = Mathf.CeilToInt((float)manager.StoneHealth);
            if (_coreKey != coreKey)
            {
                _coreKey = coreKey;
                _coreText.text = coreKey.ToString();
                _coreFill.fillAmount = Mathf.Clamp((float)(manager.StoneHealth / manager.StoneMaxHealth), Config.BattleWindowCoreFillMinimum, 1f);
            }

            var isCoinChanged = _coinKey != manager.Coin;
            if (isCoinChanged)
            {
                _coinKey = manager.Coin;
                _coinText.text = manager.Coin.ToString();
            }

            var costKey = manager.IsFreeSpin ? 0 : manager.SpinCost;
            if (_costKey != costKey)
            {
                _costKey = costKey;
                _spinCostIcon.SetActive(manager.IsFreeSpin == false);
                _spinCostText.text = manager.IsFreeSpin ? Localization.GetString(LocalKey.Battle_Free) : costKey.ToString();
            }

            var isStop = manager.IsSpinning && _tabType == BattleTabType.Roulette;
            if (_isSpinLabelStop != isStop)
            {
                _isSpinLabelStop = isStop;
                _spinRoot.SetActive(isStop == false);
                _stopRoot.SetActive(isStop);
            }

            var ultimateKey = Mathf.CeilToInt((float)manager.UltimateSeconds);
            _ultimateFill.fillAmount = (float)(manager.UltimateSeconds / GameRoot.Instance.GreatHero.UltimateCooldown);
            if (_ultimateKey != ultimateKey)
            {
                _ultimateKey = ultimateKey;
                _ultimateText.text = ultimateKey > 0 ? ultimateKey.ToString() : string.Empty;
            }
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
            Tween.Delay(Config.BattleWindowIntroOpenSeconds, HandleIntroOpen).SetLink(this);
        }

        private void HandleIntroOpen()
        {
            _roulettePanel.OpenShutter();
            Tween.Delay(Config.BattleWindowIntroGoSeconds, HandleIntroGo).SetLink(this);
        }

        private void HandleIntroGo()
        {
            ShowBanner(Localization.GetString(LocalKey.Battle_Go), string.Empty);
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
                EffectHelper.PlayUI(EffectHelper.UISlotWin, _effectRoot, _roulettePanel.GetCellPosition(cellList[i]), Config.BattleWindowSlotWinEffectSize);
            }
            _slotDirector.ShakeSmall();
            if (_roulettePanel.IsJackpot)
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
                PlayFlight(_coinIcon.sprite, cellList[i % cellList.Count], _coinIcon.rectTransform.position, i * Config.BattleWindowCoinFlyInterval, null);
            }
        }

        private void HandleBigWinPresented(int lineCount, bool isJackpot)
        {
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
            var count = outcome.PatternList.Count;
            var title = outcome.IsJackpot
                ? Localization.GetString(LocalKey.Battle_Jackpot)
                : count >= 2 ? Localization.GetString(LocalKey.Battle_BingoLines, count) : Localization.GetString(LocalKey.Battle_Bingo);
            ShowBanner(title, Localization.GetString(LocalKey.Battle_UnitGained, outcome.UnitCount));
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
            var manager = BattleHelper.Manager;
            if (manager.IsSpinning)
            {
                _roulettePanel.Slam();
                return;
            }
            if (manager.CanAct && manager.SpinBlock != SpinBlockType.None)
            {
                DenySpin(manager.SpinBlock);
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
            Tween.Kill(_toastGroup);
            _toastText.text = text;
            var padding = Config.BattleWindowTooltipPadding;
            var size = _toastText.GetPreferredValues(text);
            _toast.sizeDelta = new Vector2(size.x + padding * 2f, size.y + padding);
            _toast.anchoredPosition = Vector2.zero;
            _toastGroup.alpha = 1f;
            _toast.gameObject.SetActive(true);
            var rise = Config.BattleWindowToastRise;
            Tween.Value(0f, 1f, Config.BattleWindowToastSeconds, t =>
            {
                _toast.anchoredPosition = new Vector2(0f, rise * t);
                _toastGroup.alpha = t < 0.6f ? 1f : (1f - t) / 0.4f;
            }).SetLink(_toastGroup).SetOnComplete(() => _toast.gameObject.SetActive(false));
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

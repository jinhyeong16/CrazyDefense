using System;
using TMPro;
using UnityEngine;
using Game.Battle;
using Game.Core;
using Game.UIFramework;
using Game.Utility;

using Game.DataLoader;
namespace Game.UI
{
    public class RoulettePanel : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        [SerializeField] private Transform _reelRoot;
        [SerializeField] private TextMeshProUGUI _noticeText;
        [SerializeField] private CanvasGroup _noticeGroup;
        [SerializeField] private GameObject _shutterRoot;
        [SerializeField] private RectTransform _shutterLeft;
        [SerializeField] private RectTransform _shutterRight;
        [SerializeField] private Sprite _coinSprite;
        [SerializeField] private Sprite _wildSprite;

        private RouletteReel[] _reelArray = new RouletteReel[RouletteEvaluator.ColumnCount];
        private Sprite[] _spriteArray = new Sprite[RouletteEvaluator.RowCount];
        private Func<Sprite> _rollFiller;
        private TweenHandle _spinHandle;
        private RouletteReach _reach;
        private SpinOutcome _outcome;
        private float _elapsed;
        private float _beatElapsed;
        private int _presentIndex;
        private bool _isReachShown;

        public event Action SpinStarted;
        public event Action<int> ReelStopped;
        public event Action ReachStarted;
        public event Action ReachBeat;
        public event Action<bool> ReachEnded;
        public event Action WinStarted;
        public event Action<RoulettePattern> PatternPresented;
        public event Action<int, bool> BigWinPresented;
        public event Action<SpinOutcome> SpinFinished;

        public bool IsBusy { get; private set; }
        public bool IsJackpot => _outcome != null && _outcome.IsJackpot;

        public Vector3 GetCellPosition(RouletteCell cell)
        {
            return GetCell(cell).RectTransform.position;
        }

        public void ResetView()
        {
            Tween.Kill(this);
            IsBusy = false;
            _noticeGroup.alpha = 0f;
            _shutterRoot.SetActive(true);
            _shutterLeft.localScale = Vector3.one;
            _shutterRight.localScale = Vector3.one;
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                FillColumn(column);
                _reelArray[column].Show(_spriteArray);
                for(int row = 0; row < RouletteEvaluator.RowCount; ++row)
                {
                    _reelArray[column].GetRow(row).SetState(false, false, false);
                }
            }
        }

        public void OpenShutter()
        {
            Tween.Value(1f, 0f, Config.RoulettePanelShutterSeconds, HandleShutter).SetEase(EaseType.InOutCubic).SetLink(this).SetOnComplete(HandleShutterOpened);
        }

        public void Spin()
        {
            var manager = BattleHelper.Manager;
            if (IsBusy || manager.CanSpin == false)
            {
                return;
            }

            IsBusy = true;
            _reach = manager.BeginSpin();
            _elapsed = 0f;
            _beatElapsed = 0f;
            _isReachShown = false;
            var last = _reelArray.Length - 1;
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                var reel = _reelArray[column];
                for(int row = 0; row < RouletteEvaluator.RowCount; ++row)
                {
                    reel.GetRow(row).SetState(false, false, false);
                }
                FillColumn(column);
                if (column < last)
                {
                    reel.Spin(_spriteArray, _rollFiller, Config.RoulettePanelFillBaseCount + Config.RoulettePanelFillStepCount * column, Config.RoulettePanelFirstStopSeconds + Config.RoulettePanelStopStepSeconds * column, false);
                    continue;
                }
                var isReach = _reach != null;
                reel.Spin(_spriteArray, _rollFiller, isReach ? Config.RoulettePanelReachFillCount : Config.RoulettePanelLastFillCount, isReach ? Config.RoulettePanelReachStopSeconds : Config.RoulettePanelLastStopSeconds, isReach);
            }
            _spinHandle = Tween.Loop(HandleSpin).SetLink(this);
            SpinStarted?.Invoke();
        }

        public void Slam()
        {
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                _reelArray[column].Slam();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _rollFiller = RollFiller;
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                _reelArray[column] = RouletteReel.Auto.CreateForUI(_reelRoot);
                _reelArray[column].RectTransform.anchoredPosition = new Vector2((column - (_reelArray.Length - 1) / 2f) * Config.RoulettePanelReelPitch, 0f);
            }
        }

        private void FillColumn(int column)
        {
            var grid = BattleHelper.Manager.Grid;
            for(int row = 0; row < RouletteEvaluator.RowCount; ++row)
            {
                _spriteArray[row] = GetSprite(grid[row, column]);
            }
        }

        private RouletteCellItem GetCell(RouletteCell cell)
        {
            return _reelArray[cell.Column].GetRow(cell.Row);
        }

        private Sprite GetSprite(int symbol)
        {
            if (symbol == RouletteEvaluator.CoinSymbol)
            {
                return _coinSprite;
            }
            if (symbol == RouletteEvaluator.WildSymbol)
            {
                return _wildSprite;
            }
            return BattleHelper.GetHeroSprite(GameRoot.Instance.HeroDataContainer.Get(symbol));
        }

        private Sprite RollFiller()
        {
            return BattleHelper.GetHeroSprite(RandomUtil.Pick(GameRoot.Instance.HeroDataContainer.RouletteHeroList));
        }

        private void ShowNotice(LocalKey key, params object[] args)
        {
            _noticeText.text = Localization.GetString(key, args);
            _noticeGroup.alpha = 1f;
            Tween.Kill(_noticeGroup);
            Tween.Kill(_noticeText);
            Tween.Value(Config.RoulettePanelNoticePopScale, 1f, Config.RoulettePanelNoticePopSeconds, HandleNoticeScale).SetEase(EaseType.OutBack).SetLink(_noticeGroup);
            if (key != LocalKey.Battle_Reach)
            {
                FadeNotice();
            }
        }

        private void FadeNotice()
        {
            Tween.Fade(_noticeGroup, 0f, Config.RoulettePanelNoticeSeconds).SetEase(EaseType.InQuad).SetLink(_noticeGroup);
        }

        private void PulseNotice()
        {
            Tween.Kill(_noticeText);
            Tween.Value(Config.RoulettePanelNoticePulseScale, 1f, Config.RoulettePanelNoticePulseSeconds, HandleNoticeScale).SetEase(EaseType.OutQuad).SetLink(_noticeText);
        }

        private void HandleNoticeScale(float scale)
        {
            _noticeText.rectTransform.localScale = Vector3.one * scale;
        }

        private void HandleShutter(float scale)
        {
            _shutterLeft.localScale = new Vector3(scale, 1f, 1f);
            _shutterRight.localScale = new Vector3(scale, 1f, 1f);
        }

        private void HandleShutterOpened()
        {
            _shutterRoot.SetActive(false);
        }

        private void HandleSpin(float elapsed)
        {
            var deltaTime = elapsed - _elapsed;
            _elapsed = elapsed;

            var isAllStopped = true;
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                if (_reelArray[column].Tick(deltaTime))
                {
                    ReelStopped?.Invoke(column);
                }
                isAllStopped &= _reelArray[column].IsSpinning == false;
            }

            if (_reach != null && _isReachShown == false && _reelArray[_reelArray.Length - 2].IsSpinning == false)
            {
                _isReachShown = true;
                for(int i = 0; i < _reach.CellList.Count; ++i)
                {
                    GetCell(_reach.CellList[i]).SetState(false, true, false);
                }
                ShowNotice(LocalKey.Battle_Reach);
                ReachStarted?.Invoke();
            }
            if (_isReachShown && isAllStopped == false)
            {
                _beatElapsed += deltaTime;
                if (_beatElapsed >= Config.RoulettePanelReachBeatSeconds)
                {
                    _beatElapsed = 0f;
                    PulseNotice();
                    ReachBeat?.Invoke();
                }
            }
            if (isAllStopped)
            {
                _spinHandle.Kill();
                FinishSpin();
            }
        }

        private void FinishSpin()
        {
            _outcome = BattleHelper.Manager.CompleteSpin();
            var isMiss = _outcome.PatternList.Count == 0;
            if (_reach != null)
            {
                for(int i = 0; i < _reach.CellList.Count; ++i)
                {
                    GetCell(_reach.CellList[i]).SetState(false, false, isMiss);
                }
                ReachEnded?.Invoke(_reach.IsHit && isMiss == false);
                FadeNotice();
            }
            if (isMiss)
            {
                Complete();
                return;
            }

            if (_reach != null && _reach.IsHit)
            {
                ShowNotice(LocalKey.Battle_Hit);
                Tween.Delay(Config.RoulettePanelHitPauseSeconds, BeginPresent).SetLink(this);
                return;
            }
            BeginPresent();
        }

        private void BeginPresent()
        {
            _presentIndex = 0;
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                for(int row = 0; row < RouletteEvaluator.RowCount; ++row)
                {
                    _reelArray[column].GetRow(row).SetState(false, false, true);
                }
            }
            WinStarted?.Invoke();
            Tween.Delay(Config.RoulettePanelWinPauseSeconds, PresentNext).SetLink(this);
        }

        private void PresentNext()
        {
            if (_presentIndex >= _outcome.PatternList.Count)
            {
                FinishPresent();
                return;
            }

            var pattern = _outcome.PatternList[_presentIndex];
            for(int i = 0; i < pattern.CellList.Count; ++i)
            {
                GetCell(pattern.CellList[i]).SetState(true, false, false);
            }
            PatternPresented?.Invoke(pattern);
            var seconds = Mathf.Max(Config.RoulettePanelPresentStepMinimumSeconds, Config.RoulettePanelPresentStepSeconds - Config.RoulettePanelPresentStepShrinkSeconds * _presentIndex);
            ++_presentIndex;
            Tween.Delay(seconds, PresentNext).SetLink(this);
        }

        private void FinishPresent()
        {
            var count = _outcome.PatternList.Count;
            if (_outcome.IsJackpot == false && count < 2)
            {
                Complete();
                return;
            }

            if (_outcome.IsJackpot)
            {
                ShowNotice(LocalKey.Battle_Jackpot);
            }
            else if (count == 2)
            {
                ShowNotice(LocalKey.Battle_Double);
            }
            else if (count == 3)
            {
                ShowNotice(LocalKey.Battle_Triple);
            }
            else
            {
                ShowNotice(LocalKey.Battle_Lines, count);
            }
            BigWinPresented?.Invoke(count, _outcome.IsJackpot);
            Tween.Delay(Config.RoulettePanelBigWinSeconds, Complete).SetLink(this);
        }

        private void Complete()
        {
            IsBusy = false;
            SpinFinished?.Invoke(_outcome);
        }
    }
}

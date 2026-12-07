using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Game.Battle;
using Game.Core;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class RoulettePanel : BaseComponent
    {
        [SerializeField] private Transform _reelRoot;
        [SerializeField] private float _reelPitch = 198f;
        [SerializeField] private TextMeshProUGUI _noticeText;
        [SerializeField] private CanvasGroup _noticeGroup;
        [SerializeField] private GameObject _shutterRoot;
        [SerializeField] private RectTransform _shutterLeft;
        [SerializeField] private RectTransform _shutterRight;
        [SerializeField] private Sprite _coinSprite;
        [SerializeField] private Sprite _wildSprite;
        [Header("Reel")]
        [SerializeField] private float _firstStopSeconds = 0.7f;
        [SerializeField] private float _stopStepSeconds = 0.25f;
        [SerializeField] private float _lastStopSeconds = 1.75f;
        [SerializeField] private float _reachStopSeconds = 3.4f;
        [SerializeField] private int _fillBaseCount = 10;
        [SerializeField] private int _fillStepCount = 5;
        [SerializeField] private int _lastFillCount = 30;
        [SerializeField] private int _reachFillCount = 40;
        [SerializeField] private float _reachBeatSeconds = 0.43f;
        [Header("Present")]
        [SerializeField] private float _hitPauseSeconds = 0.26f;
        [SerializeField] private float _winPauseSeconds = 0.13f;
        [SerializeField] private float _presentStepSeconds = 0.38f;
        [SerializeField] private float _presentStepShrinkSeconds = 0.04f;
        [SerializeField] private float _presentStepMinimumSeconds = 0.18f;
        [SerializeField] private float _bigWinSeconds = 0.6f;
        [SerializeField] private float _noticeSeconds = 1.1f;
        [SerializeField] private float _noticePopSeconds = 0.3f;
        [SerializeField] private float _noticePopScale = 0.2f;
        [SerializeField] private float _shutterSeconds = 0.7f;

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
        private List<RouletteLineBand> _bandList = new List<RouletteLineBand>(8);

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

        public Vector3 GetCellPosition(RouletteCell cell)
        {
            return GetCell(cell).RectTransform.position;
        }

        public void ResetView()
        {
            Tween.Kill(this);
            ClearBands();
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
            Tween.Value(1f, 0f, _shutterSeconds, HandleShutter).SetEase(EaseType.InOutCubic).SetLink(this).SetOnComplete(HandleShutterOpened);
        }

        public void Spin()
        {
            var manager = BattleHelper.Manager;
            if (IsBusy || manager.CanSpin == false)
            {
                return;
            }

            IsBusy = true;
            ClearBands();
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
                    reel.Spin(_spriteArray, _rollFiller, _fillBaseCount + _fillStepCount * column, _firstStopSeconds + _stopStepSeconds * column, false);
                    continue;
                }
                var isReach = _reach != null;
                reel.Spin(_spriteArray, _rollFiller, isReach ? _reachFillCount : _lastFillCount, isReach ? _reachStopSeconds : _lastStopSeconds, isReach);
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
                _reelArray[column].RectTransform.anchoredPosition = new Vector2((column - (_reelArray.Length - 1) / 2f) * _reelPitch, 0f);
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
            Tween.Value(_noticePopScale, 1f, _noticePopSeconds, HandleNoticeScale).SetEase(EaseType.OutBack).SetLink(_noticeGroup);
            Tween.Fade(_noticeGroup, 0f, _noticeSeconds).SetEase(EaseType.InQuad).SetLink(_noticeGroup);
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
                if (_beatElapsed >= _reachBeatSeconds)
                {
                    _beatElapsed = 0f;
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
            }
            if (isMiss)
            {
                Complete();
                return;
            }

            if (_reach != null && _reach.IsHit)
            {
                ShowNotice(LocalKey.Battle_Hit);
                Tween.Delay(_hitPauseSeconds, BeginPresent).SetLink(this);
                return;
            }
            BeginPresent();
        }

        private void BeginPresent()
        {
            _presentIndex = 0;
            WinStarted?.Invoke();
            Tween.Delay(_winPauseSeconds, PresentNext).SetLink(this);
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
            ShowBand(pattern);
            PatternPresented?.Invoke(pattern);
            var seconds = Mathf.Max(_presentStepMinimumSeconds, _presentStepSeconds - _presentStepShrinkSeconds * _presentIndex);
            ++_presentIndex;
            Tween.Delay(seconds, PresentNext).SetLink(this);
        }

        private void ClearBands()
        {
            for(int i = 0; i < _bandList.Count; ++i)
            {
                PrefabLoader.Release(_bandList[i]);
            }
            _bandList.Clear();
        }

        private void ShowBand(RoulettePattern pattern)
        {
            var cellList = pattern.CellList;
            var from = (Vector2)_reelRoot.InverseTransformPoint(GetCellPosition(cellList[0]));
            var to = (Vector2)_reelRoot.InverseTransformPoint(GetCellPosition(cellList[cellList.Count - 1]));
            var band = RouletteLineBand.Auto.CreateForUI(_reelRoot);
            band.RectTransform.SetAsFirstSibling();
            band.Show(from, to, pattern.LineType);
            _bandList.Add(band);
            var flash = EffectHelper.PlayUI(EffectHelper.UILineFlash, _reelRoot, _reelRoot.TransformPoint(band.Center), band.Thickness * 2.4f);
            flash.RectTransform.sizeDelta = new Vector2(band.Length * 1.1f, band.Thickness * 2.4f);
            flash.RectTransform.localRotation = Quaternion.Euler(0f, 0f, band.AngleDegree);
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
            Tween.Delay(_bigWinSeconds, Complete).SetLink(this);
        }

        private void Complete()
        {
            IsBusy = false;
            SpinFinished?.Invoke(_outcome);
        }
    }
}

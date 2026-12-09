using System;
using UnityEngine;
using Game.Battle;
using Game.Core;
using Game.UIFramework;
using Game.Utility;

using Game.DataLoader;
namespace Game.UI
{
    public class SlotPanel : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        [SerializeField] private Transform _reelRoot;
        [SerializeField] private RectTransform _noticeAnchor;
        [SerializeField] private Sprite _coinSprite;
        [SerializeField] private Sprite _wildSprite;

        private SlotReel[] _reelArray = new SlotReel[RouletteEvaluator.ColumnCount];
        private Sprite[] _spriteArray = new Sprite[RouletteEvaluator.RowCount];
        private Func<Sprite> _rollFiller;
        private TweenHandle _spinHandle;
        private RouletteReach _reach;
        private SpinOutcome _outcome;
        private float _elapsed;
        private float _beatElapsed;
        private int _presentIndex;
        private bool _isReachShown;
        private bool _isSlammed;
        private bool _isFast;
        private TweenHandle _waitHandle;
        private Action _waitNext;
        private ToastWindow _toast;
        private Action _introStopped;

        public event Action SpinStarted;
        public event Action<int> ReelStopped;
        public event Action ReachStarted;
        public event Action SpinStopped;
        public event Action ReachBeat;
        public event Action<bool> ReachEnded;
        public event Action WinStarted;
        public event Action<RoulettePattern> PatternPresented;
        public event Action<int, bool> BigWinPresented;
        public event Action<SpinOutcome> SpinFinished;

        public bool IsBusy { get; private set; }
        public bool IsJackpot => _outcome != null && _outcome.IsJackpot;
        public int UnitCount => _outcome == null ? 0 : _outcome.UnitCount;

        public void BindToast(ToastWindow toast)
        {
            _toast = toast;
        }

        public Vector3 GetCellPosition(RouletteCell cell)
        {
            return GetCell(cell).RectTransform.position;
        }

        public RectTransform GetCellRect(RouletteCell cell)
        {
            return GetCell(cell).RectTransform;
        }

        public void ResetView()
        {
            Tween.Kill(this);
            IsBusy = false;
            _toast.HideSlot();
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

        public void PlayIntroSpin(Action onStopped)
        {
            _introStopped = onStopped;
            _elapsed = 0f;
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                FillColumn(column);
                _reelArray[column].Spin(_spriteArray, _rollFiller, Config.SlotIntroFillCount, Config.SlotIntroSpinSeconds, false);
            }
            _spinHandle = Tween.Loop(HandleIntroSpin).SetLink(this);
        }

        public void Spin()
        {
            var manager = BattleHelper.Manager;
            if (IsBusy || manager.CanSpin == false)
            {
                return;
            }

            IsBusy = true;
            _toast.HideSlot();
            _isSlammed = false;
            _isFast = false;
            _waitNext = null;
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

        public void Skip()
        {
            if (_isSlammed == false && _spinHandle != null && _spinHandle.Done == false && IsAnyReelSpinning())
            {
                _isSlammed = true;
                for(int column = 0; column < _reelArray.Length; ++column)
                {
                    _reelArray[column].Slam();
                }
                return;
            }
            _isFast = true;
            if (_waitNext != null)
            {
                _waitHandle.Kill();
                var next = _waitNext;
                _waitNext = null;
                Wait(0f, next);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _rollFiller = RollFiller;
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                _reelArray[column] = SlotReel.Auto.CreateForUI(_reelRoot);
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

        private bool IsAnyReelSpinning()
        {
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                if (_reelArray[column].IsSpinning)
                {
                    return true;
                }
            }
            return false;
        }

        private void Wait(float seconds, Action next)
        {
            _waitNext = next;
            _waitHandle = Tween.Delay(_isFast ? seconds * Config.RoulettePanelSkipRate : seconds, HandleWaitDone).SetLink(this);
        }

        private void HandleWaitDone()
        {
            var next = _waitNext;
            _waitNext = null;
            next?.Invoke();
        }

        private SlotCell GetCell(RouletteCell cell)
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
            _toast.ShowSlot(Localization.GetString(key, args), _noticeAnchor.position, key == LocalKey.Battle_Reach);
        }

        private void HandleIntroSpin(float elapsed)
        {
            var deltaTime = elapsed - _elapsed;
            _elapsed = elapsed;
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                _reelArray[column].Tick(deltaTime);
            }
            if (IsAnyReelSpinning())
            {
                return;
            }
            _spinHandle.Kill();
            _introStopped?.Invoke();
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
                    _toast.PulseSlot();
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
            SpinStopped?.Invoke();
            _outcome = BattleHelper.Manager.CompleteSpin();
            var isMiss = _outcome.PatternList.Count == 0;
            if (_reach != null)
            {
                for(int i = 0; i < _reach.CellList.Count; ++i)
                {
                    GetCell(_reach.CellList[i]).SetState(false, false, isMiss);
                }
                ReachEnded?.Invoke(_reach.IsHit && isMiss == false);
                if (isMiss)
                {
                    ShowNotice(LocalKey.Battle_ReachMiss);
                }
                else
                {
                    _toast.FadeSlot();
                }
            }
            if (isMiss)
            {
                Complete();
                return;
            }

            if (_reach != null && _reach.IsHit)
            {
                ShowNotice(LocalKey.Battle_Hit);
                if (_isSlammed)
                {
                    BeginPresent();
                    return;
                }
                Wait(Config.RoulettePanelHitPauseSeconds, BeginPresent);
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
            Wait(Config.RoulettePanelWinPauseSeconds, PresentNext);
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
            Wait(seconds, PresentNext);
        }

        private void FinishPresent()
        {
            var count = _outcome.PatternList.Count;
            if (_outcome.IsJackpot == false && count < 2)
            {
                Complete();
                return;
            }

            BigWinPresented?.Invoke(count, _outcome.IsJackpot);
            Wait(Config.RoulettePanelBigWinSeconds, Complete);
        }

        private void Complete()
        {
            IsBusy = false;
            for(int column = 0; column < _reelArray.Length; ++column)
            {
                for(int row = 0; row < RouletteEvaluator.RowCount; ++row)
                {
                    _reelArray[column].GetRow(row).FadeOut();
                }
            }
            SpinFinished?.Invoke(_outcome);
        }
    }
}

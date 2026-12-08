using System;
using UnityEngine;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.UI
{
    public class LoadingWindow : BaseWindow
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public static readonly WindowKey<LoadingWindow> Key = new WindowKey<LoadingWindow>("UI/Windows/LoadingWindow");

        [SerializeField] private CanvasGroup _canvasGroup;

        private Action _onCovered;
        private Action _onRevealed;

        /// <summary> 화면을 덮은 뒤 onCovered 에서 화면을 바꾸고, 걷히기 시작할 때 onRevealed 를 부른다 </summary>
        public void Play(Action onCovered, Action onRevealed = null)
        {
            if (IsOpen())
            {
                return;
            }

            _onCovered = onCovered;
            _onRevealed = onRevealed;
            OpenInternal();
            _canvasGroup.alpha = 0f;
            Tween.Fade(_canvasGroup, 1f, Config.LoadingFadeInSeconds).SetOnComplete(HandleCovered);
        }

        protected override void OnClose()
        {
            Tween.Kill(_canvasGroup);
            _onCovered = null;
            _onRevealed = null;
        }

        private void HandleCovered()
        {
            var covered = _onCovered;
            _onCovered = null;
            covered?.Invoke();
            Tween.Delay(Config.LoadingHoldSeconds, HandleRevealed).SetLink(_canvasGroup);
        }

        private void HandleRevealed()
        {
            var revealed = _onRevealed;
            _onRevealed = null;
            revealed?.Invoke();
            Tween.Fade(_canvasGroup, 0f, Config.LoadingFadeOutSeconds).SetOnComplete(ForcedClose);
        }
    }
}

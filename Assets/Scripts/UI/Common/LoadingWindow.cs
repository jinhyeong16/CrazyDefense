using System;
using UnityEngine;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class LoadingWindow : BaseWindow
    {
        public static readonly WindowKey<LoadingWindow> Key = new WindowKey<LoadingWindow>("UI/Windows/LoadingWindow");

        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private float _fadeInSeconds = 0.38f;
        [SerializeField] private float _holdSeconds = 0.42f;
        [SerializeField] private float _fadeOutSeconds = 0.38f;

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
            Tween.Fade(_canvasGroup, 1f, _fadeInSeconds).SetOnComplete(HandleCovered);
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
            Tween.Delay(_holdSeconds, HandleRevealed).SetLink(_canvasGroup);
        }

        private void HandleRevealed()
        {
            var revealed = _onRevealed;
            _onRevealed = null;
            revealed?.Invoke();
            Tween.Fade(_canvasGroup, 0f, _fadeOutSeconds).SetOnComplete(ForcedClose);
        }
    }
}

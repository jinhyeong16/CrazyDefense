using System;
using UnityEngine;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class TitleWindow : BaseWindow
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _progressFill;
        [Header("진행 — 최소 시간과 대기 지점")]
        [SerializeField] private float _minSeconds = 3f;
        [SerializeField] private float _waitProgress = 0.92f;
        [SerializeField] private float _followRate = 6f;
        [SerializeField] private float _snapProgress = 0.985f;
        [SerializeField] private float _deltaTimeMax = 0.1f;
        [Header("걷힘 — 완료 뒤 유지·페이드")]
        [SerializeField] private float _holdSeconds = 0.42f;
        [SerializeField] private float _fadeOutSeconds = 0.38f;

        private Action _onRevealed;
        private float _elapsed;
        private float _progress;
        private bool _taskDone;

        /// <summary> 최소 시간이 지나고 CompleteTask 가 불리면 onRevealed 를 부른 뒤 걷힌다 </summary>
        public void Play(Action onRevealed)
        {
            if (IsOpen())
            {
                return;
            }

            _onRevealed = onRevealed;
            _elapsed = 0f;
            _progress = 0f;
            _taskDone = false;
            OpenInternal();
            _canvasGroup.alpha = 1f;
            Draw();
            Tween.Loop(Step).SetLink(this);
        }

        public void CompleteTask()
        {
            _taskDone = true;
        }

        protected override void OnClose()
        {
            Tween.Kill(this);
            Tween.Kill(_canvasGroup);
            _onRevealed = null;
        }

        private void Step(float elapsed)
        {
            var deltaTime = Mathf.Clamp(elapsed - _elapsed, 0f, _deltaTimeMax);
            _elapsed = elapsed;

            var timeProgress = Mathf.Min(1f, _elapsed / _minSeconds);
            var target = _taskDone ? timeProgress : Mathf.Min(timeProgress, _waitProgress);
            _progress = Mathf.Min(1f, _progress + (target - _progress) * Mathf.Min(1f, deltaTime * _followRate));
            if (target >= 1f && _progress > _snapProgress)
            {
                _progress = 1f;
            }
            Draw();

            if (_elapsed < _minSeconds || _taskDone == false || _progress < 1f)
            {
                return;
            }
            Tween.Kill(this);
            Tween.Delay(_holdSeconds, Reveal).SetLink(this);
        }

        private void Reveal()
        {
            var revealed = _onRevealed;
            _onRevealed = null;
            revealed?.Invoke();
            Tween.Fade(_canvasGroup, 0f, _fadeOutSeconds).SetOnComplete(ForcedClose);
        }

        private void Draw()
        {
            _progressFill.anchorMax = new Vector2(_progress, 1f);
        }
    }
}

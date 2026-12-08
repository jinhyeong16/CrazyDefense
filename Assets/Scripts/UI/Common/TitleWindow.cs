using System;
using TMPro;
using UnityEngine;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.UI
{
    public class TitleWindow : BaseWindow
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _progressFill;
        [SerializeField] private TextMeshProUGUI _statusText;

        private Action _onRevealed;
        private float _elapsed;
        private float _progress;
        private float _target;
        private bool _taskDone;

        /// <summary> 일이 끝나 CompleteTask 가 불리고 게이지가 차면 onRevealed 를 부른 뒤 걷힌다. 인위적인 최소 시간은 없다 </summary>
        public void Play(Action onRevealed)
        {
            if (IsOpen())
            {
                return;
            }

            _onRevealed = onRevealed;
            _elapsed = 0f;
            _progress = 0f;
            _target = 0f;
            _taskDone = false;
            OpenInternal();
            _canvasGroup.alpha = 1f;
            Draw();
            Tween.Loop(Step).SetLink(this);
        }

        /// <summary> 실제로 끝난 만큼을 알린다. 게이지는 이 값까지만 찬다 </summary>
        public void SetProgress(float progress, string status)
        {
            _target = Mathf.Max(_target, Mathf.Clamp01(progress));
            _statusText.text = status;
        }

        public void CompleteTask()
        {
            _taskDone = true;
            _target = 1f;
        }

        protected override void OnClose()
        {
            Tween.Kill(this);
            Tween.Kill(_canvasGroup);
            _onRevealed = null;
        }

        private void Step(float elapsed)
        {
            // 설정 표가 올라오기 전에는 게이지가 0 에서 기다린다
            if (DataManager.Instance.IsInitialized == false)
            {
                return;
            }
            var deltaTime = Mathf.Clamp(elapsed - _elapsed, 0f, Config.TitleDeltaTimeMax);
            _elapsed = elapsed;

            _progress = Mathf.Min(1f, _progress + (_target - _progress) * Mathf.Min(1f, deltaTime * Config.TitleFollowRate));
            if (_target >= 1f && _progress > Config.TitleSnapProgress)
            {
                _progress = 1f;
            }
            Draw();

            if (_taskDone == false || _progress < 1f)
            {
                return;
            }
            Tween.Kill(this);
            Tween.Delay(Config.TitleHoldSeconds, Reveal).SetLink(this);
        }

        private void Reveal()
        {
            var revealed = _onRevealed;
            _onRevealed = null;
            revealed?.Invoke();
            Tween.Fade(_canvasGroup, 0f, Config.TitleFadeOutSeconds).SetOnComplete(ForcedClose);
        }

        private void Draw()
        {
            _progressFill.anchorMax = new Vector2(_progress, 1f);
        }
    }
}

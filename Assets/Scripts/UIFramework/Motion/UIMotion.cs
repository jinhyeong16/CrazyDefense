using System;
using Game.Utility;
using UnityEngine;

namespace Game.UIFramework
{
    public class UIMotion : BaseComponent
    {
        [SerializeField] private RectTransform _root;

        [SerializeField] private UIMotionType _type = UIMotionType.Pop;

        [SerializeField] private PopMotionClip _pop = new PopMotionClip();

        [SerializeField] private SlideUpMotionClip _slideUp = new SlideUpMotionClip();

        [SerializeField] private FingerTapMotionClip _fingerTap = new FingerTapMotionClip();

        [SerializeField] private SlideSideMotionClip _slideSide = new SlideSideMotionClip();

        private Vector3 _baseScale = Vector3.one;

        private Vector2 _basePosition;

        private bool _captured;

        private TweenHandle _tween;

        public bool OpenDone => _tween == null || _tween.Done;

        private Action _closeDone;

        public void PlayOpen()
        {
            PlayOpen(0f);
        }

        public void PlayOpen(float direction)
        {
            var clip = Clip();
            if (clip == null || _root == null)
            {
                return;
            }

            Capture();
            _closeDone = null;
            _tween?.Kill();
            _tween = clip.PlayOpen(_root, _baseScale, _basePosition, direction)?.SetLink(this);
        }

        public void PlayClose(Action onDone)
        {
            var clip = Clip();
            if (clip == null || _root == null || gameObject.activeInHierarchy == false)
            {
                onDone?.Invoke();
                return;
            }

            Capture();
            _tween?.Kill();
            _closeDone = onDone;

            _tween = clip.PlayClose(_root, _baseScale, _basePosition);
            if (_tween == null)
            {
                FinishClose();
                return;
            }
            _tween.SetOnComplete(FinishClose).SetLink(this);
        }

        public void Restore()
        {
            _tween?.Kill();
            if (_captured == false || _root == null)
            {
                return;
            }
            _root.localScale = _baseScale;
            _root.anchoredPosition = _basePosition;
        }

        protected override void OnDestroy()
        {
            _tween?.Kill();
            base.OnDestroy();
        }

        private void OnDisable()
        {
            FinishClose();
        }

        private UIMotionClip Clip()
        {
            switch (_type)
            {
                case UIMotionType.Pop: return _pop;
                case UIMotionType.SlideUp: return _slideUp;
                case UIMotionType.FingerTap: return _fingerTap;
                case UIMotionType.SlideSide: return _slideSide;
            }
            return null;
        }

        private void FinishClose()
        {
            var done = _closeDone;
            _closeDone = null;
            done?.Invoke();
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }
            _captured = true;
            _baseScale = _root.localScale;
            _basePosition = _root.anchoredPosition;
        }
    }
}

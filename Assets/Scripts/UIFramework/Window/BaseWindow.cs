using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UIFramework
{
    public class BaseWindow
        : BaseComponent
        , IBaseWindow
    {
        private List<IWindowObserver> _observerList = new List<IWindowObserver>();

        private int _currentDepth = 0;

        [Header("Window Settings")]
        [SerializeField] protected WindowType _windowType = WindowType.Normal;

        [SerializeField] protected CloseType _closeType = CloseType.Close;

        [SerializeField] protected int _constantDepth = 0;

        [SerializeField] protected bool _hideBackground = false;

        [Header("Canvas")]
        [SerializeField] protected Canvas _canvas;

        [Header("Motion")]
        [SerializeField] protected UIMotion _motion;

        protected WindowStateType _windowState = WindowStateType.Closed;

        private GraphicRaycaster _raycaster;

        private bool _initRaycaster;

        public WindowType WindowType
        {
            get => _windowType;
            set => _windowType = value;
        }

        public bool CanvasEnable
        {
            get => _canvas.enabled;
            set => _canvas.enabled = value;
        }

        public void Close()
        {
            if (IsOpen() == false)
                return;

            if (_windowType.IsPassive())
                return;

            if (_closeType == CloseType.Handle && HandleCanClose() == false)
                return;

            BaseClose(true);
        }

        public void ForcedClose()
        {
            if (IsOpen() == false)
                return;

            BaseClose(true);
        }

        public void CloseImmediate()
        {
            if (IsOpen() == false)
                return;

            BaseClose(false);
        }

        public void HandleDimClicked()
        {
            if (IsOpen() == false)
                return;

            OnDimClicked();
        }

        public void AddObserver(IWindowObserver observer)
        {
            if (observer != null && !_observerList.Contains(observer))
            {
                _observerList.Add(observer);
            }
        }

        public void RemoveObserver(IWindowObserver observer)
        {
            _observerList.Remove(observer);
        }

        public void SetDepth(int depth)
        {
            _currentDepth = depth;
            _canvas.sortingOrder = depth;
            OnDepthChanged(depth);
        }

        public void SetConstantDepth()
        {
            SetDepth(_constantDepth);
        }

        public void BindCamera(Camera uiCamera)
        {
            if (uiCamera == null)
            {
                return;
            }
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = uiCamera;
        }

        public void SetEnable(bool enable)
        {
            gameObject.SetActive(enable);
        }

        protected void AddUpdate(IUpdate target)
        {
            WindowManagement.Instance.AddUpdate(target);
        }

        protected void RemoveUpdate(IUpdate target)
        {
            WindowManagement.Instance.RemoveUpdate(target);
        }

        protected void OpenInternal(Action onOpenBefore = null, Action onOpenAfter = null)
        {
            if (IsOpen())
                return;

            SetState(WindowStateType.Opening);

            SetEnable(true);
            onOpenBefore?.Invoke();
            OnOpening();
            SetState(WindowStateType.Opened);
            onOpenAfter?.Invoke();
            OpenMotion();
        }

        protected virtual void OnDepthChanged(int depth)
        {
        }

        protected override void OnDestroy()
        {
            _observerList.Clear();
        }

        protected virtual void OnOpening()
        {
        }

        protected virtual void BeforeClosed()
        {
        }

        protected virtual void OnClose()
        {
        }

        protected virtual bool HandleCanClose()
        {
            return true;
        }

        protected virtual void OnDimClicked()
        {
            Close();
        }

        private float _openDirection;

        public void SetOpenDirection(float direction)
        {
            _openDirection = direction;
        }

        private void OpenMotion()
        {
            var direction = _openDirection;
            _openDirection = 0f;
            if (_motion == null)
                return;
            _motion.PlayOpen(direction);
        }

        private bool TryCloseMotion()
        {
            if (_motion == null)
                return false;
            
            _motion.PlayClose(FinishMotionClose);
            return true;
        }
        
        private void SetState(WindowStateType state)
        {
            if (_windowState == state)
                return;

            _windowState = state;
            NotifyObservers();
        }

        private void InitRaycaster()
        {
            if (_initRaycaster)
            {
                return;
            }
            _initRaycaster = true;
            gameObject.TryGetComponent(out _raycaster);
        }

        private void BaseClose(bool motion)
        {
            BeforeClosed();
            SetState(WindowStateType.Closed);
            OnClose();
            StopAllCoroutines();

            if (_motion == null)
            {
                SetEnable(false);
                return;
            }

            if (motion == false)
            {
                FinishMotionClose();
                return;
            }

            TryCloseMotion();
        }

        private void FinishMotionClose()
        {
            _motion.Restore();
            SetEnable(false);
        }

        private void NotifyObservers()
        {
            for(int i = _observerList.Count - 1; i >= 0; --i)
            {
                if (_observerList[i] == null)
                {
                    _observerList.RemoveAt(i);
                    continue;
                }
                _observerList[i].OnWindowStateChanged(this, _windowState);
            }
        }

        #region IBaseWindow 구현

        public bool OpenMotionDone => _motion == null || _motion.OpenDone;

        public bool IsOpen()
        {
            return _windowState != WindowStateType.Closed;
        }

        public int GetDepth()
        {
            return _canvas.sortingOrder;
        }

        public string GetName()
        {
            return name;
        }

        public WindowType GetWindowType()
        {
            return _windowType;
        }

        public WindowStateType GetWindowState()
        {
            return _windowState;
        }

        public void SetInputBlocked(bool blocked)
        {
            InitRaycaster();
            if (_raycaster == null)
            {
                return;
            }
            _raycaster.enabled = blocked == false;
        }

        #endregion
    }
}

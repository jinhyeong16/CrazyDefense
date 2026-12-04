using System;
using System.Collections.Generic;
using Game.Utility;
using UnityEngine;

namespace Game.UIFramework
{
    public class WindowManagement
        : MonoSceneSingleton<WindowManagement>
        , IWindowObserver
    {
        private Dictionary<WindowKey, WindowWrapper> _windowKeyWindowDict = new Dictionary<WindowKey, WindowWrapper>(WindowKeyEqualityComparer.Default);

        private Transform _uiRoot;

        private Camera _uiCamera;

        private Dictionary<WindowType, DepthInfo> _windowTypeDepthInfoDict = new Dictionary<WindowType, DepthInfo>();

        private Dictionary<WindowType, List<IBaseWindow>> _windowTypeOpenedWindowDict = new Dictionary<WindowType, List<IBaseWindow>>();

        private static readonly WindowType[] BlockingTypeArray = { WindowType.Popup, WindowType.Modal, WindowType.GlobalPopup };

        private static readonly WindowType[] PassiveTypeArray = { WindowType.Passive, WindowType.Joystick };

        private List<IWindowUpdate> _updateWindowList = new List<IWindowUpdate>();

        private List<IUpdate> _updateTargetList = new List<IUpdate>();

        private List<ILateUpdate> _lateUpdateTargetList = new List<ILateUpdate>();

        public event Action OnAllPopupsClosed;

        public event Action<BaseWindow> OnWindowOpened;

        public event Action<BaseWindow> OnWindowClosed;

        public Transform UIRoot
        {
            get
            {
                InitializeUIRoot();
                return _uiRoot;
            }
        }

        public void AddUpdate(IUpdate target)
        {
            if (target == null || _updateTargetList.Contains(target))
            {
                return;
            }
            _updateTargetList.Add(target);
        }

        public void RemoveUpdate(IUpdate target)
        {
            if (target == null)
            {
                return;
            }
            _updateTargetList.Remove(target);
        }

        public void AddLateUpdate(ILateUpdate target)
        {
            if (target == null || _lateUpdateTargetList.Contains(target))
            {
                return;
            }
            _lateUpdateTargetList.Add(target);
        }

        public void RemoveLateUpdate(ILateUpdate target)
        {
            if (target == null)
            {
                return;
            }
            _lateUpdateTargetList.Remove(target);
        }

        public void Init(Transform uiRoot, Camera uiCamera)
        {
            if (uiRoot != null)
            {
                _uiRoot = uiRoot;
            }
            _uiCamera = uiCamera;
        }

        public void AddWindow<T>(WindowKey<T> key, WindowType windowType = WindowType.Normal) where T : BaseWindow
        {
            if (_windowKeyWindowDict.TryGetValue(key, out var exist))
            {
                if (exist.WindowType != windowType)
                {
                    Log.Warning($"[WindowManagement] 이미 다른 타입으로 등록된 윈도우다 — 먼저 등록한 값을 유지한다. (key: {key.Path}, 등록됨: {exist.WindowType}, 요청: {windowType})");
                }
                return;
            }

            _windowKeyWindowDict[key] = new WindowWrapper
            {
                WindowType = windowType
            };
        }

        public T GetWindow<T>(WindowKey<T> key, bool createIfNotExists = true) where T : BaseWindow
        {
            if (!_windowKeyWindowDict.TryGetValue(key, out var wrapper))
            {
                if (createIfNotExists)
                {
                    Log.Error($"[WindowManagement] 등록되지 않은 윈도우다 — 열지 않는다. Management의 AddWindows()에 RegisterWindow를 추가해라. (key: {key.Path}, type: {typeof(T).Name})");
                }
                return null;
            }

            if (wrapper.Window == null && createIfNotExists)
            {
                if (_uiRoot == null)
                {
                    InitializeUIRoot();
                }
                var window = WindowFactory.LoadWindow<T>(key, _uiRoot);
                if (window != null)
                {
                    window.WindowType = wrapper.WindowType;
                    window.BindCamera(_uiCamera);
                    window.AddObserver(this);
                    wrapper.Window = window;
                }
            }

            return wrapper?.Window as T;
        }

        public void CloseWindow<T>(WindowKey<T> key) where T : BaseWindow
        {
            var window = GetWindow(key, false);
            if (window != null && window.IsOpen())
            {
                window.Close();
            }
        }

        public void ForceCloseWindow<T>(WindowKey<T> key) where T : BaseWindow
        {
            var window = GetWindow(key, false);
            if (window != null && window.IsOpen())
            {
                window.ForcedClose();
            }
        }

        public bool IsAnyPopupOpen(IBaseWindow except = null)
        {
            for(int t = 0; t < BlockingTypeArray.Length; ++t)
            {
                var windows = GetWindowList(BlockingTypeArray[t]);
                for(int i = 0; i < windows.Count; ++i)
                {
                    var window = windows[i];
                    if (window == null || ReferenceEquals(window, except))
                    {
                        continue;
                    }
                    if (window is INonBlockingWindow)
                    {
                        continue;
                    }
                    if (window.IsOpen())
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public void DestroyAllWindows()
        {
            RestoreAllWindows();
            _windowTypeOpenedWindowDict.Clear();
            _updateWindowList.Clear();
        }

        public bool IsWindowOpen<T>(WindowKey<T> key) where T : BaseWindow
        {
            var window = GetWindow(key, false);
            return window != null && window.IsOpen();
        }

        public IReadOnlyList<IBaseWindow> GetOpenedWindows(WindowType windowType)
        {
            return GetWindowList(windowType);
        }

        protected override void Awake()
        {
            base.Awake();
            InitializeDepthInfo();
        }

        protected override void OnDestroy()
        {
            RestoreAllWindows();
            _windowKeyWindowDict.Clear();

            _windowTypeOpenedWindowDict.Clear();
            _updateWindowList.Clear();

            _windowTypeDepthInfoDict.Clear();

            base.OnDestroy();
        }

        private bool IsBlockingType(WindowType windowType)
        {
            for(int i = 0; i < BlockingTypeArray.Length; ++i)
            {
                if (BlockingTypeArray[i] == windowType)
                {
                    return true;
                }
            }
            return false;
        }

        private void RestoreAllWindows()
        {
            foreach (var pair in _windowKeyWindowDict)
            {
                var window = pair.Value.Window;
                if (window != null)
                {
                    window.CloseImmediate();
                    window.RemoveObserver(this);
                    Destroy(window.gameObject);
                }
                pair.Value.Window = null;
            }
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            for(int i = _updateWindowList.Count - 1; i >= 0; --i)
            {
                if (i >= _updateWindowList.Count)
                {
                    continue;
                }
                _updateWindowList[i]?.OnUpdate(deltaTime);
            }

            for(int i = _updateTargetList.Count - 1; i >= 0; --i)
            {
                if (i >= _updateTargetList.Count)
                {
                    continue;
                }
                _updateTargetList[i]?.OnUpdate(deltaTime);
            }
        }

        private void LateUpdate()
        {
            var deltaTime = Time.deltaTime;
            for(int i = _lateUpdateTargetList.Count - 1; i >= 0; --i)
            {
                if (i >= _lateUpdateTargetList.Count)
                {
                    continue;
                }
                _lateUpdateTargetList[i]?.OnLateUpdate(deltaTime);
            }
        }

        private void FixedUpdate()
        {
            var fixedDeltaTime = Time.fixedDeltaTime;
            for(int i = _updateWindowList.Count - 1; i >= 0; --i)
            {
                if (i >= _updateWindowList.Count)
                {
                    continue;
                }
                _updateWindowList[i]?.OnFixedUpdate(fixedDeltaTime);
            }
        }

        void IWindowObserver.OnWindowStateChanged(BaseWindow window, WindowStateType state)
        {
            if (window == null)
                return;

            switch (state)
            {
                case WindowStateType.Opening:
                    HandleOpenWindow(window);
                    break;

                case WindowStateType.Closed:
                    HandleCloseWindow(window);
                    break;
            }
        }

        private void HandleOpenWindow(BaseWindow window)
        {
            if (window == null)
                return;

            var windowType = window.GetWindowType();
            var windowList = GetWindowList(windowType);

            windowList.Remove(window);
            windowList.Add(window);

            ReorderDepth(windowType);

            if (window is IWindowUpdate updatable && !_updateWindowList.Contains(updatable))
            {
                _updateWindowList.Add(updatable);
            }

            ApplyPassiveInputBlock();
            OnWindowOpened?.Invoke(window);
        }

        private void HandleCloseWindow(BaseWindow window)
        {
            if (window == null)
                return;

            var windowType = window.GetWindowType();
            var windowList = GetWindowList(windowType);
            windowList.Remove(window);

            ReorderDepth(windowType);

            if (window is IWindowUpdate updatable)
            {
                _updateWindowList.Remove(updatable);
            }

            ApplyPassiveInputBlock();
            OnWindowClosed?.Invoke(window);

            if (IsBlockingType(windowType) == false)
            {
                return;
            }
            if (IsAnyPopupOpen())
            {
                return;
            }
            OnAllPopupsClosed?.Invoke();
        }

        private void ApplyPassiveInputBlock()
        {
            var blocked = IsAnyPopupOpen();
            for(int t = 0; t < PassiveTypeArray.Length; ++t)
            {
                var windows = GetWindowList(PassiveTypeArray[t]);
                for(int i = 0; i < windows.Count; ++i)
                {
                    if (windows[i] == null)
                    {
                        continue;
                    }
                    windows[i].SetInputBlocked(blocked);
                }
            }
        }

        private void InitializeDepthInfo()
        {
            _windowTypeDepthInfoDict[WindowType.Joystick] = new DepthInfo() { MinDepth = 10, DepthInterval = 10 };
            _windowTypeDepthInfoDict[WindowType.Normal] = new DepthInfo { MinDepth = 100, DepthInterval = 10 };
            _windowTypeDepthInfoDict[WindowType.Passive] = new DepthInfo { MinDepth = 200, DepthInterval = 10 };
            _windowTypeDepthInfoDict[WindowType.Popup] = new DepthInfo { MinDepth = 300, DepthInterval = 10 };
            _windowTypeDepthInfoDict[WindowType.Modal] = new DepthInfo { MinDepth = 400, DepthInterval = 10 };
            _windowTypeDepthInfoDict[WindowType.Toast] = new DepthInfo { MinDepth = 500, DepthInterval = 10 };
            _windowTypeDepthInfoDict[WindowType.GlobalPopup] = new DepthInfo { MinDepth = 600, DepthInterval = 10 };
        }

        private List<IBaseWindow> GetWindowList(WindowType windowType)
        {
            if (_windowTypeOpenedWindowDict.TryGetValue(windowType, out var windowList) == false)
            {
                windowList = new List<IBaseWindow>();
                _windowTypeOpenedWindowDict[windowType] = windowList;
            }
            return windowList;
        }

        private void ReorderDepth(WindowType windowType)
        {
            var windowList = GetWindowList(windowType);
            var depthInfo = GetDepthInfo(windowType);

            var depth = depthInfo != null ? depthInfo.MinDepth : 0;
            for(int i = 0; i < windowList.Count; ++i)
            {
                var window = windowList[i] as BaseWindow;
                if (window == null)
                {
                    continue;
                }

                if (depthInfo == null)
                {
                    window.SetConstantDepth();
                    continue;
                }

                window.SetDepth(depth);
                depth += depthInfo.DepthInterval;
            }
        }

        private DepthInfo GetDepthInfo(WindowType windowType)
        {
            _windowTypeDepthInfoDict.TryGetValue(windowType, out var depthInfo);
            return depthInfo;
        }

        private void InitializeUIRoot()
        {
            if (_uiRoot == null)
            {
                var rootGo = GameObject.Find("UI_Root");
                if (rootGo == null)
                {
                    rootGo = GameObject.Find("UIRoot");
                }
                if (rootGo == null)
                {
                    rootGo = new GameObject("UIRoot");
                }
                _uiRoot = rootGo.transform;
            }
        }

        private class DepthInfo
        {
            public int MinDepth { get; set; }
            public int DepthInterval { get; set; }
        }
    }
}

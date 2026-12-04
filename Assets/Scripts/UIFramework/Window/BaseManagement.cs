using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Utility;

namespace Game.UIFramework
{
    public abstract class BaseManagement : MonoBehaviour
    {
        private static readonly Dictionary<Type, BaseManagement> _typeInstanceDict = new Dictionary<Type, BaseManagement>(16);

        protected IWindowRegistry _windowRegistry;
        protected IWindowController _windowController;
        protected WindowManagement _windowManagement;
        
        protected abstract void AddWindows();

        public bool IsInitialized { get; private set; }

        public static T Get<T>() where T : BaseManagement
        {
            if (_typeInstanceDict.TryGetValue(typeof(T), out var management) && management != null)
            {
                return (T)management;
            }

            var found = FindAnyObjectByType<T>();
            if (found != null)
            {
                _typeInstanceDict[typeof(T)] = found;
            }
            return found;
        }

        public static void DisposeAll()
        {
            var list = new List<BaseManagement>(_typeInstanceDict.Values);
            for(int i = list.Count - 1; i >= 0; --i)
            {
                if (list[i] != null)
                {
                    list[i].Dispose();
                }
            }
            _typeInstanceDict.Clear();
        }

        public void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            _typeInstanceDict[GetType()] = this;
            InitializeWindowManagement();
            InitializeComponents();
            AddWindows();
            OnInitialize();
            RegisterUpdates();

            IsInitialized = true;
        }

        public void Dispose()
        {
            if (IsInitialized == false)
            {
                return;
            }

            UnregisterUpdates();
            OnDispose();

            if (_typeInstanceDict.TryGetValue(GetType(), out var registered) && ReferenceEquals(registered, this))
            {
                _typeInstanceDict.Remove(GetType());
            }

            IsInitialized = false;
        }

        protected virtual void OnInitialize()
        {
        }

        protected virtual void OnDispose()
        {
        }

        protected virtual void OnDestroy()
        {
            Dispose();
        }

        protected virtual void InitializeWindowManagement()
        {
            _windowManagement = WindowManagement.Instance;
            if (_windowManagement == null)
            {
                Log.Error($"[{GetType().Name}] WindowManagement.Instance is null!");
                return;
            }

            _windowRegistry = new WindowRegistry(_windowManagement);
            _windowController = new WindowController(_windowManagement);
        }

        protected virtual void InitializeComponents()
        {
        }

        private void RegisterUpdates()
        {
            if (WindowManagement.IsValidInstance == false)
            {
                return;
            }
            if (this is IUpdate updatable)
            {
                WindowManagement.Instance.AddUpdate(updatable);
            }
            if (this is ILateUpdate lateUpdatable)
            {
                WindowManagement.Instance.AddLateUpdate(lateUpdatable);
            }
        }

        private void UnregisterUpdates()
        {
            if (WindowManagement.IsValidInstance == false)
            {
                return;
            }
            if (this is IUpdate updatable)
            {
                WindowManagement.Instance.RemoveUpdate(updatable);
            }
            if (this is ILateUpdate lateUpdatable)
            {
                WindowManagement.Instance.RemoveLateUpdate(lateUpdatable);
            }
        }

        protected void RegisterWindow<T>(WindowKey<T> key, WindowType windowType = WindowType.Normal) where T : BaseWindow
        {
            _windowRegistry?.AddWindow(key, windowType);
        }

        protected void CloseWindow<T>(WindowKey<T> key) where T : BaseWindow
        {
            _windowController?.CloseWindow(key);
        }

        protected void ForceCloseWindow<T>(WindowKey<T> key) where T : BaseWindow
        {
            _windowController?.ForceCloseWindow(key);
        }

        protected T GetWindow<T>(WindowKey<T> key, bool createIfNotExists = true) where T : BaseWindow
        {
            return _windowController?.GetWindow(key, createIfNotExists);
        }

        protected bool IsWindowOpen<T>(WindowKey<T> key) where T : BaseWindow
        {
            return _windowController != null && _windowController.IsWindowOpen(key);
        }

        protected bool IsAnyPopupOpen(IBaseWindow except = null)
        {
            return _windowController != null && _windowController.IsAnyPopupOpen(except);
        }
    }
}

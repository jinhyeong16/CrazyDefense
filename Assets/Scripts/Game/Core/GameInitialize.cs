using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Game.DataLoader;
using Game.UI;
using Game.UIFramework;

namespace Game.Core
{
    public class GameInitialize : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] protected Camera _uiCamera;
        [Header("Root")]
        [SerializeField] protected Transform _uiRoot;
        [SerializeField] protected Transform _objectRoot;
        [SerializeField] protected Transform _managerRoot;
        [SerializeField] protected Transform _managementRoot;
        [Header("Title")]
        [SerializeField] protected TitleWindow _titleWindow;
        [Header("Frame")]
        [SerializeField] protected int _targetFrameRate = 60;

        private CancellationTokenSource _cts;

        private async void Awake()
        {
            try
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = _targetFrameRate;
                _cts = new CancellationTokenSource();
                await InitAsync(_cts.Token);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private async Task InitAsync(CancellationToken cancellationToken)
        {
            WindowManagement.Instance.Init(_uiRoot, _uiCamera);

            _titleWindow.BindCamera(_uiCamera);
            _titleWindow.SetConstantDepth();
            _titleWindow.Play(HandleTitleRevealed);

            _titleWindow.SetProgress(0.05f, "데이터 읽는 중...");
            await DataManager.Instance.InitializeAsync(cancellationToken);
            _titleWindow.SetProgress(0.5f, "그림 읽는 중...");
            await SpriteLoader.Instance.LoadAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            _titleWindow.SetProgress(0.8f, "화면 준비 중...");
            await Task.Yield();
            var gameManager = GameManager.Instance;
            gameManager.transform.SetParent(_managerRoot);
            gameManager.Bootstrap();

            AddManagement<LobbyManagement>();
            AddManagement<BattleManagement>().BindObjectRoot(_objectRoot);
            BaseManagement.Get<LobbyManagement>().Prepare();
            _titleWindow.CompleteTask();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            new GameObject("CheatWindow").AddComponent<CheatWindow>();
#endif
        }

        protected virtual void HandleTitleRevealed()
        {
            BaseManagement.Get<LobbyManagement>().EnterLobby();
        }

        private T AddManagement<T>() where T : BaseManagement
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(_managementRoot);

            var management = go.AddComponent<T>();
            management.Initialize();
            return management;
        }
    }
}

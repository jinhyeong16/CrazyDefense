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

            await DataManager.Instance.InitializeAsync(cancellationToken);
            await SpriteLoader.Instance.LoadAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var gameManager = GameManager.Instance;
            gameManager.transform.SetParent(_managerRoot);
            gameManager.Bootstrap();

            AddManagement<LobbyManagement>();
            AddManagement<BattleManagement>().BindObjectRoot(_objectRoot);
            _titleWindow.CompleteTask();
        }

        private void HandleTitleRevealed()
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

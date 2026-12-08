using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public class LobbyManagement : BaseManagement
    {
        private LobbyWindow _window;
        private int _startStageId;

        // 타이틀이 차는 동안 로비 창을 미리 만들어 둬서 걷히는 순간에 멈칫하지 않게 한다
        public void Prepare()
        {
            if (_window != null)
            {
                return;
            }
            _window = GetWindow(LobbyWindow.Key);
            _window.StartClicked += HandleStartClicked;
            _window.HeroClicked += HandleHeroClicked;
            _window.ResetClicked += HandleResetClicked;
        }

        public void EnterLobby()
        {
            Prepare();
            _window.Open();
        }

        protected override void AddWindows()
        {
            RegisterWindow(LobbyWindow.Key, WindowType.Normal);
            RegisterWindow(HeroInfoPopup.Key, WindowType.Popup);
            RegisterWindow(MessagePopup.Key, WindowType.Popup);
            RegisterWindow(LoadingWindow.Key, WindowType.GlobalPopup);
        }

        private void HandleStartClicked(int stageId)
        {
            _startStageId = stageId;
            GetWindow(LoadingWindow.Key).Play(HandleStartCovered, Get<BattleManagement>().PlayIntro);
        }

        private void HandleStartCovered()
        {
            _window.Close();
            Get<BattleManagement>().EnterBattle(_startStageId);
        }

        private void HandleHeroClicked(HeroData hero)
        {
            if (hero == null)
            {
                GetWindow(HeroInfoPopup.Key).OpenGreatHero();
                return;
            }
            GetWindow(HeroInfoPopup.Key).Open(hero);
        }

        private void HandleResetClicked()
        {
            GetWindow(MessagePopup.Key).Open(Localization.GetString(LocalKey.Lobby_ResetTitle), Localization.GetString(LocalKey.Lobby_ResetDescription),
                Localization.GetString(LocalKey.Lobby_ResetConfirm), HandleResetConfirmed, Localization.GetString(LocalKey.Common_Cancel), null);
        }

        private void HandleResetConfirmed()
        {
            GameManager.Instance.SaveMgr.Reset();
            _window.Close();
            _window.Open();
        }
    }
}

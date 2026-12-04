using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public class LobbyManagement : BaseManagement
    {
        private LobbyWindow _window;

        public void EnterLobby()
        {
            if (_window == null)
            {
                _window = GetWindow(LobbyWindow.Key);
                _window.StartClicked += HandleStartClicked;
                _window.HeroClicked += HandleHeroClicked;
                _window.ResetClicked += HandleResetClicked;
            }
            _window.Open();
        }

        protected override void AddWindows()
        {
            RegisterWindow(LobbyWindow.Key, WindowType.Normal);
            RegisterWindow(HeroInfoPopup.Key, WindowType.Popup);
            RegisterWindow(MessagePopup.Key, WindowType.Popup);
        }

        private void HandleStartClicked(int stageId)
        {
            _window.Close();
            Get<BattleManagement>().EnterBattle(stageId);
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
                false, Localization.GetString(LocalKey.Lobby_ResetConfirm), HandleResetConfirmed, Localization.GetString(LocalKey.Common_Cancel), null);
        }

        private void HandleResetConfirmed()
        {
            GameManager.Instance.SaveMgr.Reset();
            _window.Close();
            _window.Open();
        }
    }
}

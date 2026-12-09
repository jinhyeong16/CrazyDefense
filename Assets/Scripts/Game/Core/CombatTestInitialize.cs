using UnityEngine;
using Game.UI;
using Game.UIFramework;

namespace Game.Core
{
    public class CombatTestInitialize : GameInitialize
    {
        private const int TestStageId = 1;

        protected override void HandleTitleRevealed()
        {
            var battle = BaseManagement.Get<BattleManagement>();
            battle.EnterBattle(TestStageId);
            GameManager.Instance.BattleMgr.EnterTestMode();
            battle.PlayIntro();
            new GameObject("CombatTestTool").AddComponent<CombatTestTool>();
        }
    }
}

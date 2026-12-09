using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.DataLoader;

namespace Game.UI
{
    public class CombatTestTool : MonoBehaviour
    {
        private static readonly string[] DirectionNameArray = { "위", "오른쪽", "아래", "왼쪽" };
        private static readonly float[] TimeScaleArray = { 0.1f, 0.25f, 0.5f, 1f };
        private const int EnemyColumnCount = 3;

        private List<EnemyData> _enemyList = new List<EnemyData>(32);
        private int _enemyIndex;
        private CheatWindow _window;
        private float _edgeRate = 0.15f;

        private void Start()
        {
            var stageId = GameManager.Instance.BattleMgr.Stage.Id;
            var all = GameRoot.Instance.EnemyDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (all[i].StageId == stageId)
                {
                    _enemyList.Add(all[i]);
                }
            }
            _window = FindFirstObjectByType<CheatWindow>();
            _window.AddTab("적 소환", Draw);
        }

        private void OnDestroy()
        {
            _window.RemoveTab(Draw);
            Time.timeScale = 1f;
        }

        private void Draw()
        {
            var battle = GameManager.Instance.BattleMgr;
            if (battle == null || battle.IsFighting == false || _enemyList.Count == 0)
            {
                GUILayout.Label("전투 중이 아니다");
                return;
            }

            GUILayout.Label("적 소환 (방향)");
            GUILayout.BeginHorizontal();
            for(int i = 0; i < DirectionNameArray.Length; ++i)
            {
                if (GUILayout.Button(DirectionNameArray[i], GUILayout.Height(CheatWindow.Height)))
                {
                    battle.CheatSpawnDummy(_enemyList[_enemyIndex], i, _edgeRate);
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Label($"가장자리에서 {_edgeRate:0.00}");
            _edgeRate = GUILayout.HorizontalSlider(_edgeRate, 0.02f, 0.4f, GUILayout.Height(CheatWindow.Height * 0.6f));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("적 제거", GUILayout.Height(CheatWindow.Height)))
            {
                battle.CheatClearEnemies();
            }
            if (GUILayout.Button("아군 제거", GUILayout.Height(CheatWindow.Height)))
            {
                battle.CheatClearAllies();
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("배속");
            GUILayout.BeginHorizontal();
            for(int i = 0; i < TimeScaleArray.Length; ++i)
            {
                if (GUILayout.Button(TimeScaleArray[i].ToString("0.##"), GUILayout.Height(CheatWindow.Height)))
                {
                    Time.timeScale = TimeScaleArray[i];
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("적 종류");
            for(int i = 0; i < _enemyList.Count; i += EnemyColumnCount)
            {
                GUILayout.BeginHorizontal();
                for(int j = i; j < i + EnemyColumnCount && j < _enemyList.Count; ++j)
                {
                    var text = (j == _enemyIndex ? "> " : "") + _enemyList[j].Name;
                    if (GUILayout.Button(text, GUILayout.Height(CheatWindow.Height)))
                    {
                        _enemyIndex = j;
                    }
                }
                GUILayout.EndHorizontal();
            }
        }
    }
}

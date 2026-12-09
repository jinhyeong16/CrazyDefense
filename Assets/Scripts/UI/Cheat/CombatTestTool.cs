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
        private const float ReferenceHeight = 900f;

        private List<EnemyData> _enemyList = new List<EnemyData>(32);
        private int _enemyIndex;
        private Vector2 _scroll;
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
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void OnGUI()
        {
            var battle = GameManager.Instance.BattleMgr;
            if (battle == null || battle.IsFighting == false || _enemyList.Count == 0)
            {
                return;
            }

            var scale = Mathf.Max(1f, Screen.height / ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var height = Screen.height / scale;
            var area = new Rect(4f, height * 0.58f, 200f, height * 0.2f);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(area);
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("적 소환 (방향)");
            GUILayout.BeginHorizontal();
            for(int i = 0; i < DirectionNameArray.Length; ++i)
            {
                if (GUILayout.Button(DirectionNameArray[i], GUILayout.Height(30f)))
                {
                    battle.CheatSpawnDummy(_enemyList[_enemyIndex], i, _edgeRate);
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Label($"가장자리에서 {_edgeRate:0.00}");
            _edgeRate = GUILayout.HorizontalSlider(_edgeRate, 0.02f, 0.4f);
            if (GUILayout.Button("적 제거", GUILayout.Height(30f)))
            {
                battle.CheatClearEnemies();
            }
            if (GUILayout.Button("아군 제거", GUILayout.Height(30f)))
            {
                battle.CheatClearAllies();
            }

            GUILayout.Label("배속");
            GUILayout.BeginHorizontal();
            for(int i = 0; i < TimeScaleArray.Length; ++i)
            {
                if (GUILayout.Button(TimeScaleArray[i].ToString("0.##"), GUILayout.Height(30f)))
                {
                    Time.timeScale = TimeScaleArray[i];
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("적 종류");
            for(int i = 0; i < _enemyList.Count; ++i)
            {
                var text = (i == _enemyIndex ? "> " : "") + _enemyList[i].Name;
                if (GUILayout.Button(text, GUILayout.Height(26f)))
                {
                    _enemyIndex = i;
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}

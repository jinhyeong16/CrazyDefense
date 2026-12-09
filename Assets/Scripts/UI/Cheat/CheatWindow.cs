using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.DataLoader;

namespace Game.UI
{
    public class CheatWindow : MonoBehaviour
    {
        private static readonly string[] CategoryNameArray = { "전투" };
        private const int HeroColumnCount = 3;
        private const float ReferenceHeight = 900f;

        private bool _isOpen;
        private int _category;
        private Vector2 _scroll;

        private void OnGUI()
        {
            var scale = Mathf.Max(1f, Screen.height / ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = Screen.width / scale;
            var height = Screen.height / scale;

            if (GUI.Button(new Rect(width - 70f, 4f, 66f, 30f), _isOpen ? "닫기" : "CHEAT"))
            {
                _isOpen = !_isOpen;
            }
            if (_isOpen == false)
            {
                return;
            }

            var area = new Rect(width - 320f, 38f, 316f, height - 44f);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(area);
            _category = GUILayout.Toolbar(_category, CategoryNameArray);
            _scroll = GUILayout.BeginScrollView(_scroll);
            if (_category == 0)
            {
                DrawBattle();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawBattle()
        {
            var battle = GameManager.Instance.BattleMgr;
            if (battle == null || battle.IsFighting == false)
            {
                GUILayout.Label("전투 중이 아니다");
                return;
            }

            var heroContainer = GameRoot.Instance.HeroDataContainer;
            var gradeValues = (GradeType[])Enum.GetValues(typeof(GradeType));
            for(int i = 0; i < gradeValues.Length; ++i)
            {
                var list = heroContainer.GetGradeList(gradeValues[i]);
                if (list == null || list.Count == 0)
                {
                    continue;
                }
                GUILayout.Label($"[{GetGradeName(gradeValues[i])}]");
                DrawHeroGrid(battle, list);
            }
        }

        private static void DrawHeroGrid(Game.Battle.BattleManager battle, IReadOnlyList<HeroData> list)
        {
            for(int i = 0; i < list.Count; i += HeroColumnCount)
            {
                GUILayout.BeginHorizontal();
                for(int j = i; j < i + HeroColumnCount && j < list.Count; ++j)
                {
                    if (GUILayout.Button(list[j].Name, GUILayout.Height(30f)))
                    {
                        battle.CheatGiveHero(list[j]);
                    }
                }
                GUILayout.EndHorizontal();
            }
        }

        private static string GetGradeName(GradeType type)
        {
            var list = GameRoot.Instance.GradeDataContainer.AllValueList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].GradeType == type)
                {
                    return list[i].Name;
                }
            }
            return type == GradeType.Mythic ? "신화" : type.ToString();
        }
    }
}

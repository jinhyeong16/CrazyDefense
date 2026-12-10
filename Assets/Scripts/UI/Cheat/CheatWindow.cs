using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public class CheatWindow : MonoBehaviour
    {
        private const string CheatTabName = "치트";
        private const int HeroColumnCount = 4;
        private const float ReferenceHeight = 900f;
        private const float ButtonHeight = 44f;
        private const float TabHeight = 48f;
        private const int FontSize = 18;

        private bool _isOpen;
        private float _deleteArmedUntil;
        private int _category;
        private Vector2 _scroll;
        private List<string> _tabNameList = new List<string> { CheatTabName };
        private List<Action> _tabDrawList = new List<Action> { null };

        public static float Height => ButtonHeight;

        public void AddTab(string name, Action draw)
        {
            _tabNameList.Add(name);
            _tabDrawList.Add(draw);
        }

        public void RemoveTab(Action draw)
        {
            var index = _tabDrawList.IndexOf(draw);
            if (index < 0)
            {
                return;
            }
            _tabNameList.RemoveAt(index);
            _tabDrawList.RemoveAt(index);
            _category = Mathf.Min(_category, _tabNameList.Count - 1);
        }

        public void Toggle()
        {
            _isOpen = !_isOpen;
        }

        private void OnGUI()
        {
            var scale = Mathf.Max(1f, Screen.height / ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.skin.button.fontSize = FontSize;
            GUI.skin.label.fontSize = FontSize;
            var width = Screen.width / scale;
            var height = Screen.height / scale;

            if (GUI.Button(new Rect(width - 90f, 4f, 86f, ButtonHeight), _isOpen ? "닫기" : "CHEAT"))
            {
                _isOpen = !_isOpen;
            }
            if (_isOpen == false)
            {
                return;
            }

            var area = new Rect(8f, ButtonHeight + 8f, width - 16f, height - ButtonHeight - 16f);
            var color = GUI.color;
            GUI.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = color;
            GUILayout.BeginArea(area);
            _category = GUILayout.Toolbar(_category, _tabNameList.ToArray(), GUILayout.Height(TabHeight));
            _scroll = GUILayout.BeginScrollView(_scroll);
            if (_category == 0)
            {
                DrawBattle();
                DrawAccount();
            }
            else
            {
                _tabDrawList[_category]();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static void Section(string label)
        {
            GUILayout.Space(12f);
            GUILayout.Label($"== {label} ==");
        }

        private void DrawAccount()
        {
            Section("계정");
            var armed = Time.unscaledTime < _deleteArmedUntil;
            var previous = GUI.backgroundColor;
            GUI.backgroundColor = armed ? new Color(1f, 0.35f, 0.35f) : Color.white;
            if (GUILayout.Button(armed ? "한 번 더 누르면 계정 삭제 (되돌릴 수 없음)" : "계정 삭제", GUILayout.Height(ButtonHeight)))
            {
                if (armed)
                {
                    _deleteArmedUntil = 0f;
                    DeleteAccount();
                }
                else
                {
                    _deleteArmedUntil = Time.unscaledTime + GameRoot.Instance.GameConfigDataContainer.Data.CheatArmSeconds;
                }
            }
            GUI.backgroundColor = previous;
        }

        private void DeleteAccount()
        {
            var game = GameManager.Instance;
            game.SaveMgr.DeleteAccount();
            _isOpen = false;
            if (game.BattleMgr.IsFighting)
            {
                BaseManagement.Get<BattleManagement>().LeaveBattle();
                return;
            }
            BaseManagement.Get<LobbyManagement>().Reopen();
        }

        private void DrawBattle()
        {
            Section("전투");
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
                    if (GUILayout.Button(list[j].Name, GUILayout.Height(ButtonHeight)))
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
            return type == GradeType.Mythic ? "조합" : type.ToString();
        }
    }
}

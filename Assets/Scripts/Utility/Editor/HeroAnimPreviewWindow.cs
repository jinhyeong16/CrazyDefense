using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Utility
{
    // UnitVisual 이 쓰는 모든 병사(대영웅, 영웅, 적)의 idle, run, attack 시트를 나란히 돌려 보고 프레임 시간을 맞춘다
    public class HeroAnimPreviewWindow : EditorWindow
    {
        private const string ArtRoot = "Assets/_Art/Game";
        private const string DataRoot = "Assets/GameData";
        private const string ConfigFile = "GameConfigData.json";
        private const float PreviewSize = 200f;
        private const float ListWidth = 190f;
        private static readonly string[] ClipNames = { "idle", "run", "attack" };
        private static readonly string[] CategoryNames = { "대영웅", "영웅", "적" };
        private static readonly string[] CategoryFiles = { "GreatHeroData.json", "HeroData.json", "EnemyData.json" };

        private struct Entry
        {
            public string Name;
            public string IconName;
        }

        private readonly List<Entry>[] _entryArray = new List<Entry>[3];
        private readonly Sprite[][] _clipArray = new Sprite[3][];
        private int _category;
        private int _entryIndex = -1;
        private Vector2 _listScroll;
        private double _lastTime;
        private float _elapsed;
        private readonly float[] _frameSecondsArray = { 0.25f, 0.12f, 0.1f };

        [MenuItem("Tools/Hero Animation Preview")]
        private static void Open()
        {
            GetWindow<HeroAnimPreviewWindow>("Hero Animation Preview");
        }

        private void OnEnable()
        {
            _lastTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += HandleUpdate;
            Reload();
        }

        private void OnDisable()
        {
            EditorApplication.update -= HandleUpdate;
        }

        private void HandleUpdate()
        {
            var now = EditorApplication.timeSinceStartup;
            _elapsed += (float)(now - _lastTime);
            _lastTime = now;
            Repaint();
        }

        private void Reload()
        {
            for(int i = 0; i < CategoryFiles.Length; ++i)
            {
                _entryArray[i] = ReadEntries(Path.Combine(DataRoot, CategoryFiles[i]));
            }
            LoadFrameSeconds();
            SelectEntry(Mathf.Min(_entryIndex, _entryArray[_category].Count - 1));
        }

        // IconPath 의 파일 이름이 시트 이름이 된다. 런타임 UnitSpriteAnim 과 같은 규칙이다
        private static List<Entry> ReadEntries(string path)
        {
            if (File.Exists(path) == false)
            {
                return new List<Entry>();
            }
            return JArray.Parse(File.ReadAllText(path))
                .Where(row => string.IsNullOrEmpty((string)row["IconPath"]) == false)
                .Select(row => new Entry { Name = (string)row["Name"], IconName = Path.GetFileName((string)row["IconPath"]) })
                .ToList();
        }

        private void SelectEntry(int index)
        {
            _entryIndex = index;
            _elapsed = 0f;
            var iconName = index < 0 ? null : _entryArray[_category][index].IconName;
            for(int i = 0; i < ClipNames.Length; ++i)
            {
                _clipArray[i] = iconName == null ? new Sprite[0] : LoadFrames(iconName + "_" + ClipNames[i]);
            }
            // 시트가 없는 병사는 한 장짜리 그림을 idle 로 보인다
            if (iconName != null && _clipArray.All(c => c.Length == 0))
            {
                _clipArray[0] = LoadFrames(iconName);
            }
        }

        // 이름_0, 이름_1 ... 순으로 모은다. 한 장짜리 png 는 이름 그대로 한 장
        private static Sprite[] LoadFrames(string clipName)
        {
            var path = AssetDatabase.FindAssets(clipName + " t:Texture2D", new[] { ArtRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == clipName);
            if (path == null)
            {
                return new Sprite[0];
            }
            var all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            var list = new List<Sprite>();
            while (all.TryGetValue(clipName + "_" + list.Count, out var sprite))
            {
                list.Add(sprite);
            }
            if (list.Count == 0 && all.TryGetValue(clipName, out var single))
            {
                list.Add(single);
            }
            return list.ToArray();
        }

        private void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            DrawList();
            EditorGUILayout.BeginVertical();
            DrawToolbar();
            DrawFrameSettings();
            DrawClips();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(ListWidth));
            var category = GUILayout.Toolbar(_category, CategoryNames);
            if (category != _category)
            {
                _category = category;
                _listScroll = Vector2.zero;
                SelectEntry(_entryArray[_category].Count > 0 ? 0 : -1);
            }
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
            var list = _entryArray[_category];
            for(int i = 0; i < list.Count; ++i)
            {
                var isOn = GUILayout.Toggle(i == _entryIndex, $"{list[i].Name}  ({list[i].IconName})", EditorStyles.miniButton);
                if (isOn && i != _entryIndex)
                {
                    SelectEntry(i);
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal();
            var list = _entryArray[_category];
            EditorGUILayout.LabelField(_entryIndex >= 0 && _entryIndex < list.Count ? list[_entryIndex].IconName : "-", EditorStyles.boldLabel);
            if (GUILayout.Button("Reload", GUILayout.Width(70)))
            {
                Reload();
            }
            EditorGUILayout.EndHorizontal();
        }

        // 프레임 시간은 DB(엑셀 GameConfigData)가 든다. 여기서는 읽기만 하고, 고치려면 엑셀을 고친 뒤 내보낸다
        private void DrawFrameSettings()
        {
            EditorGUILayout.LabelField($"프레임 시간(GameConfigData)  idle {_frameSecondsArray[0]}초, run {_frameSecondsArray[1]}초, attack {_frameSecondsArray[2]}초");
        }

        private void LoadFrameSeconds()
        {
            var row = JArray.Parse(File.ReadAllText(Path.Combine(DataRoot, ConfigFile)))[0];
            _frameSecondsArray[0] = (float)row["UnitVisualIdleFrameSeconds"];
            _frameSecondsArray[1] = (float)row["UnitVisualRunFrameSeconds"];
            _frameSecondsArray[2] = (float)row["UnitVisualAttackFrameSeconds"];
        }

        private void DrawClips()
        {
            if (_entryIndex < 0)
            {
                return;
            }
            EditorGUILayout.BeginHorizontal();
            for(int i = 0; i < ClipNames.Length; ++i)
            {
                DrawClip(i);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawClip(int index)
        {
            var frames = _clipArray[index];
            var seconds = FrameSeconds(index);
            EditorGUILayout.BeginVertical(GUILayout.Width(PreviewSize));
            EditorGUILayout.LabelField($"{ClipNames[index]}  ({frames.Length}장, {seconds}초)", EditorStyles.boldLabel);
            var rect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize);
            EditorGUI.DrawRect(rect, new Color(0.2f, 0.2f, 0.2f));
            if (frames.Length == 0)
            {
                // 런타임은 run 이나 attack 이 없으면 idle 로 대신 쓴다
                EditorGUILayout.HelpBox("프레임 없음 — 게임에서는 idle 로 대신 나옴", MessageType.Warning);
            }
            else
            {
                DrawSprite(rect, frames[(int)(_elapsed / Mathf.Max(0.01f, seconds)) % frames.Length]);
            }
            EditorGUILayout.EndVertical();
        }

        private float FrameSeconds(int index)
        {
            return _frameSecondsArray[index];
        }

        // 프레임마다 잘린 크기가 달라서 칸 전체로 늘리면 찌그러진다. 가로세로 같은 배율로 칸 가운데에 그린다
        private static void DrawSprite(Rect rect, Sprite sprite)
        {
            var texture = sprite.texture;
            var uv = sprite.textureRect;
            var isSheetCell = sprite.name.Length > 2 && char.IsDigit(sprite.name[sprite.name.Length - 1]);
            var scale = isSheetCell ? PreviewSize / UnitSpriteAnim.CellPixels : PreviewSize / Mathf.Max(uv.width, uv.height);
            var size = new Vector2(uv.width, uv.height) * scale;
            var target = new Rect(rect.center - size * 0.5f, size);
            GUI.DrawTextureWithTexCoords(target, texture, new Rect(uv.x / texture.width, uv.y / texture.height, uv.width / texture.width, uv.height / texture.height));
        }
    }
}

using UnityEditor;

namespace Game.DataLoader
{
    public class GameEnumAutoGenerator : AssetPostprocessor
    {
        private const string EnumJsonName = "_Enum.json";

        private void OnPostprocessAllAssets(string[] imported, string[] deleted,
            string[] moved, string[] movedFrom)
        {
            if (Contains(imported) == false && Contains(moved) == false)
            {
                return;
            }

            var path = GameEnumGenerator.Generate(
                GameEnumGenerator.DefaultPatterns, out var enumCount, out var memberCount);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            if (GameEnumGenerator.Changed == false)
            {
                return;
            }

            UnityEngine.Debug.Log(
                $"[GameEnum] {EnumJsonName} 변경 감지 → 자동 생성: enum {enumCount}종 · 멤버 {memberCount}개");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        private bool Contains(string[] paths)
        {
            if (paths == null)
            {
                return false;
            }
            for(int i = 0; i < paths.Length; ++i)
            {
                if (paths[i] != null && paths[i].EndsWith(EnumJsonName, global::System.StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }
}

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Encoding = System.Text.Encoding;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace Game.DataLoader
{
    public static class DataCodegenMenu
    {
        private const string BatRelativePath = "../_DataExporter/내부/코드생성.bat";

        [MenuItem("Tools/GameData/Generate Code %g")]
        private static void GenerateCode()
        {
            var batPath = Path.GetFullPath(Path.Combine(Application.dataPath, BatRelativePath));
            if (File.Exists(batPath) == false)
            {
                Debug.LogError($"[DataCodegen] 내부/코드생성.bat 을 찾을 수 없다: {batPath}");
                return;
            }

            var info = new ProcessStartInfo
            {
                FileName = batPath,
                WorkingDirectory = Path.GetDirectoryName(batPath),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            string output;
            string error;
            int exitCode;

            try
            {
                EditorUtility.DisplayProgressBar("DataLoader Codegen", "엑셀을 읽어 C# 을 생성한다", 0.5f);
                using (var process = Process.Start(info))
                {
                    output = process.StandardOutput.ReadToEnd();
                    error = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    exitCode = process.ExitCode;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[DataCodegen] 실행 실패: {e.GetType().Name} {e.Message}");
                return;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (string.IsNullOrEmpty(error) == false)
            {
                Debug.LogWarning($"[DataCodegen]\n{error}");
            }

            if (exitCode != 0)
            {
                var reason = Array.Find(output.Split('\n'), line => line.Contains("[STOP]") || line.Contains("[ERROR]"));
                Debug.LogError($"[DataCodegen] 실패 (exit {exitCode}) {reason?.Trim()}\n{output}");
                return;
            }

            Debug.Log($"[DataCodegen] 완료\n{output}");
            GenerateGameEnum();
            AssetDatabase.Refresh();
        }

        private static void GenerateGameEnum()
        {
            var path = GameEnumGenerator.Generate(
                GameEnumGenerator.DefaultPatterns, out var enumCount, out var memberCount);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogWarning("[DataCodegen] _Enum JSON 을 찾지 못해 GameEnum.cs 를 만들지 못했다.");
                return;
            }

            if (GameEnumGenerator.Changed == false)
            {
                Debug.Log($"[DataCodegen] GameEnum.cs 변경 없음: enum {enumCount}종 · 멤버 {memberCount}개");
                return;
            }

            Debug.Log($"[DataCodegen] GameEnum.cs 갱신: enum {enumCount}종 · 멤버 {memberCount}개");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
    }
}

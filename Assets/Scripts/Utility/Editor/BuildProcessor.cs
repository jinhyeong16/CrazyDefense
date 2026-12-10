using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class BuildProcessor
{
    private const string FailureReportFileName = "_BuildFailure.txt";
    private const string FailureReportMark = "[실패지점]";
    private const int FailureReportMaxLines = 50;
    private const int FailureReportMaxLength = 500;

    public static void BuildAndroid()
    {
        try
        {
            Build();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            WriteFailureReport(null, $"{e.GetType().Name} {e.Message}");
            Debug.LogError($"[Build] {e}");
            EditorApplication.Exit(1);
        }
    }

    private static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw Fail($"활성 빌드 타겟이 Android 가 아니다: {EditorUserBuildSettings.activeBuildTarget}");

        var version = GetArgument("buildVersion", PlayerSettings.bundleVersion);
        var buildNum = int.TryParse(GetArgument("buildNum", null), out var number)
            ? number
            : PlayerSettings.Android.bundleVersionCode;
        var enableLive = GetBool("enableLive");
        var enableDev = GetBool("enableDev") && enableLive == false;
        var enableAab = GetBool("enableAab");

        if (enableAab && enableLive == false)
            throw Fail("aab 는 Live 빌드에서만 같이 뽑는다");

        var scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray();
        if (scenes.Length == 0)
            throw Fail("Build Settings 에 활성화된 씬이 없다");

        ApplyKeystore(enableLive);
        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = buildNum;
        BuildAddressables();

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = enableDev ? BuildOptions.Development : BuildOptions.None,
        };

        BuildPackage(options, false, version, buildNum, enableLive);
        if (enableAab)
            BuildPackage(options, true, version, buildNum, enableLive);
    }

    private static void BuildPackage(BuildPlayerOptions options, bool aab, string version, int buildNum, bool live)
    {
        var path = ResolveOutputPath(aab);
        options.locationPathName = path;
        EditorUserBuildSettings.buildAppBundle = aab;

        Debug.Log($"[Build] {version} b{buildNum} / {(live ? "live" : "dev")} / {(aab ? "aab" : "apk")} -> {path}");

        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        Debug.Log($"[Build] 결과 {summary.result} / {summary.totalSize} bytes / {summary.totalTime}");

        if (summary.result != BuildResult.Succeeded)
        {
            var reason = $"빌드 실패 {summary.result} (errors {summary.totalErrors})";
            WriteFailureReport(report, reason);
            throw Fail(reason);
        }
        if (File.Exists(path) == false)
            throw Fail($"산출물이 없다: {path}");
    }

    private static void ApplyKeystore(bool live)
    {
        var path = Environment.GetEnvironmentVariable("BC_KEYSTORE_PATH");
        var storePass = Environment.GetEnvironmentVariable("BC_KEYSTORE_PASS");
        var aliasName = Environment.GetEnvironmentVariable("BC_KEYALIAS_NAME");
        var aliasPass = Environment.GetEnvironmentVariable("BC_KEYALIAS_PASS");

        if (string.IsNullOrEmpty(path) == false)
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = path;
        }
        if (string.IsNullOrEmpty(storePass) == false)
            PlayerSettings.Android.keystorePass = storePass;
        if (string.IsNullOrEmpty(aliasName) == false)
            PlayerSettings.Android.keyaliasName = aliasName;
        if (string.IsNullOrEmpty(aliasPass) == false)
            PlayerSettings.Android.keyaliasPass = aliasPass;

        if (live && PlayerSettings.Android.useCustomKeystore == false)
            throw Fail("Live 빌드인데 릴리즈 키스토어가 없다. BC_KEYSTORE_PATH 로 넘긴다");
        if (PlayerSettings.Android.useCustomKeystore == false)
            return;

        if (File.Exists(PlayerSettings.Android.keystoreName) == false)
            throw Fail($"키스토어 파일이 없다: {PlayerSettings.Android.keystoreName}");
        if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
            throw Fail("keyalias 이름이 비어 있다. BC_KEYALIAS_NAME 으로 넘긴다");
        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass)
            || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            throw Fail("키스토어 비밀번호가 비어 있다. BC_KEYSTORE_PASS / BC_KEYALIAS_PASS 로 넘긴다");
    }

    private static void BuildAddressables()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
            throw Fail("AddressableAssetSettings 를 못 찾았다");

        AddressableAssetSettings.CleanPlayerContent();
        AddressableAssetSettings.BuildPlayerContent(out var result);
        if (string.IsNullOrEmpty(result.Error) == false)
            throw Fail($"Addressables 빌드 실패: {result.Error}");

        Debug.Log($"[Build] Addressables {result.Duration:0.0}s");
    }

    private static void WriteFailureReport(BuildReport report, string reason)
    {
        var text = new StringBuilder();
        text.AppendLine($"{FailureReportMark} {reason}");

        var written = 1;
        if (report != null)
        {
            foreach (var step in report.steps)
            {
                foreach (var message in step.messages)
                {
                    if (written >= FailureReportMaxLines)
                        break;
                    if (message.type != LogType.Error && message.type != LogType.Exception)
                        continue;

                    var content = message.content.Replace("\r", " ").Replace("\n", " ").Trim();
                    if (content.Length > FailureReportMaxLength)
                        content = content.Substring(0, FailureReportMaxLength) + " ...";

                    text.AppendLine($"{FailureReportMark} {step.name} | {content}");
                    written++;
                }
            }
        }

        try
        {
            var path = Path.Combine(ResolveOutputDirectory(), FailureReportFileName);
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
        }
        catch (Exception e)
        {
            Debug.LogError($"[Build] 실패 보고서를 못 남겼다: {e.Message}");
        }
    }

    private static string ResolveOutputDirectory()
    {
        var raw = GetArgument("outputPath", null);
        var directory = string.IsNullOrEmpty(raw)
            ? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "BuildOutput")
            : raw;

        Directory.CreateDirectory(directory);
        return directory;
    }

    private static string ResolveOutputPath(bool aab)
    {
        var extension = aab ? ".aab" : ".apk";
        var requested = Sanitize(GetArgument("outputFileName", null));
        var name = string.IsNullOrEmpty(requested) ? $"CrazyDefense_{DateTime.Now:yyyyMMdd}" : requested;
        if (name.EndsWith(extension, StringComparison.OrdinalIgnoreCase) == false)
            name += extension;
        return Path.Combine(ResolveOutputDirectory(), name);
    }

    private static string Sanitize(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return null;

        var invalid = Path.GetInvalidFileNameChars();
        return new string(fileName.Select(x => Array.IndexOf(invalid, x) < 0 ? x : '_').ToArray()).Trim();
    }

    private static string GetArgument(string name, string defaultValue)
    {
        var args = Environment.GetCommandLineArgs();
        for (var i = 0; i + 1 < args.Length; ++i)
        {
            if (args[i] == $"-{name}")
                return args[i + 1];
        }
        return defaultValue;
    }

    private static bool GetBool(string name) => bool.TryParse(GetArgument(name, null), out var value) && value;

    private static Exception Fail(string message) => new Exception($"[Build] {message}");
}

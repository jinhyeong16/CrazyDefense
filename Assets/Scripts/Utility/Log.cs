using UnityEngine;

namespace Game.Utility
{
    public static class Log
    {
        [global::System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void LogInfo(string message)
        {
            Debug.Log(message);
        }

        [global::System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Warning(string message)
        {
            Debug.LogWarning(message);
        }

        [global::System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Error(string message)
        {
            Debug.LogError(message);
        }

#if UNITY_EDITOR
        private static readonly global::System.Collections.Generic.HashSet<string> _shownAssertSet =
            new global::System.Collections.Generic.HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearShownAsserts()
        {
            _shownAssertSet.Clear();
        }
#endif

        [global::System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Assert(bool condition, string message,
            [global::System.Runtime.CompilerServices.CallerFilePath] string file = "",
            [global::System.Runtime.CompilerServices.CallerLineNumber] int line = 0,
            [global::System.Runtime.CompilerServices.CallerMemberName] string member = "")
        {
            if (condition)
                return;

#if UNITY_EDITOR
            var fileName = global::System.IO.Path.GetFileName(file);
            if (UnityEditor.EditorPrefs.GetBool("BC.DisableAssertDialog", false) == false
                && _shownAssertSet.Add(fileName + ":" + line + ":" + message))
            {
                UnityEditor.EditorUtility.DisplayDialog(
                    "<color=red>Assert Failed</color>",
                    $"{message}\n\nat {member} ({fileName}:{line})",
                    "확인");
            }
#endif
            UnityEngine.Assertions.Assert.IsTrue(condition, message);
        }
    }
}

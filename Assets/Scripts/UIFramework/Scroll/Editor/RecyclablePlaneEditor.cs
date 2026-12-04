using UnityEditor;
using UnityEngine;

namespace Game.UIFramework
{
    [CustomEditor(typeof(RecyclablePlane))]
    [CanEditMultipleObjects]
    public class RecyclablePlaneEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            if (targets.Length != 1 || target is RecyclablePlane plane == false)
            {
                return;
            }

            var cell = plane.PreviewCellSize();
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.Vector2Field(new GUIContent("Cell Size (계산됨)",
                    "뷰포트에서 Padding·Spacing 을 빼고 Line Count 로 나눈 값이다. 직접 못 넣는다."), cell);
            }
        }
    }
}

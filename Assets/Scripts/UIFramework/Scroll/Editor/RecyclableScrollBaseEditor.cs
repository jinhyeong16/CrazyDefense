using UnityEditor;
using UnityEditor.UI;
using UnityEngine;

namespace Game.UIFramework
{
    [CustomEditor(typeof(RecyclableScrollBase), true)]
    [CanEditMultipleObjects]
    public class RecyclableScrollBaseEditor : ScrollRectEditor
    {
        private SerializedProperty _scrollAxis;

        private SerializedProperty _cellSizeMode;

        private SerializedProperty _cellPrefab;

        private SerializedProperty _cellSize;

        private SerializedProperty _padding;

        private SerializedProperty _spacing;

        private SerializedProperty _childAlignment;

        private SerializedProperty _reverseArrangement;

        private SerializedProperty _reverseCrossArrangement;

        private SerializedProperty _minPoolCount;

        private SerializedProperty _offscreenBuffer;

        protected virtual bool IsMultiLine => false;

        protected CellSizeModeType CellSizeMode => (CellSizeModeType)_cellSizeMode.enumValueIndex;

        protected bool ScrollsVertically
        {
            get
            {
                var view = target as RecyclableScrollBase;
                return view == null || view.ScrollAxis == ScrollAxisType.Vertical;
            }
        }

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();

            base.OnInspectorGUI();

            serializedObject.Update();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Cell", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_cellPrefab);
            EditorGUILayout.PropertyField(_cellSizeMode, new GUIContent("Cell Size Mode",
                "Free 는 Cell Size 를 그대로 쓴다. Static 은 교차축을 FixedCount 로 꽉 채운다.\n"
                + "Variable 은 교차축을 꽉 채우고 주축 길이를 셀마다 데이터 소스가 준다."));
            DrawCellSize();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Layout", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_scrollAxis, new GUIContent("Scroll Axis",
                "Vertical 이면 가로로 채우고 아래로 흐른다. Horizontal 이면 세로로 채우고 오른쪽으로 흐른다.\n"
                + "위 Horizontal / Vertical 체크는 이 값이 덮는다."));
            DrawDerivedLayoutProperties();
            EditorGUILayout.PropertyField(_padding);
            DrawSpacing();
            EditorGUILayout.PropertyField(_childAlignment);
            EditorGUILayout.PropertyField(_reverseArrangement, new GUIContent(
                ScrollsVertically ? "Reverse Rows" : "Reverse Columns"));
            if (IsMultiLine)
            {
                EditorGUILayout.PropertyField(_reverseCrossArrangement, new GUIContent(
                    ScrollsVertically ? "Reverse Columns" : "Reverse Rows"));
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Recycling", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_minPoolCount);
            EditorGUILayout.PropertyField(_offscreenBuffer);

            serializedObject.ApplyModifiedProperties();

            if (EditorGUI.EndChangeCheck())
                RefreshTargets();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _scrollAxis = serializedObject.FindProperty("_scrollAxis");
            _cellSizeMode = serializedObject.FindProperty("_cellSizeMode");
            _cellPrefab = serializedObject.FindProperty("_cellPrefab");
            _cellSize = serializedObject.FindProperty("_cellSize");
            _padding = serializedObject.FindProperty("_padding");
            _spacing = serializedObject.FindProperty("_spacing");
            _childAlignment = serializedObject.FindProperty("_childAlignment");
            _reverseArrangement = serializedObject.FindProperty("_reverseArrangement");
            _reverseCrossArrangement = serializedObject.FindProperty("_reverseCrossArrangement");
            _minPoolCount = serializedObject.FindProperty("_minPoolCount");
            _offscreenBuffer = serializedObject.FindProperty("_offscreenBuffer");

            RefreshTargets();
        }

        protected virtual void DrawDerivedLayoutProperties()
        {
        }

        protected void RefreshTargets()
        {
            foreach (var scroll in targets)
            {
                if (scroll is RecyclableScrollBase view)
                {
                    view.RefreshEditorPreview();
                }
            }
        }

        private void DrawCellSize()
        {
            if (CellSizeMode == CellSizeModeType.Free)
            {
                EditorGUILayout.PropertyField(_cellSize, new GUIContent("Cell Size",
                    "셀 크기를 이 값 그대로 쓴다. 남는 폭은 Child Alignment 가 붙인다."));
                return;
            }

            if (CellSizeMode == CellSizeModeType.Variable)
            {
                EditorGUILayout.HelpBox(
                    "주축 길이는 IRecyclableVariableDataSource.GetCellLength 가 셀마다 준다.\n"
                    + "한 줄에 여러 개면 그 줄의 최댓값을 쓴다. 편집 중에는 자식의 현재 크기를 재서 쌓는다.",
                    MessageType.None);
                return;
            }

            var axis = _cellSize.FindPropertyRelative(ScrollsVertically ? "y" : "x");
            EditorGUILayout.PropertyField(axis, new GUIContent(
                ScrollsVertically ? "Cell Height" : "Cell Width",
                "주축 길이만 정한다. 교차축은 FixedCount 로 꽉 채운다."));
        }

        private void DrawSpacing()
        {
            if (IsMultiLine)
            {
                EditorGUILayout.PropertyField(_spacing, new GUIContent("Spacing",
                    "X = 열 간격, Y = 행 간격"));
                return;
            }

            var axis = _spacing.FindPropertyRelative(ScrollsVertically ? "y" : "x");
            EditorGUILayout.PropertyField(axis, new GUIContent("Spacing"));
        }
    }

    [CustomEditor(typeof(RecyclableGrid))]
    [CanEditMultipleObjects]
    public class RecyclableGridEditor : RecyclableScrollBaseEditor
    {
        private SerializedProperty _constraint;
        private SerializedProperty _constraintCount;

        protected override bool IsMultiLine => true;

        protected override void OnEnable()
        {
            base.OnEnable();
            _constraint = serializedObject.FindProperty("_constraint");
            _constraintCount = serializedObject.FindProperty("_constraintCount");
        }

        protected override void DrawDerivedLayoutProperties()
        {
            var fixedOnly = CellSizeMode != CellSizeModeType.Free;
            if (fixedOnly == false)
            {
                EditorGUILayout.PropertyField(_constraint);
            }

            if (fixedOnly || _constraint.enumValueIndex == (int)GridConstraintType.FixedCount)
            {
                EditorGUILayout.PropertyField(_constraintCount, new GUIContent(
                    ScrollsVertically ? "Columns" : "Rows"));
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditorInternal;
#endif

namespace Game.Utility
{
    public abstract class UIChangeComponent<TObj, TValue> : MonoBehaviour
    {
        private Dictionary<string, int> _nameIndexDict = new(StringComparer.OrdinalIgnoreCase);

        protected abstract void Set(TObj target, TValue value);

        [HideInInspector]public List<Data> List;

        public void Set(string name)
        {
            var data = GetData(name);
            if (data == null)
                return;

            var list = data.List;
            for(int i = 0; i < list.Count; ++i)
            {
                var detail = list[i];
                if (detail == null ||
                    detail.Target == null)
                    continue;

                Set(detail.Target, detail.ChangedValue);
            }
        }

        protected Data GetData(string name)
        {
            if (name.IsNullOrEmpty())
            {
                Log.Error("string is Null");
                return null;
            }

            if (_nameIndexDict.TryGetValue(name, out var index) == false)
            {
                index = -1;
                if (!List.IsNullOrEmpty())
                {
                    for(int i = 0; i < List.Count; ++i)
                    {
                        var data = List[i];

                        if (data == null ||
                            string.Equals(data.Name, name, StringComparison.OrdinalIgnoreCase) == false)
                            continue;

                        index = i;
                        break;
                    }
                }

                _nameIndexDict.Add(name, index);
            }

            return GetData(index);
        }

        Data GetData(int index)
        {
            var count = List.IsNullOrEmpty() ? 0 : List.Count;
            if (index < 0 || index >= count)
                return null;

            return List[index];
        }

        [Serializable]
        public class Data
        {
            public string Name;
            public bool Foldout;
            public List<Detail> List;
        }

        [Serializable]
        public class Detail
        {
            public TObj Target;
            public bool Foldout;
            [SearchableEnum] public TValue ChangedValue = default;
        }

#if UNITY_EDITOR
        [CustomEditor(typeof(UIChangeComponent<,>), true)]
        [CanEditMultipleObjects]
        public abstract class UIChangeComponentEditor
        : Editor
        {
            ReorderableList _list;

            Dictionary<string, ReorderableList> _keyReorderDict = new Dictionary<string, ReorderableList>();

            protected abstract string GetName();

            protected abstract void OnAddChangedValue(SerializedProperty propety);

            public override void OnInspectorGUI()
            {
                serializedObject.Update();
                _list.DoLayoutList();
                serializedObject.ApplyModifiedProperties();
            }

            public ReorderableList TryGetValue(SerializedProperty listProperty)
            {
                var key = listProperty.propertyPath;
                ReorderableList list;
                if (_keyReorderDict.TryGetValue(key, out list) == false)
                {
                    list = new ReorderableList(listProperty.serializedObject, listProperty, true, true, true, true);
                    DrawDetailProperty(list);
                    list.drawHeaderCallback = (Rect rect) =>
                    {
                        GUI.Label(rect, "Detail List");
                    };

                    list.elementHeightCallback = (int index) =>
                    {
                        if (list.serializedProperty.arraySize <= 0)
                            return SingleLineHeight();

                        return GetDetailHeight();
                    };

                    list.onAddCallback = (list) =>
                    {
                        var originSize = list.serializedProperty.arraySize;
                        list.serializedProperty.arraySize++;
                        var addedElement = list.serializedProperty.GetArrayElementAtIndex(originSize);
                        var chagnedValue = addedElement.FindPropertyRelative("ChangedValue");
                        OnAddChangedValue(chagnedValue);
                    };

                    list.onRemoveCallback = (list) =>
                    {
                        var size = list.serializedProperty.arraySize;
                        var element = list.serializedProperty.GetArrayElementAtIndex(size - 1);
                        list.serializedProperty.arraySize--;
                    };

                    list.headerHeight = SingleLineHeight();
                    _keyReorderDict.Add(key, list);
                }
                return list;
            }

            protected virtual void OnEnable()
            {
                _list = new ReorderableList(serializedObject, serializedObject.FindProperty("List"));

                _list.drawHeaderCallback = (Rect rect) =>
                {
                    EditorGUI.LabelField(rect, GetName() + " List : " + _list.count);
                };

                _list.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
                {
                    var elementProperty = _list.serializedProperty.GetArrayElementAtIndex(index);

                    var nameProperty = elementProperty.FindPropertyRelative("Name");
                    var listProperty = elementProperty.FindPropertyRelative("List");
                    var foldoutProperty = elementProperty.FindPropertyRelative("Foldout");

                    foldoutProperty.boolValue = EditorGUI.Foldout(new Rect(rect.x + 20, rect.y, 10, SingleLineHeight()), foldoutProperty.boolValue, "");
                    var nameRect = new Rect(rect.x + 30, rect.y + 2, rect.width - 100, SingleLineHeight());

                    var extraHeight = GetExtraHeaderHeight();
                    var listRect = new Rect(rect.x, rect.y + SingleLineHeight() + 8 + extraHeight, rect.width, rect.height - SingleLineHeight() - extraHeight);

                    EditorGUI.PropertyField(nameRect, nameProperty);

                    if (extraHeight > 0f)
                    {
                        var extrasRect = new Rect(rect.x + 30, rect.y + SingleLineHeight() + 4, rect.width - 60, extraHeight);
                        OnDrawDataHeaderExtras(extrasRect, elementProperty, index);
                    }

                    if (foldoutProperty.boolValue == false)
                        return;

                    var list = TryGetValue(listProperty);
                    list.DoList(listRect);
                };

                _list.onRemoveCallback = (ReorderableList list) =>
                {
                    var size = list.serializedProperty.arraySize;
                    var elementProperty = list.serializedProperty.GetArrayElementAtIndex(size - 1);
                    var listProperty = elementProperty.FindPropertyRelative("List");
                    var remove = _keyReorderDict.Remove(listProperty.propertyPath);
                    list.serializedProperty.arraySize--;
                };

                _list.elementHeightCallback = (int index) =>
                {
                    if (_list.serializedProperty.arraySize <= 0)
                        return SingleLineHeight();

                    var elementProperty = _list.serializedProperty.GetArrayElementAtIndex(index);

                    var foldoutProperty = elementProperty.FindPropertyRelative("Foldout");
                    var listProperty = elementProperty.FindPropertyRelative("List");

                    var extraHeight = GetExtraHeaderHeight();
                    if (listProperty == null ||
                        foldoutProperty.boolValue == false)
                        return SingleLineHeight() + extraHeight;

                    var height = SingleLineHeight() * 4 + extraHeight;
                    height += listProperty.arraySize == 0 ? SingleLineHeight() + 2 : listProperty.arraySize * GetDetailHeight() + (listProperty.arraySize * 2);

                    return height;
                };
            }

            protected virtual void DrawDetailProperty(ReorderableList list)
            {
                list.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
                {
                    var detailElement = list.serializedProperty.GetArrayElementAtIndex(index);
                    var targetProperty = detailElement.FindPropertyRelative("Target");
                    var changeValuePropety = detailElement.FindPropertyRelative("ChangedValue");

                    var rectTarget = new Rect(rect.x, rect.y + 2, rect.width, SingleLineHeight());
                    var rectChangeValue = new Rect(rect.x, rect.y + SingleLineHeight() + 2, rect.width, SingleLineHeight());

                    EditorGUI.PropertyField(rectTarget, targetProperty);
                    EditorGUI.PropertyField(rectChangeValue, changeValuePropety);
                };
            }

            protected virtual float GetDetailHeight()
            {
                return 2 * SingleLineHeight() + 4;
            }

            protected virtual float GetExtraHeaderHeight()
            {
                return 0f;
            }

            protected virtual void OnDrawDataHeaderExtras(Rect rect, SerializedProperty elementProperty, int index)
            {
            }

            protected float SingleLineHeight()
            {
                return EditorGUIUtility.singleLineHeight;
            }
        }

#endif
    }
}

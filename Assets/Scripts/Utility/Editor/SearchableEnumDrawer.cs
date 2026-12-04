using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Game.Utility
{
    [CustomPropertyDrawer(typeof(SearchableEnumAttribute))]
    public class SearchableEnumDrawer : PropertyDrawer
    {
        private int _idHash;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var nameType = ((SearchableEnumAttribute)attribute).NameType;
            if (property.propertyType == SerializedPropertyType.String && nameType != null)
            {
                DrawName(position, property, label, nameType);
                return;
            }
            if (property.propertyType != SerializedPropertyType.Enum)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            if (_idHash == 0)
            {
                _idHash = nameof(SearchableEnumDrawer).GetHashCode();
            }

            var controlId = GUIUtility.GetControlID(_idHash, FocusType.Keyboard, position);

            label = EditorGUI.BeginProperty(position, label, property);
            position = EditorGUI.PrefixLabel(position, controlId, label);

            var selectedIndex = property.enumValueIndex;
            var canSelect = selectedIndex >= 0 && selectedIndex < property.enumDisplayNames.Length;
            var buttonLabel = canSelect ? property.enumDisplayNames[selectedIndex] : "인덱스 벗어남";

            if (GUI.Button(position, new GUIContent(buttonLabel), EditorStyles.popup))
            {
                ShowDropdown(position, property);
            }

            EditorGUI.EndProperty();
        }

        private void DrawName(Rect position, SerializedProperty property, GUIContent label, global::System.Type nameType)
        {
            if (_idHash == 0)
            {
                _idHash = nameof(SearchableEnumDrawer).GetHashCode();
            }
            var controlId = GUIUtility.GetControlID(_idHash, FocusType.Keyboard, position);
            label = EditorGUI.BeginProperty(position, label, property);
            position = EditorGUI.PrefixLabel(position, controlId, label);
            var nameArray = global::System.Enum.GetNames(nameType);
            var current = string.IsNullOrEmpty(property.stringValue) ? nameArray[0] : property.stringValue;
            var known = global::System.Array.IndexOf(nameArray, current) >= 0;
            if (GUI.Button(position, new GUIContent(known ? current : current + " (없는 키)"), EditorStyles.popup))
            {
                var serializedObject = property.serializedObject;
                var propertyPath = property.propertyPath;
                new SearchableEnumDropdown(new AdvancedDropdownState(), nameArray, index =>
                {
                    var target = serializedObject.FindProperty(propertyPath);
                    if (target == null)
                    {
                        return;
                    }
                    target.stringValue = index == 0 ? string.Empty : nameArray[index];
                    serializedObject.ApplyModifiedProperties();
                }).Show(position);
            }
            EditorGUI.EndProperty();
        }

        private void ShowDropdown(Rect position, SerializedProperty property)
        {
            var serializedObject = property.serializedObject;
            var propertyPath = property.propertyPath;

            var dropdown = new SearchableEnumDropdown(
                new AdvancedDropdownState(),
                property.enumDisplayNames,
                index =>
                {
                    var target = serializedObject.FindProperty(propertyPath);
                    if (target == null)
                    {
                        return;
                    }

                    target.enumValueIndex = index;
                    serializedObject.ApplyModifiedProperties();
                });

            dropdown.Show(position);
        }
    }
}

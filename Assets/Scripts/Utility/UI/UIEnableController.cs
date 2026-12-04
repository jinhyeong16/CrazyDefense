using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Utility
{
    public class UIEnableController
        : UIChangeComponent<GameObject, bool>
    {
        protected override void Set(GameObject target, bool value)
        {
            if (target == null)
                return;

            target.SetActive(value);
        }

#if UNITY_EDITOR

        [CustomEditor(typeof(UIEnableController), true)]
        class UIEnableControllerEditor : UIChangeComponentEditor
        {
            const float SyncButtonHeight = 22f;

            protected override string GetName()
            {
                return "Enable";
            }

            protected override void OnAddChangedValue(SerializedProperty property)
            {
                property.boolValue = true;
            }

            protected override float GetExtraHeaderHeight()
            {
                return SyncButtonHeight + 2f;
            }

            protected override void OnDrawDataHeaderExtras(Rect rect, SerializedProperty elementProperty, int index)
            {
                var nameProp = elementProperty.FindPropertyRelative("Name");
                var name = nameProp != null ? nameProp.stringValue : string.Empty;
                var label = string.IsNullOrEmpty(name) ? "[활성 동기화]" : $"[활성 동기화 _ {name}]";

                var buttonRect = new Rect(rect.x, rect.y, rect.width, SyncButtonHeight);
                if (GUI.Button(buttonRect, label))
                    SyncEnables(index);
            }

            void SyncEnables(int dataIndex)
            {
                var controller = target as UIEnableController;
                if (controller == null || controller.List == null)
                    return;
                if (dataIndex < 0 || dataIndex >= controller.List.Count)
                    return;

                var data = controller.List[dataIndex];
                if (data == null || data.List == null)
                    return;

                for(int i = 0; i < data.List.Count; ++i)
                {
                    var detail = data.List[i];
                    if (detail == null || detail.Target == null)
                        continue;

                    Undo.RecordObject(detail.Target, "Sync UIEnable");
                    detail.Target.SetActive(detail.ChangedValue);
                    EditorUtility.SetDirty(detail.Target);
                }
            }
        }
#endif
    }
}

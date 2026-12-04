using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Utility
{
    public class UIScaleList
        : UIChangeComponent<Graphic, float>
    {
        protected override void Set(Graphic target, float value)
        {
            target.rectTransform.localScale = new Vector3(value, value, 1f);
        }

#if UNITY_EDITOR

        [CustomEditor(typeof(UIScaleList), true)]
        class UIScaleListEditor : UIChangeComponentEditor
        {
            protected override string GetName()
            {
                return "Scale";
            }

            protected override void OnAddChangedValue(SerializedProperty property)
            {
                property.floatValue = 1f;
            }
        }
#endif
    }
}

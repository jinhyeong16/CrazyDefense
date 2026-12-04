using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Utility
{
    public class UIColorList
        : UIChangeComponent<Graphic, Color>
    {
        protected override void Set(Graphic target, Color value)
        {
            target.color = value;
        }

#if UNITY_EDITOR

        [CustomEditor(typeof(UIColorList), true)]
        class UIColorListEditor : UIChangeComponentEditor
        {
            protected override string GetName()
            {
                return "Color";
            }

            protected override void OnAddChangedValue(SerializedProperty property)
            {
                property.colorValue = Color.white;
            }
        }
#endif
    }
}

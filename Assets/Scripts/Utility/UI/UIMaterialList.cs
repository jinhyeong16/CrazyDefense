using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Utility
{
    public class UIMaterialList
        : UIChangeComponent<Graphic, Material>
    {
        protected override void Set(Graphic target, Material value)
        {
            target.material = value;
        }

#if UNITY_EDITOR

        [CustomEditor(typeof(UIMaterialList), true)]
        class UIMaterialListEditor : UIChangeComponentEditor
        {
            protected override string GetName()
            {
                return "Material";
            }

            protected override void OnAddChangedValue(SerializedProperty property)
            {
                property.objectReferenceValue = null;
            }
        }
#endif
    }
}

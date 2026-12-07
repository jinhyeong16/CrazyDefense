using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Utility
{
    public class UISpriteList
        : UIChangeComponent<Image, Sprite>
    {
        protected override void Set(Image target, Sprite value)
        {
            target.sprite = value;
        }

#if UNITY_EDITOR

        [CustomEditor(typeof(UISpriteList), true)]
        class UISpriteListEditor : UIChangeComponentEditor
        {
            protected override string GetName()
            {
                return "Sprite";
            }

            protected override void OnAddChangedValue(SerializedProperty property)
            {
                property.objectReferenceValue = null;
            }
        }
#endif
    }
}

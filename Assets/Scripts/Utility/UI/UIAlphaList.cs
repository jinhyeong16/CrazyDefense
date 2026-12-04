using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Utility
{
    public class UIAlphaList
        : UIChangeComponent<Graphic, float>
    {
        public void Fade(string name, float seconds)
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

                Tween.Fade(detail.Target, detail.ChangedValue, seconds).SetLink(this);
            }
        }

        protected override void Set(Graphic target, float value)
        {
            var color = target.color;
            color.a = value;
            target.color = color;
        }

#if UNITY_EDITOR

        [CustomEditor(typeof(UIAlphaList), true)]
        class UIAlphaListEditor : UIChangeComponentEditor
        {
            protected override string GetName()
            {
                return "Alpha";
            }

            protected override void OnAddChangedValue(SerializedProperty property)
            {
                property.floatValue = 1f;
            }
        }
#endif
    }
}

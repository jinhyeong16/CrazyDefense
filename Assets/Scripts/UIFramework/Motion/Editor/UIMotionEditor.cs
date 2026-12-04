using System.Reflection;
using Game.Utility;
using UnityEditor;
using UnityEngine;

namespace Game.UIFramework
{
    [CustomEditor(typeof(UIMotion))]
    [CanEditMultipleObjects]
    public class UIMotionEditor : Editor
    {
        private const float MaxPreviewDelta = 0.1f;

        private static readonly FieldInfo TweenManagerInstance =
            typeof(TweenManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);

        private SerializedProperty _root;
        private SerializedProperty _type;

        private RectTransform _previewRoot;
        private TweenHandle _previewTween;
        private GameObject _previewManager;
        private Vector3 _previewScale;
        private Vector2 _previewPosition;
        private double _previewTime;

        private void OnEnable()
        {
            _root = serializedObject.FindProperty("_root");
            _type = serializedObject.FindProperty("_type");
        }

        private void OnDisable()
        {
            StopPreview();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_root);
            EditorGUILayout.PropertyField(_type);

            var clip = _type.hasMultipleDifferentValues ? null : ClipProperty((UIMotionType)_type.enumValueIndex);
            if (clip != null)
            {
                DrawChildren(clip);
            }

            serializedObject.ApplyModifiedProperties();

            if (targets.Length == 1 && clip != null)
            {
                DrawPreviewButtons(clip);
            }
        }

        private SerializedProperty ClipProperty(UIMotionType type)
        {
            switch (type)
            {
                case UIMotionType.Pop: return serializedObject.FindProperty("_pop");
                case UIMotionType.SlideUp: return serializedObject.FindProperty("_slideUp");
                case UIMotionType.FingerTap: return serializedObject.FindProperty("_fingerTap");
            }
            return null;
        }

        private static void DrawChildren(SerializedProperty clip)
        {
            var end = clip.GetEndProperty();
            var child = clip.Copy();
            if (child.NextVisible(true) == false)
            {
                return;
            }

            EditorGUI.indentLevel++;
            while (SerializedProperty.EqualContents(child, end) == false)
            {
                EditorGUILayout.PropertyField(child, true);
                if (child.NextVisible(false) == false)
                {
                    break;
                }
            }
            EditorGUI.indentLevel--;
        }

        private void DrawPreviewButtons(SerializedProperty clip)
        {
            EditorGUILayout.Space();

            if (_previewTween != null)
            {
                if (GUILayout.Button("Stop"))
                {
                    StopPreview();
                }
                return;
            }

            using (new EditorGUI.DisabledScope(_root.objectReferenceValue == null))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Play Open"))
                {
                    Play(clip, true);
                }
                if (GUILayout.Button("Play Close"))
                {
                    Play(clip, false);
                }
            }
        }

        private void Play(SerializedProperty clipProperty, bool open)
        {
            var motion = (UIMotion)target;
            if (EditorApplication.isPlaying)
            {
                if (open)
                {
                    motion.PlayOpen();
                    return;
                }
                motion.PlayClose(motion.Restore);
                return;
            }

            StopPreview();

            var clip = (UIMotionClip)clipProperty.boxedValue;
            _previewRoot = (RectTransform)_root.objectReferenceValue;
            _previewScale = _previewRoot.localScale;
            _previewPosition = _previewRoot.anchoredPosition;

            AcquireManager();
            _previewTween = open
                ? clip.PlayOpen(_previewRoot, _previewScale, _previewPosition)
                : clip.PlayClose(_previewRoot, _previewScale, _previewPosition);
            if (_previewTween == null)
            {
                StopPreview();
                return;
            }

            _previewTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += TickPreview;
        }

        private void TickPreview()
        {
            if (_previewTween == null || _previewRoot == null)
            {
                StopPreview();
                return;
            }

            var now = EditorApplication.timeSinceStartup;
            var dt = Mathf.Min((float)(now - _previewTime), MaxPreviewDelta);
            _previewTime = now;

            _previewTween.Tick(dt);
            RepaintViews();

            if (_previewTween.Done)
            {
                StopPreview();
            }
        }

        private void StopPreview()
        {
            EditorApplication.update -= TickPreview;

            if (_previewTween != null)
            {
                _previewTween.Kill();
                _previewTween = null;
            }

            if (_previewRoot != null)
            {
                _previewRoot.localScale = _previewScale;
                _previewRoot.anchoredPosition = _previewPosition;
                _previewRoot = null;
                RepaintViews();
            }

            ReleaseManager();
            Repaint();
        }

        private void AcquireManager()
        {
            if (TweenManagerInstance.GetValue(null) != null)
            {
                return;
            }
            _previewManager = new GameObject("[TweenManager Preview]") { hideFlags = HideFlags.HideAndDontSave };
            TweenManagerInstance.SetValue(null, _previewManager.AddComponent<TweenManager>());
        }

        private void ReleaseManager()
        {
            if (_previewManager == null)
            {
                return;
            }
            TweenManagerInstance.SetValue(null, null);
            DestroyImmediate(_previewManager);
            _previewManager = null;
        }

        private static void RepaintViews()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
}

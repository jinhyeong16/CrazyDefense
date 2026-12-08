using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.UI
{
    public enum ShineDirection
    {
        LeftToRight,
        RightToLeft,
        BottomToTop,
        TopToBottom,
    }

    public class ShineEffect : MonoBehaviour
    {
        private const float LengthPadding = 400f;

        [SerializeField] private RectTransform _streak;
        [SerializeField] private Image _target;
        [SerializeField] private ShineDirection _direction;
        [SerializeField] private float _inset;

        private bool IsHorizontal => _direction == ShineDirection.LeftToRight || _direction == ShineDirection.RightToLeft;

        private void OnEnable()
        {
            var config = GameRoot.Instance.GameConfigDataContainer.Data;
            _streak.gameObject.SetActive(false);
            Tween.Delay(config.ButtonShineStartDelay, Sweep).SetLink(this);
        }

        private void OnDisable()
        {
            Tween.Kill(this);
        }

        private void Sweep()
        {
            var config = GameRoot.Instance.GameConfigDataContainer.Data;
            var travel = GetTravel(config.ButtonShineTilt, config.ButtonShineWidth);
            ApplyStreak(config.ButtonShineTilt, config.ButtonShineWidth);
            SetOffset(-travel);
            _streak.gameObject.SetActive(true);
            Tween.Value(0f, 1f, config.ButtonShineSeconds, t => SetOffset(Mathf.Lerp(-travel, travel, t)))
                .SetLink(this).SetOnComplete(HandleSwept);
        }

        private void HandleSwept()
        {
            _streak.gameObject.SetActive(false);
            Tween.Delay(GameRoot.Instance.GameConfigDataContainer.Data.ButtonShineWaitSeconds, Sweep).SetLink(this);
        }

        private void ApplyStreak(float tilt, float width)
        {
            var rect = ((RectTransform)transform).rect;
            _streak.anchorMin = new Vector2(0.5f, 0.5f);
            _streak.anchorMax = new Vector2(0.5f, 0.5f);
            _streak.sizeDelta = new Vector2(width, Mathf.Max(rect.width, rect.height) + LengthPadding);
            _streak.localRotation = Quaternion.Euler(0f, 0f, (IsHorizontal ? 0f : 90f) + tilt);
        }

        private void SetOffset(float offset)
        {
            switch (_direction)
            {
                case ShineDirection.LeftToRight:
                    _streak.anchoredPosition = new Vector2(offset, 0f);
                    break;
                case ShineDirection.RightToLeft:
                    _streak.anchoredPosition = new Vector2(-offset, 0f);
                    break;
                case ShineDirection.BottomToTop:
                    _streak.anchoredPosition = new Vector2(0f, offset);
                    break;
                case ShineDirection.TopToBottom:
                    _streak.anchoredPosition = new Vector2(0f, -offset);
                    break;
            }
        }

        private float GetTravel(float tiltDegree, float width)
        {
            var rect = ((RectTransform)transform).rect;
            var sweepSpan = IsHorizontal ? rect.width : rect.height;
            var crossSpan = IsHorizontal ? rect.height : rect.width;
            var tilt = tiltDegree * Mathf.Deg2Rad;
            var cos = Mathf.Max(Mathf.Abs(Mathf.Cos(tilt)), 0.5f);
            var footprint = width * cos + crossSpan * Mathf.Abs(Mathf.Sin(tilt)) / cos;
            return (sweepSpan + footprint) * 0.5f;
        }

#if UNITY_EDITOR
        private double _previewLastTime;
        private float _previewClock;
        private bool _previewing;
        private Vector2 _previewOrigin;
        private Quaternion _previewRotation;
        private Vector2 _previewSize;
        private bool _previewActive;

        public bool IsPreviewing => _previewing;

        public void FitToTarget()
        {
            if (_target == null || _target.sprite == null)
            {
                return;
            }
            var maskImage = GetComponent<Image>();
            UnityEditor.Undo.RecordObject(maskImage, "Shine Fit");
            UnityEditor.Undo.RecordObject(transform, "Shine Fit");
            var targetRect = (RectTransform)_target.transform;
            var rect = (RectTransform)transform;
            var sprite = _target.sprite;
            var outline = MeasureOutline(sprite);
            var scale = 100f / (sprite.pixelsPerUnit * _target.pixelsPerUnitMultiplier);
            _inset = outline * scale;
            var corner = sprite.border.x * scale;
            var multiplier = _target.pixelsPerUnitMultiplier;
            if (corner > _inset)
            {
                multiplier *= corner / (corner - _inset);
            }
            maskImage.sprite = sprite;
            maskImage.type = Image.Type.Sliced;
            maskImage.pixelsPerUnitMultiplier = multiplier;
            if (transform.parent == targetRect)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.offsetMin = new Vector2(_inset, _inset);
                rect.offsetMax = new Vector2(-_inset, -_inset);
            }
            else
            {
                rect.anchorMin = targetRect.anchorMin;
                rect.anchorMax = targetRect.anchorMax;
                rect.pivot = targetRect.pivot;
                rect.anchoredPosition = targetRect.anchoredPosition;
                rect.sizeDelta = targetRect.sizeDelta - new Vector2(_inset * 2f, _inset * 2f);
            }
            UnityEditor.EditorUtility.SetDirty(maskImage);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        public void StartPreview()
        {
            if (_previewing || _streak == null)
            {
                return;
            }
            _previewing = true;
            _previewActive = _streak.gameObject.activeSelf;
            _previewOrigin = _streak.anchoredPosition;
            _previewRotation = _streak.localRotation;
            _previewSize = _streak.sizeDelta;
            _previewClock = 0f;
            _previewLastTime = UnityEditor.EditorApplication.timeSinceStartup;
            UnityEditor.EditorApplication.update += PreviewUpdate;
        }

        public void StopPreview()
        {
            if (_previewing == false)
            {
                return;
            }
            _previewing = false;
            UnityEditor.EditorApplication.update -= PreviewUpdate;
            if (_streak != null)
            {
                _streak.anchoredPosition = _previewOrigin;
                _streak.localRotation = _previewRotation;
                _streak.sizeDelta = _previewSize;
                _streak.gameObject.SetActive(_previewActive);
            }
        }

        private void PreviewUpdate()
        {
            if (this == null || _streak == null || UnityEditor.Selection.activeGameObject != gameObject)
            {
                StopPreview();
                return;
            }
            var now = UnityEditor.EditorApplication.timeSinceStartup;
            _previewClock += (float)(now - _previewLastTime);
            _previewLastTime = now;
            var values = ShineEditorSettings.Load();
            var cycle = values.Seconds + values.Wait;
            var time = Mathf.Repeat(_previewClock, cycle);
            ApplyStreak(values.Tilt, values.Width);
            var travel = GetTravel(values.Tilt, values.Width);
            _streak.gameObject.SetActive(time < values.Seconds);
            SetOffset(Mathf.Lerp(-travel, travel, time / values.Seconds));
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        private static float MeasureOutline(Sprite sprite)
        {
            var path = UnityEditor.AssetDatabase.GetAssetPath(sprite.texture);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(System.IO.File.ReadAllBytes(path));
            var rect = sprite.rect;
            var ratio = texture.width / (float)sprite.texture.width;
            var y = Mathf.RoundToInt((rect.y + rect.height * 0.5f) * ratio);
            var thickness = 0;
            var started = false;
            for (var x = Mathf.RoundToInt(rect.x * ratio); x < rect.xMax * ratio; ++x)
            {
                var pixel = texture.GetPixel(x, y);
                var dark = pixel.a > 0.5f && pixel.grayscale < 0.2f;
                if (started == false)
                {
                    started = pixel.a > 0.5f;
                    if (started == false)
                    {
                        continue;
                    }
                }
                if (dark == false)
                {
                    break;
                }
                ++thickness;
            }
            DestroyImmediate(texture);
            return thickness / ratio;
        }
#endif
    }

#if UNITY_EDITOR
    public struct ShineEditorSettings
    {
        public float Tilt;
        public float Width;
        public float Seconds;
        public float Wait;

        public static ShineEditorSettings Load()
        {
            var array = Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("Assets/GameData/GameConfigData.json"));
            var row = array[0];
            return new ShineEditorSettings
            {
                Tilt = row.Value<float>("ButtonShineTilt"),
                Width = row.Value<float>("ButtonShineWidth"),
                Seconds = Mathf.Max(row.Value<float>("ButtonShineSeconds"), 0.01f),
                Wait = row.Value<float>("ButtonShineWaitSeconds"),
            };
        }
    }

    [UnityEditor.CustomEditor(typeof(ShineEffect))]
    public class ShineEffectEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (Application.isPlaying)
            {
                return;
            }
            var effect = (ShineEffect)target;
            if (GUILayout.Button("대상에 맞추기"))
            {
                effect.FitToTarget();
            }
            if (effect.IsPreviewing)
            {
                if (GUILayout.Button("프리뷰 정지"))
                {
                    effect.StopPreview();
                }
            }
            else if (GUILayout.Button("프리뷰 시작"))
            {
                effect.StartPreview();
            }
        }
    }
#endif
}

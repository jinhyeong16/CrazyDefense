using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.U2D;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    [AddComponentMenu("UI/Sliced Filled Image", 11)]
    public class SlicedFilledImage : MaskableGraphic, ISerializationCallbackReceiver, ILayoutElement, ICanvasRaycastFilter
    {
        [SerializeField] private Sprite m_Sprite = null;

        [SerializeField] private FillDirection m_FillDirection = FillDirection.Right;

        [Range(0f, 1f)]
        [SerializeField] private float m_FillAmount = 1f;

        [SerializeField] private bool m_FillCenter = true;

        [SerializeField] private float m_PixelsPerUnitMultiplier = 1f;

        private static readonly Vector3[] sVertexArray = new Vector3[4];

        private static readonly Vector2[] sUVsArray = new Vector2[4];

        private static readonly Vector2[] sSlicedVertexArray = new Vector2[4];

        private static readonly Vector2[] sSlicedUVsArray = new Vector2[4];

        [global::System.NonSerialized]
        private Sprite m_OverrideSprite;

        private bool m_Tracked;

        private static readonly List<SlicedFilledImage> sTrackedTexturelessImageList = new List<SlicedFilledImage>();

        private static bool s_AtlasRegisteredCallbackAdded;

        public Sprite sprite
        {
            get => m_Sprite;
            set
            {
                if (m_Sprite == value)
                    return;

                m_Sprite = value;
                SetAllDirty();
                TrackImage();
            }
        }

        public float fillAmount
        {
            get => m_FillAmount;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(m_FillAmount, value))
                    return;

                m_FillAmount = value;
                SetVerticesDirty();
            }
        }

        public float pixelsPerUnit
        {
            get
            {
                var spritePixelsPerUnit = activeSprite ? activeSprite.pixelsPerUnit : 100f;
                var referencePixelsPerUnit = canvas ? canvas.referencePixelsPerUnit : 100f;

                return m_PixelsPerUnitMultiplier * spritePixelsPerUnit / referencePixelsPerUnit;
            }
        }

        public override Texture mainTexture
        {
            get
            {
                if (activeSprite != null)
                    return activeSprite.texture;

                return material != null && material.mainTexture != null ? material.mainTexture : s_WhiteTexture;
            }
        }

        public bool hasBorder => activeSprite != null && activeSprite.border.sqrMagnitude > 0f;

        public float alphaHitTestMinimumThreshold { get; set; }

        private Sprite activeSprite => m_OverrideSprite != null ? m_OverrideSprite : m_Sprite;

        int ILayoutElement.layoutPriority => 0;

        float ILayoutElement.minWidth => 0;

        float ILayoutElement.minHeight => 0;

        float ILayoutElement.flexibleWidth => -1;

        float ILayoutElement.flexibleHeight => -1;

        float ILayoutElement.preferredWidth
        {
            get
            {
                if (activeSprite == null)
                    return 0;

                return DataUtility.GetMinSize(activeSprite).x / pixelsPerUnit;
            }
        }

        float ILayoutElement.preferredHeight
        {
            get
            {
                if (activeSprite == null)
                    return 0;

                return DataUtility.GetMinSize(activeSprite).y / pixelsPerUnit;
            }
        }

        protected SlicedFilledImage()
        {
            useLegacyMeshGeneration = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            TrackImage();
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (m_Tracked)
                UnTrackImage();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            if (activeSprite == null)
            {
                base.OnPopulateMesh(vh);
                return;
            }

            GenerateSlicedFilledSprite(vh);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            sTrackedTexturelessImageList.Clear();

            if (s_AtlasRegisteredCallbackAdded)
            {
                SpriteAtlasManager.atlasRegistered -= RebuildTrackedImages;
                s_AtlasRegisteredCallbackAdded = false;
            }
        }

        private void GenerateSlicedFilledSprite(VertexHelper vh)
        {
            vh.Clear();

            if (m_FillAmount < 0.001f)
                return;

            var rect = GetPixelAdjustedRect();
            var outer = DataUtility.GetOuterUV(activeSprite);
            var padding = DataUtility.GetPadding(activeSprite);

            if (!hasBorder)
            {
                var size = activeSprite.rect.size;

                var spriteW = Mathf.RoundToInt(size.x);
                var spriteH = Mathf.RoundToInt(size.y);

                var vertices = new Vector4(
                    rect.x + rect.width * (padding.x / spriteW),
                    rect.y + rect.height * (padding.y / spriteH),
                    rect.x + rect.width * ((spriteW - padding.z) / spriteW),
                    rect.y + rect.height * ((spriteH - padding.w) / spriteH));

                GenerateFilledSprite(vh, vertices, outer, m_FillAmount);
                return;
            }

            var inner = DataUtility.GetInnerUV(activeSprite);
            var border = GetAdjustedBorders(activeSprite.border / pixelsPerUnit, rect);

            padding = padding / pixelsPerUnit;

            sSlicedVertexArray[0] = new Vector2(padding.x, padding.y);
            sSlicedVertexArray[3] = new Vector2(rect.width - padding.z, rect.height - padding.w);

            sSlicedVertexArray[1].x = border.x;
            sSlicedVertexArray[1].y = border.y;

            sSlicedVertexArray[2].x = rect.width - border.z;
            sSlicedVertexArray[2].y = rect.height - border.w;

            for(int i = 0; i < 4; ++i)
            {
                sSlicedVertexArray[i].x += rect.x;
                sSlicedVertexArray[i].y += rect.y;
            }

            sSlicedUVsArray[0] = new Vector2(outer.x, outer.y);
            sSlicedUVsArray[1] = new Vector2(inner.x, inner.y);
            sSlicedUVsArray[2] = new Vector2(inner.z, inner.w);
            sSlicedUVsArray[3] = new Vector2(outer.z, outer.w);

            float rectStartPos;
            float oneOverTotalSize;
            if (m_FillDirection == FillDirection.Left || m_FillDirection == FillDirection.Right)
            {
                rectStartPos = sSlicedVertexArray[0].x;

                var totalSize = sSlicedVertexArray[3].x - sSlicedVertexArray[0].x;
                oneOverTotalSize = totalSize > 0f ? 1f / totalSize : 1f;
            }
            else
            {
                rectStartPos = sSlicedVertexArray[0].y;

                var totalSize = sSlicedVertexArray[3].y - sSlicedVertexArray[0].y;
                oneOverTotalSize = totalSize > 0f ? 1f / totalSize : 1f;
            }

            for(int x = 0; x < 3; ++x)
            {
                var x2 = x + 1;

                for(int y = 0; y < 3; ++y)
                {
                    if (!m_FillCenter && x == 1 && y == 1)
                        continue;

                    var y2 = y + 1;

                    float sliceStart, sliceEnd;
                    switch (m_FillDirection)
                    {
                        case FillDirection.Right:
                            sliceStart = (sSlicedVertexArray[x].x - rectStartPos) * oneOverTotalSize;
                            sliceEnd = (sSlicedVertexArray[x2].x - rectStartPos) * oneOverTotalSize;
                            break;
                        case FillDirection.Up:
                            sliceStart = (sSlicedVertexArray[y].y - rectStartPos) * oneOverTotalSize;
                            sliceEnd = (sSlicedVertexArray[y2].y - rectStartPos) * oneOverTotalSize;
                            break;
                        case FillDirection.Left:
                            sliceStart = 1f - (sSlicedVertexArray[x2].x - rectStartPos) * oneOverTotalSize;
                            sliceEnd = 1f - (sSlicedVertexArray[x].x - rectStartPos) * oneOverTotalSize;
                            break;
                        case FillDirection.Down:
                            sliceStart = 1f - (sSlicedVertexArray[y2].y - rectStartPos) * oneOverTotalSize;
                            sliceEnd = 1f - (sSlicedVertexArray[y].y - rectStartPos) * oneOverTotalSize;
                            break;
                        default:
                            sliceStart = sliceEnd = 0f;
                            break;
                    }

                    if (sliceStart >= m_FillAmount)
                        continue;

                    var vertices = new Vector4(sSlicedVertexArray[x].x, sSlicedVertexArray[y].y, sSlicedVertexArray[x2].x, sSlicedVertexArray[y2].y);
                    var uvs = new Vector4(sSlicedUVsArray[x].x, sSlicedUVsArray[y].y, sSlicedUVsArray[x2].x, sSlicedUVsArray[y2].y);
                    var fillAmount = (m_FillAmount - sliceStart) / (sliceEnd - sliceStart);

                    GenerateFilledSprite(vh, vertices, uvs, fillAmount);
                }
            }
        }

        private Vector4 GetAdjustedBorders(Vector4 border, Rect adjustedRect)
        {
            var originalRect = rectTransform.rect;

            for(int axis = 0; axis <= 1; ++axis)
            {
                float borderScaleRatio;

                if (originalRect.size[axis] != 0)
                {
                    borderScaleRatio = adjustedRect.size[axis] / originalRect.size[axis];
                    border[axis] *= borderScaleRatio;
                    border[axis + 2] *= borderScaleRatio;
                }

                var combinedBorders = border[axis] + border[axis + 2];
                if (adjustedRect.size[axis] < combinedBorders && combinedBorders != 0)
                {
                    borderScaleRatio = adjustedRect.size[axis] / combinedBorders;
                    border[axis] *= borderScaleRatio;
                    border[axis + 2] *= borderScaleRatio;
                }
            }

            return border;
        }

        private void GenerateFilledSprite(VertexHelper vh, Vector4 vertices, Vector4 uvs, float fillAmount)
        {
            var uvLeft = uvs.x;
            var uvBottom = uvs.y;
            var uvRight = uvs.z;
            var uvTop = uvs.w;

            if (fillAmount < 1f)
            {
                if (m_FillDirection == FillDirection.Left || m_FillDirection == FillDirection.Right)
                {
                    if (m_FillDirection == FillDirection.Left)
                    {
                        vertices.x = vertices.z - (vertices.z - vertices.x) * fillAmount;
                        uvLeft = uvRight - (uvRight - uvLeft) * fillAmount;
                    }
                    else
                    {
                        vertices.z = vertices.x + (vertices.z - vertices.x) * fillAmount;
                        uvRight = uvLeft + (uvRight - uvLeft) * fillAmount;
                    }
                }
                else
                {
                    if (m_FillDirection == FillDirection.Down)
                    {
                        vertices.y = vertices.w - (vertices.w - vertices.y) * fillAmount;
                        uvBottom = uvTop - (uvTop - uvBottom) * fillAmount;
                    }
                    else
                    {
                        vertices.w = vertices.y + (vertices.w - vertices.y) * fillAmount;
                        uvTop = uvBottom + (uvTop - uvBottom) * fillAmount;
                    }
                }
            }

            sVertexArray[0] = new Vector3(vertices.x, vertices.y);
            sVertexArray[1] = new Vector3(vertices.x, vertices.w);
            sVertexArray[2] = new Vector3(vertices.z, vertices.w);
            sVertexArray[3] = new Vector3(vertices.z, vertices.y);

            sUVsArray[0] = new Vector2(uvLeft, uvBottom);
            sUVsArray[1] = new Vector2(uvLeft, uvTop);
            sUVsArray[2] = new Vector2(uvRight, uvTop);
            sUVsArray[3] = new Vector2(uvRight, uvBottom);

            var startIndex = vh.currentVertCount;

            for(int i = 0; i < 4; ++i)
                vh.AddVert(sVertexArray[i], color, sUVsArray[i]);

            vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            vh.AddTriangle(startIndex + 2, startIndex + 3, startIndex);
        }

        void ILayoutElement.CalculateLayoutInputHorizontal() { }

        void ILayoutElement.CalculateLayoutInputVertical() { }

        bool ICanvasRaycastFilter.IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (alphaHitTestMinimumThreshold <= 0)
                return true;

            if (alphaHitTestMinimumThreshold > 1)
                return false;

            if (activeSprite == null)
                return true;

            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out local))
                return false;

            var rect = GetPixelAdjustedRect();

            local.x += rectTransform.pivot.x * rect.width;
            local.y += rectTransform.pivot.y * rect.height;

            var spriteRect = activeSprite.rect;
            var border = activeSprite.border;
            var adjustedBorder = GetAdjustedBorders(border / pixelsPerUnit, rect);

            for(int i = 0; i < 2; ++i)
            {
                if (local[i] <= adjustedBorder[i])
                    continue;

                if (rect.size[i] - local[i] <= adjustedBorder[i + 2])
                {
                    local[i] -= rect.size[i] - spriteRect.size[i];
                    continue;
                }

                var lerp = Mathf.InverseLerp(adjustedBorder[i], rect.size[i] - adjustedBorder[i + 2], local[i]);
                local[i] = Mathf.Lerp(border[i], spriteRect.size[i] - border[i + 2], lerp);
            }

            var textureRect = activeSprite.textureRect;
            var normalized = new Vector2(local.x / textureRect.width, local.y / textureRect.height);

            var x = Mathf.Lerp(textureRect.x, textureRect.xMax, normalized.x) / activeSprite.texture.width;
            var y = Mathf.Lerp(textureRect.y, textureRect.yMax, normalized.y) / activeSprite.texture.height;

            switch (m_FillDirection)
            {
                case FillDirection.Right:
                    if (x > m_FillAmount)
                        return false;
                    break;
                case FillDirection.Left:
                    if (1f - x > m_FillAmount)
                        return false;
                    break;
                case FillDirection.Up:
                    if (y > m_FillAmount)
                        return false;
                    break;
                case FillDirection.Down:
                    if (1f - y > m_FillAmount)
                        return false;
                    break;
            }

            try
            {
                return activeSprite.texture.GetPixelBilinear(x, y).a >= alphaHitTestMinimumThreshold;
            }
            catch (UnityException e)
            {
                Log.Error($"[{name}] Using alphaHitTestMinimumThreshold greater than 0 on Image whose sprite"
                    + " texture cannot be read. " + e.Message
                    + " Also make sure to disable sprite packing for this sprite.");
                return true;
            }
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            m_FillAmount = Mathf.Clamp01(m_FillAmount);
        }

        private void TrackImage()
        {
            if (activeSprite == null || activeSprite.texture != null)
                return;

            if (!s_AtlasRegisteredCallbackAdded)
            {
                SpriteAtlasManager.atlasRegistered += RebuildTrackedImages;
                s_AtlasRegisteredCallbackAdded = true;
            }

            sTrackedTexturelessImageList.Add(this);
            m_Tracked = true;
        }

        private void UnTrackImage()
        {
            sTrackedTexturelessImageList.Remove(this);
            m_Tracked = false;
        }

        private static void RebuildTrackedImages(SpriteAtlas spriteAtlas)
        {
            for(int i = sTrackedTexturelessImageList.Count - 1; i >= 0; --i)
            {
                var image = sTrackedTexturelessImageList[i];
                if (spriteAtlas.CanBindTo(image.activeSprite))
                {
                    image.SetAllDirty();
                    sTrackedTexturelessImageList.RemoveAt(i);
                }
            }
        }

        public enum FillDirection { Right = 0, Left = 1, Up = 2, Down = 3 }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            m_PixelsPerUnitMultiplier = Mathf.Max(0.01f, m_PixelsPerUnitMultiplier);
        }

#endif
    }
}

#if UNITY_EDITOR
namespace Game.UI
{
    [UnityEditor.CustomEditor(typeof(SlicedFilledImage)), UnityEditor.CanEditMultipleObjects]
    public class SlicedFilledImageEditor : UnityEditor.Editor
    {
        private UnityEditor.SerializedProperty spriteProp, colorProp;

        private GUIContent spriteLabel;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            UnityEditor.EditorGUILayout.PropertyField(spriteProp, spriteLabel);
            UnityEditor.EditorGUILayout.PropertyField(colorProp);
            DrawPropertiesExcluding(serializedObject, "m_Script", "m_Sprite", "m_Color", "m_OnCullStateChanged");

            serializedObject.ApplyModifiedProperties();
        }

        private void OnEnable()
        {
            spriteProp = serializedObject.FindProperty("m_Sprite");
            colorProp = serializedObject.FindProperty("m_Color");
            spriteLabel = new GUIContent("Source Image");
        }
    }
}
#endif

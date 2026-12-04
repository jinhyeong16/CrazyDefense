using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using Game.Utility;

namespace Game.UIFramework
{
    public enum PlanePanAxisType
    {
        Vertical,
        Horizontal,

        Plane,
    }

    public enum PlaneMetricAxisType
    {
        Horizontal,
        Vertical,
    }

    public enum PlaneOriginType
    {
        TopLeft,
        TopCenter,
        TopRight,
        MiddleLeft,
        MiddleCenter,
        MiddleRight,
        BottomLeft,
        BottomCenter,
        BottomRight,
    }

    [RequireComponent(typeof(RectTransform))]
    public class RecyclablePlane : UIBehaviour 
        , IBeginDragHandler 
        , IDragHandler 
        , IEndDragHandler 
        , IScrollHandler
    {
        private Canvas _canvas;

        [SerializeField] private RectTransform _viewport;

        [SerializeField] private RectTransform _content;

        [Header("Pan")]
        [SerializeField] private PlanePanAxisType _panAxis = PlanePanAxisType.Plane;

        [SerializeField] private bool _inertia = true;

        [SerializeField] private float _inertiaDamping = 8f;

        [SerializeField] private float _wheelSensitivity = 40f;

        [Header("Grid Metric")]
        [SerializeField] private PlaneOriginType _origin = PlaneOriginType.TopLeft;

        [SerializeField] private PlaneMetricAxisType _metricAxis = PlaneMetricAxisType.Horizontal;

        [FormerlySerializedAs("_lineCount")]
        [SerializeField] private int _divisionCount = 6;

        [SerializeField] private float _cellAspect = 1f;

        [SerializeField] private RectOffset _padding = new RectOffset();

        [SerializeField] private Vector2 _spacing;

        [Header("Recycling")]
        [SerializeField] private float _cullMargin = 120f;

        [SerializeField] private int _minPoolCount = 8;

        [SerializeField] private int _bucketCells = 4;

        private IRecyclablePlaneDataSource _dataSource;

        private GameObject _activePrefab;

        private Dictionary<int, IRecyclableItem> _idActiveCellDict = new();

        private Queue<IRecyclableItem> _cellPoolQueue = new();

        private List<int> _recycleBufferList = new();

        private List<ItemRect> _rectList = new();

        private Dictionary<long, List<int>> _idBucketDict = new();

        private HashSet<int> _visibleBufferSet = new();

        private int _itemCount;

        private bool _isInitialized;

        private bool _reloadPending;

        private bool _hasSnapped;

        private Vector2 _cellSize;

        private Vector2 _planeSize;

        private float _bucketSize = 1f;

        private Vector2 _velocity;

        private bool _dragging;

        private TweenHandle _inertiaTween;

        private float _inertiaElapsed;

        public event Action OnLayoutChanged;

        public RectTransform Content => _content;

        public int DivisionCount => Mathf.Max(1, _divisionCount);

        public Vector2 CellSize => _cellSize;

        public Vector2 CellStep => _cellSize + _spacing;

        public void Initialize(IRecyclablePlaneDataSource dataSource, GameObject cellPrefab)
        {
            var prefab = cellPrefab;
            if (prefab == null || prefab.GetComponent<IRecyclableItem>() == null)
            {
                Log.Error($"[RecyclablePlane] IRecyclableItem 을 구현한 셀 프리팹이 필요합니다. ({name})");
                return;
            }
            _dataSource = dataSource;

            if (_canvas == null)
            {
                _canvas = GetComponentInParent<Canvas>();
            }
            VerifyContentParent();
            if (_activePrefab != prefab)
            {
                DestroyAllCells();
                _activePrefab = prefab;
            }
            _isInitialized = true;
            _hasSnapped = false;

            WarmUpPool();
            Reload();
        }

        public void Reload()
        {
            _reloadPending = false;
            if (_isInitialized == false || _dataSource == null)
            {
                return;
            }

            _itemCount = _dataSource.GetItemCount();
            ResolveCellSize();
            BuildItemRects();
            BuildBuckets();
            RecycleAllCells();
            ResizeContent();

            if (_hasSnapped == false)
            {
                _hasSnapped = true;
                SnapToOrigin();
            }
            else
            {
                ClampPan();
                UpdateVisibleCells();
            }

            OnLayoutChanged?.Invoke();
        }

        public bool TryGetCellRect(int index, out Vector2 center, out Vector2 size)
        {
            center = Vector2.zero;
            size = Vector2.zero;
            if (index < 0 || index >= _rectList.Count)
            {
                return false;
            }
            center = _rectList[index].Center;
            size = _rectList[index].Size;
            return true;
        }

        public void SnapToOrigin()
        {
            var slack = Slack();
            SetPan(new Vector2(
                (0.5f - OriginX) * 2f * slack.x,
                (OriginY - 0.5f) * 2f * slack.y));
        }

        public void SetPan(Vector2 offset)
        {
            _velocity = Vector2.zero;
            _content.anchoredPosition = offset;
            ClampPan();
            UpdateVisibleCells();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (_isInitialized == false)
            {
                return;
            }
            _reloadPending = true;
        }

        private void LateUpdate()
        {
            if (_reloadPending == false)
            {
                return;
            }
            Reload();
        }

        private void VerifyContentParent()
        {
            if (_content.IsChildOf(_viewport) == false)
            {
                Log.Error($"[RecyclablePlane] Content 가 Viewport 자손이 아닙니다 — 클리핑이 걸리지 않습니다. ({name})");
            }
        }

        private struct ItemRect
        {
            public Vector2 Center;
            public Vector2 Size;
        }

        #region 격자 환산

        private float OriginX => ((int)_origin % 3) * 0.5f;

        private float OriginY => ((int)_origin / 3) * 0.5f;

        private void ResolveCellSize()
        {
            var viewVec2 = _viewport.rect.size;
            var divisions = Mathf.Max(1, _divisionCount);
            var aspect = _cellAspect > 0f ? _cellAspect : 1f;

            if (_metricAxis == PlaneMetricAxisType.Horizontal)
            {
                var usable = Mathf.Max(0f, viewVec2.x - _padding.left - _padding.right);
                var width = (usable - _spacing.x * (divisions - 1)) / divisions;
                _cellSize = new Vector2(width, width * aspect);
                return;
            }

            var usableHeight = Mathf.Max(0f, viewVec2.y - _padding.top - _padding.bottom);
            var height = (usableHeight - _spacing.y * (divisions - 1)) / divisions;
            _cellSize = new Vector2(height / aspect, height);
        }

        private void ExpandToOrigin(ref float min, ref float max, float frac)
        {
            min = Mathf.Min(min, 0f);
            max = Mathf.Max(max, 0f);
            if (frac <= 0f || frac >= 1f)
            {
                return;
            }
            var half = Mathf.Max(-min, max);
            min = -half;
            max = half;
        }

        private void FitToView(ref float min, ref float max, float view, float frac)
        {
            var deficit = view - (max - min);
            if (deficit <= 0f)
            {
                return;
            }
            min -= deficit * frac;
            max += deficit * (1f - frac);
        }

        private void CellRect(Vector2 cell, Vector2Int span, out Vector2 center, out Vector2 size)
        {
            var spanX = Mathf.Max(1, span.x);
            var spanY = Mathf.Max(1, span.y);
            size = new Vector2(
                spanX * _cellSize.x + (spanX - 1) * _spacing.x,
                spanY * _cellSize.y + (spanY - 1) * _spacing.y);

            center = new Vector2(
                cell.x * (_cellSize.x + _spacing.x),
                -cell.y * (_cellSize.y + _spacing.y));
        }

        private void BuildItemRects()
        {
            _rectList.Clear();
            if (_itemCount <= 0)
            {
                _planeSize = _viewport.rect.size;
                return;
            }

            var minX = float.MaxValue;
            var maxX = float.MinValue;
            var minY = float.MaxValue;
            var maxY = float.MinValue;

            for(int index = 0; index < _itemCount; ++index)
            {
                _dataSource.GetItemCell(index, out var cell, out var span);
                CellRect(cell, span, out var center, out var size);
                if (size.x <= 0f)
                {
                    size.x = _cellSize.x;
                }
                if (size.y <= 0f)
                {
                    size.y = _cellSize.y;
                }

                _rectList.Add(new ItemRect { Center = center, Size = size });

                minX = Mathf.Min(minX, center.x - size.x * 0.5f);
                maxX = Mathf.Max(maxX, center.x + size.x * 0.5f);
                minY = Mathf.Min(minY, center.y - size.y * 0.5f);
                maxY = Mathf.Max(maxY, center.y + size.y * 0.5f);
            }

            minX -= _padding.left;
            maxX += _padding.right;
            minY -= _padding.bottom;
            maxY += _padding.top;

            ExpandToOrigin(ref minX, ref maxX, OriginX);
            ExpandToOrigin(ref minY, ref maxY, 1f - OriginY);

            var view = _viewport.rect.size;
            FitToView(ref minX, ref maxX, view.x, OriginX);
            FitToView(ref minY, ref maxY, view.y, 1f - OriginY);

            var boxCenter = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            for(int index = 0; index < _rectList.Count; ++index)
            {
                var rect = _rectList[index];
                rect.Center -= boxCenter;
                _rectList[index] = rect;
            }

            _planeSize = new Vector2(maxX - minX, maxY - minY);
        }

        #endregion

        #region 이동

        void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
        {
            _dragging = true;
            _velocity = Vector2.zero;
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            Move(LocalDelta(eventData), true);
        }

        void IEndDragHandler.OnEndDrag(PointerEventData eventData)
        {
            _dragging = false;
            if (_inertia == false)
            {
                _velocity = Vector2.zero;
                return;
            }
            StartInertia();
        }

        void IScrollHandler.OnScroll(PointerEventData eventData)
        {
            var wheel = eventData.scrollDelta * _wheelSensitivity;
            Move(new Vector2(-wheel.x, -wheel.y), false);
        }

        private Vector2 LocalDelta(PointerEventData eventData)
        {
            var camera = EventCamera();
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _viewport, eventData.position, camera, out var now) == false
                || RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _viewport, eventData.position - eventData.delta, camera, out var before) == false)
            {
                return Vector2.zero;
            }
            return now - before;
        }

        private Camera EventCamera()
        {
            if (_canvas == null)
            {
                return null;
            }
            var root = _canvas.rootCanvas != null ? _canvas.rootCanvas : _canvas;
            return root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        }

        private void Move(Vector2 delta, bool trackVelocity)
        {
            if (delta == Vector2.zero)
            {
                return;
            }
            if (_panAxis == PlanePanAxisType.Vertical)
            {
                delta.x = 0f;
            }
            else if (_panAxis == PlanePanAxisType.Horizontal)
            {
                delta.y = 0f;
            }

            _content.anchoredPosition += delta;
            ClampPan();
            if (trackVelocity)
            {
                _velocity = delta / Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            }
            UpdateVisibleCells();
        }

        private void StartInertia()
        {
            StopInertia();
            if (_velocity == Vector2.zero)
            {
                return;
            }
            _inertiaElapsed = 0f;
            _inertiaTween = Tween.Loop(TickInertia).SetLink(this);
        }

        private void StopInertia()
        {
            _inertiaTween?.Kill();
            _inertiaTween = null;
        }

        private void TickInertia(float elapsed)
        {
            var dt = elapsed - _inertiaElapsed;
            _inertiaElapsed = elapsed;

            if (_isInitialized == false || _dragging || _velocity == Vector2.zero)
            {
                StopInertia();
                return;
            }
            _content.anchoredPosition += _velocity * dt;
            _velocity *= Mathf.Exp(-_inertiaDamping * dt);
            if (_velocity.sqrMagnitude < 1f)
            {
                _velocity = Vector2.zero;
            }
            ClampPan();
            UpdateVisibleCells();
        }

        private void ClampPan()
        {
            var slack = Slack();
            var position = _content.anchoredPosition;
            position.x = Mathf.Clamp(position.x, -slack.x, slack.x);
            position.y = Mathf.Clamp(position.y, -slack.y, slack.y);
            _content.anchoredPosition = position;
        }

        private Vector2 Slack()
        {
            var view = _viewport.rect.size;
            return new Vector2(
                Mathf.Max(0f, (_planeSize.x - view.x) * 0.5f),
                Mathf.Max(0f, (_planeSize.y - view.y) * 0.5f));
        }

        private void ResizeContent()
        {
            _content.anchorMin = Vector2.zero;
            _content.anchorMax = Vector2.one;
            _content.pivot = new Vector2(0.5f, 0.5f);
            var view = _viewport.rect.size;
            _content.sizeDelta = new Vector2(
                Mathf.Max(0f, _planeSize.x - view.x),
                Mathf.Max(0f, _planeSize.y - view.y));
        }

        #endregion

        #region 컬링·풀링

        private long BucketKey(int x, int y)
        {
            return ((long)x << 32) ^ (uint)y;
        }

        private void BuildBuckets()
        {
            _idBucketDict.Clear();
            var step = CellStep;
            _bucketSize = Mathf.Max(1f, Mathf.Max(step.x, step.y) * Mathf.Max(1, _bucketCells));

            for(int index = 0; index < _rectList.Count; ++index)
            {
                var rect = _rectList[index];
                var x0 = Mathf.FloorToInt((rect.Center.x - rect.Size.x * 0.5f) / _bucketSize);
                var x1 = Mathf.FloorToInt((rect.Center.x + rect.Size.x * 0.5f) / _bucketSize);
                var y0 = Mathf.FloorToInt((rect.Center.y - rect.Size.y * 0.5f) / _bucketSize);
                var y1 = Mathf.FloorToInt((rect.Center.y + rect.Size.y * 0.5f) / _bucketSize);

                for(int x = x0; x <= x1; ++x)
                {
                    for(int y = y0; y <= y1; ++y)
                    {
                        var key = BucketKey(x, y);
                        if (_idBucketDict.TryGetValue(key, out var list) == false)
                        {
                            list = new List<int>(4);
                            _idBucketDict.Add(key, list);
                        }
                        list.Add(index);
                    }
                }
            }
        }

        private void UpdateVisibleCells()
        {
            if (_isInitialized == false || _dataSource == null)
            {
                return;
            }

            var window = VisibleWindow();
            _visibleBufferSet.Clear();

            var x0 = Mathf.FloorToInt(window.xMin / _bucketSize);
            var x1 = Mathf.FloorToInt(window.xMax / _bucketSize);
            var y0 = Mathf.FloorToInt(window.yMin / _bucketSize);
            var y1 = Mathf.FloorToInt(window.yMax / _bucketSize);

            for(int x = x0; x <= x1; ++x)
            {
                for(int y = y0; y <= y1; ++y)
                {
                    if (_idBucketDict.TryGetValue(BucketKey(x, y), out var list) == false)
                    {
                        continue;
                    }
                    for(int i = 0; i < list.Count; ++i)
                    {
                        var index = list[i];
                        if (Intersects(_rectList[index], window))
                        {
                            _visibleBufferSet.Add(index);
                        }
                    }
                }
            }

            _recycleBufferList.Clear();
            foreach (var pair in _idActiveCellDict)
            {
                if (_visibleBufferSet.Contains(pair.Key) == false)
                {
                    _recycleBufferList.Add(pair.Key);
                }
            }
            for(int i = 0; i < _recycleBufferList.Count; ++i)
            {
                RecycleCell(_recycleBufferList[i]);
            }

            foreach (var index in _visibleBufferSet)
            {
                if (_idActiveCellDict.ContainsKey(index) == false)
                {
                    SpawnCell(index);
                }
            }
        }

        private Rect VisibleWindow()
        {
            var viewVec2 = _viewport.rect.size;
            var contentAnchorVec2 = _content.anchoredPosition;
            var width = viewVec2.x + _cullMargin * 2f;
            var height = viewVec2.y + _cullMargin * 2f;
            return new Rect(-contentAnchorVec2.x - width * 0.5f, -contentAnchorVec2.y - height * 0.5f, width, height);
        }

        private bool Intersects(ItemRect rect, Rect window)
        {
            var halfW = Mathf.Max(rect.Size.x, 1f) * 0.5f;
            var halfH = Mathf.Max(rect.Size.y, 1f) * 0.5f;
            return rect.Center.x + halfW >= window.xMin && rect.Center.x - halfW <= window.xMax
                && rect.Center.y + halfH >= window.yMin && rect.Center.y - halfH <= window.yMax;
        }

        private void SpawnCell(int index)
        {
            var cell = _cellPoolQueue.Count > 0 ? _cellPoolQueue.Dequeue() : CreateCell();
            if (cell == null)
                return;
            
            _idActiveCellDict[index] = cell;
            cell.RectTransform.gameObject.SetActive(true);
            ApplyLayout(cell, index);
            _dataSource.CreateCell(cell, index);
        }

        private void ApplyLayout(IRecyclableItem cell, int index)
        {
            var item = _rectList[index];
            var rect = cell.RectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = item.Size;
            rect.anchoredPosition = item.Center;
        }

        private void RecycleCell(int index)
        {
            if (_idActiveCellDict.TryGetValue(index, out var cell) == false)
            {
                return;
            }
            _idActiveCellDict.Remove(index);
            cell.RectTransform.gameObject.SetActive(false);
            _cellPoolQueue.Enqueue(cell);
        }

        private void RecycleAllCells()
        {
            _recycleBufferList.Clear();
            foreach (var pair in _idActiveCellDict)
            {
                _recycleBufferList.Add(pair.Key);
            }
            for(int i = 0; i < _recycleBufferList.Count; ++i)
            {
                RecycleCell(_recycleBufferList[i]);
            }
        }

        private void WarmUpPool()
        {
            while (_cellPoolQueue.Count + _idActiveCellDict.Count < _minPoolCount)
            {
                var cell = CreateCell();
                if (cell == null)
                {
                    return;
                }
                cell.RectTransform.gameObject.SetActive(false);
                _cellPoolQueue.Enqueue(cell);
            }
        }

        private IRecyclableItem CreateCell()
        {
            if (_activePrefab == null)
            {
                return null;
            }
            var instance = Instantiate(_activePrefab, _content);
            instance.SetActive(true);
            var cell = instance.GetComponent<IRecyclableItem>();
            if (cell == null)
            {
                Log.Error($"[RecyclablePlane] 셀 프리팹에 IRecyclableItem 이 없습니다. ({_activePrefab.name})");
                Destroy(instance);
                return null;
            }
            return cell;
        }

        private void DestroyAllCells()
        {
            foreach (var pair in _idActiveCellDict)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value.RectTransform.gameObject);
                }
            }
            _idActiveCellDict.Clear();
            while (_cellPoolQueue.Count > 0)
            {
                var cell = _cellPoolQueue.Dequeue();
                if (cell != null)
                {
                    Destroy(cell.RectTransform.gameObject);
                }
            }
        }

        #endregion

#if UNITY_EDITOR

        public Vector2 PreviewCellSize()
        {
            ResolveCellSize();
            return _cellSize;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            _padding ??= new RectOffset();
            _divisionCount = Mathf.Max(1, _divisionCount);
            _bucketCells = Mathf.Max(1, _bucketCells);
            if (_cellAspect <= 0f)
            {
                _cellAspect = 1f;
            }
        }
#endif
    }
}

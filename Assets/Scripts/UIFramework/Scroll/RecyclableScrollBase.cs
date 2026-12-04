using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UIFramework
{
    public enum CellSizeModeType
    {
        Free,
        Static,
        Variable
    }

    public enum ScrollAxisType
    {
        Vertical,
        Horizontal,
    }

    public abstract class RecyclableScrollBase : ScrollRect, IRecyclableScrollView
    {
        [SerializeField] private ScrollAxisType _scrollAxis = ScrollAxisType.Vertical;

        [SerializeField] private CellSizeModeType _cellSizeMode = CellSizeModeType.Free;

        [SerializeField] private GameObject _cellPrefab;

        [SerializeField] private Vector2 _cellSize;

        [SerializeField] private RectOffset _padding = new RectOffset();

        [SerializeField] private Vector2 _spacing;

        [SerializeField] private TextAnchor _childAlignment = TextAnchor.UpperLeft;

        [SerializeField] private bool _reverseArrangement;

        [SerializeField] private bool _reverseCrossArrangement;

        [SerializeField] private int _minPoolCount = 5;

        [SerializeField] private int _offscreenBuffer = 1;

        private RectTransform _viewportRect;

        private GameObject _activePrefab;

        private IRecyclableScrollDataSource _dataSource;

        private IRecyclableVariableDataSource _variableSource;

        private Dictionary<int, IRecyclableItem> _idActiveCellDict = new();

        private Queue<IRecyclableItem> _cellPoolQueue = new();

        private List<int> _recycleIndexBufferList = new();

        private List<float> _lineStartList = new();

        private List<float> _lineLengthList = new();

        private int _itemCount;

        private bool _isInitialized;

        private bool _reloadPending;

        private int _visibleFirst = -1;

        private int _visibleLast = -1;

        private float _contentLength;

        private int _crossCount = 1;

        private float _cellCross;

        private float _crossSpan;

        public ScrollAxisType ScrollAxis => _scrollAxis;

        public GameObject CellPrefab => _cellPrefab;

        protected bool IsVertical => _scrollAxis == ScrollAxisType.Vertical;

        protected Vector2 CellSizeSetting => _cellSize;

        protected CellSizeModeType CellSizeMode => _cellSizeMode;

        protected float MainSpacing => IsVertical ? _spacing.y : _spacing.x;

        protected float CrossSpacing => IsVertical ? _spacing.x : _spacing.y;

        private bool IsCrossFilled => _cellSizeMode != CellSizeModeType.Free;

        private bool IsVariable => _cellSizeMode == CellSizeModeType.Variable;

        private float CellLength => IsVertical ? _cellSize.y : _cellSize.x;

        private float CellCrossSetting => IsVertical ? _cellSize.x : _cellSize.y;

        private float Step => CellLength + MainSpacing;

        private float StartPad => IsVertical ? _padding.top : _padding.left;

        private float EndPad => IsVertical ? _padding.bottom : _padding.right;

        private float NearPad => IsVertical ? _padding.left : _padding.top;

        private float FarPad => IsVertical ? _padding.right : _padding.bottom;

        private int LineCount => _crossCount > 0 ? (_itemCount + _crossCount - 1) / _crossCount : 0;

        public void Initialize(IRecyclableScrollDataSource dataSource, GameObject cellPrefab = null)
        {
            var prefab = cellPrefab != null ? cellPrefab : _cellPrefab;
            if (prefab == null || prefab.GetComponent<IRecyclableItem>() == null)
            {
                Log.Error($"[RecyclableScrollView] IRecyclableItem을 구현한 셀 프리팹이 필요합니다. ({name})");
                return;
            }

            _variableSource = dataSource as IRecyclableVariableDataSource;
            if (IsVariable && _variableSource == null)
            {
                Log.Error($"[RecyclableScrollView] Variable 은 IRecyclableVariableDataSource 를 요구합니다. ({name})");
                return;
            }

            _dataSource = dataSource;

            if (!_isInitialized)
            {
                SetupScrollView();
                _isInitialized = true;
            }

            if (_activePrefab != prefab)
            {
                DestroyAllCells();
                _activePrefab = prefab;
            }

            WarmUpPool();
            Reload();
        }

        public void Reload()
        {
            _reloadPending = false;
            if (!_isInitialized || _dataSource == null)
                return;

            _itemCount = _dataSource.GetItemCount();
            ResolveCrossMetrics();
            RebuildSlotMetrics();
            RecycleAllCells();
            InvalidateVisibleRange();
            ResizeContent();
            ClampContentPosition();
            UpdateVisibleCells();
        }

        public void RefreshVisibleCells()
        {
            foreach (var pair in _idActiveCellDict)
                _dataSource.CreateCell(pair.Value, pair.Key);
        }

        public void ScrollToIndex(int index)
        {
            if (!_isInitialized || _itemCount == 0)
                return;

            index = Mathf.Clamp(index, 0, _itemCount - 1);
            ApplyScrollOffset(SlotStart(SlotOf(index) / _crossCount));
        }

        public void ScrollToIndexCentered(int index)
        {
            if (!_isInitialized || _itemCount == 0)
                return;

            index = Mathf.Clamp(index, 0, _itemCount - 1);
            var line = SlotOf(index) / _crossCount;
            var viewportLength = IsVertical ? _viewportRect.rect.height : _viewportRect.rect.width;
            ApplyScrollOffset(SlotStart(line) + (SlotLength(line) - viewportLength) * 0.5f);
        }

        private void ApplyScrollOffset(float offset)
        {
            offset = Mathf.Clamp(offset, 0f, MaxScrollOffset());

            StopMovement();
            content.anchoredPosition = IsVertical
                ? new Vector2(content.anchoredPosition.x, offset)
                : new Vector2(-offset, content.anchoredPosition.y);

            UpdateVisibleCells();
        }

        protected virtual int ResolveCrossCount(float usableCross) => 1;

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (Application.isPlaying)
            {
                if (_isInitialized)
                {
                    _reloadPending = true;
                }
                return;
            }

#if UNITY_EDITOR
            ScheduleEditorRefresh();
#endif
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (_reloadPending == false)
                return;

            Reload();
        }

        protected override void OnDestroy()
        {
            onValueChanged.RemoveListener(OnScrollValueChanged);
            base.OnDestroy();
        }

        private int SlotOf(int index) => _reverseArrangement ? _itemCount - 1 - index : index;

        private int IndexOfSlot(int slot) => _reverseArrangement ? _itemCount - 1 - slot : slot;

        private float MainAlign
        {
            get
            {
                if (IsVertical)
                {
                    if (_childAlignment <= TextAnchor.UpperRight) return 0f;
                    return _childAlignment <= TextAnchor.MiddleRight ? 0.5f : 1f;
                }
                var column = (int)_childAlignment % 3;
                return column == 0 ? 0f : column == 1 ? 0.5f : 1f;
            }
        }

        private float CrossAlign
        {
            get
            {
                if (IsVertical)
                {
                    var column = (int)_childAlignment % 3;
                    return column == 0 ? 0f : column == 1 ? 0.5f : 1f;
                }
                if (_childAlignment <= TextAnchor.UpperRight) return 0f;
                return _childAlignment <= TextAnchor.MiddleRight ? 0.5f : 1f;
            }
        }

        private float MainAlignOffset()
        {
            if (_viewportRect == null)
            {
                return 0f;
            }
            var viewportLength = IsVertical ? _viewportRect.rect.height : _viewportRect.rect.width;
            return Mathf.Max(0f, viewportLength - _contentLength) * MainAlign;
        }

        private int ItemsInLine(int line)
        {
            var remain = _itemCount - line * _crossCount;
            return Mathf.Clamp(remain, 1, _crossCount);
        }

        private void SetupScrollView()
        {
            EnsureViewportRect();
            ApplyScrollAxis();
            ApplyContentAnchor();
            onValueChanged.AddListener(OnScrollValueChanged);
        }

        private void EnsureViewportRect()
        {
            _viewportRect = viewport != null ? viewport : (RectTransform)transform;
        }

        private bool ApplyScrollAxis()
        {
            var wantHorizontal = IsVertical == false;
            if (horizontal == wantHorizontal && vertical == IsVertical)
                return false;

            horizontal = wantHorizontal;
            vertical = IsVertical;
            return true;
        }

        private bool ApplyContentAnchor()
        {
            if (content == null)
                return false;

            var min = IsVertical ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            var max = IsVertical ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            var pivot = IsVertical ? new Vector2(0.5f, 1f) : new Vector2(0f, 0.5f);

            if (content.anchorMin == min && content.anchorMax == max && content.pivot == pivot)
                return false;

            content.anchorMin = min;
            content.anchorMax = max;
            content.pivot = pivot;
            return true;
        }

        private void OnScrollValueChanged(Vector2 _)
        {
            UpdateVisibleCells();
        }

        private void WarmUpPool()
        {
            while (_cellPoolQueue.Count + _idActiveCellDict.Count < _minPoolCount)
            {
                var cell = CreateCell();
                cell.RectTransform.gameObject.SetActive(false);
                _cellPoolQueue.Enqueue(cell);
            }
        }

        private void ResolveCrossMetrics()
        {
            EnsureViewportRect();
            var span = content != null ? content : _viewportRect;
            _crossSpan = span != null
                ? (IsVertical ? span.rect.width : span.rect.height)
                : 0f;

            var usable = Mathf.Max(0f, _crossSpan - NearPad - FarPad);
            _crossCount = Mathf.Max(1, ResolveCrossCount(usable));

            if (IsCrossFilled)
            {
                _cellCross = Mathf.Max(0f, (usable - CrossSpacing * (_crossCount - 1)) / _crossCount);
                return;
            }

            var setting = CellCrossSetting;
            _cellCross = setting > 0f ? setting : usable;
        }

        private void RebuildSlotMetrics()
        {
            var lines = LineCount;

            if (IsVariable == false)
            {
                _contentLength = lines > 0
                    ? StartPad + lines * CellLength + (lines - 1) * MainSpacing + EndPad
                    : 0f;
                return;
            }

            _lineStartList.Clear();
            _lineLengthList.Clear();

            var cursor = StartPad;
            for(int line = 0; line < lines; ++line)
            {
                var length = MeasureLine(line);
                _lineStartList.Add(cursor);
                _lineLengthList.Add(length);
                cursor += length + MainSpacing;
            }

            _contentLength = lines > 0 ? cursor - MainSpacing + EndPad : 0f;
        }

        private float MeasureLine(int line)
        {
            var length = 0f;
            var items = ItemsInLine(line);
            for(int column = 0; column < items; ++column)
            {
                length = Mathf.Max(length, MeasureSlot(line * _crossCount + column));
            }

            return length;
        }

        private float MeasureSlot(int slot)
        {
#if UNITY_EDITOR
            if (Application.isPlaying == false)
            {
                return EditorChildLength(slot);
            }
#endif
            return Mathf.Max(0f, _variableSource.GetCellLength(IndexOfSlot(slot)));
        }

        private float SlotStart(int line)
        {
            if (IsVariable == false)
            {
                return StartPad + Mathf.Max(0, line) * Step;
            }

            return _lineStartList.Count > 0
                ? _lineStartList[Mathf.Clamp(line, 0, _lineStartList.Count - 1)]
                : StartPad;
        }

        private float SlotLength(int line)
        {
            if (IsVariable == false)
            {
                return CellLength;
            }

            return _lineLengthList.Count > 0
                ? _lineLengthList[Mathf.Clamp(line, 0, _lineLengthList.Count - 1)]
                : 0f;
        }

        private bool ResizeContent()
        {
            var sizeDelta = content.sizeDelta;
            if (IsVertical)
                sizeDelta.y = _contentLength;
            else
                sizeDelta.x = _contentLength;

            if (content.sizeDelta == sizeDelta)
                return false;

            content.sizeDelta = sizeDelta;
            return true;
        }

        private void ClampContentPosition()
        {
            var max = MaxScrollOffset();
            var position = content.anchoredPosition;

            if (IsVertical)
                position.y = Mathf.Clamp(position.y, 0f, max);
            else
                position.x = Mathf.Clamp(position.x, -max, 0f);

            content.anchoredPosition = position;
        }

        private float MaxScrollOffset()
        {
            var contentLength = IsVertical ? content.sizeDelta.y : content.sizeDelta.x;
            var viewportLength = IsVertical ? _viewportRect.rect.height : _viewportRect.rect.width;
            return Mathf.Max(0f, contentLength - viewportLength);
        }

        private float CurrentScrollOffset()
        {
            return IsVertical ? content.anchoredPosition.y : -content.anchoredPosition.x;
        }

        private void UpdateVisibleCells()
        {
            if (_itemCount == 0)
                return;

            CalculateVisibleRange(out var first, out var last);
            if (first == _visibleFirst && last == _visibleLast)
                return;

            _visibleFirst = first;
            _visibleLast = last;
            RecycleOutOfRangeCells(first, last);

            for(int index = first; index <= last; ++index)
            {
                if (_idActiveCellDict.ContainsKey(index))
                    continue;

                var cell = GetCellFromPool();
                PositionCell(cell, index);
                _dataSource.CreateCell(cell, index);
                _idActiveCellDict.Add(index, cell);
            }
        }

        private void CalculateVisibleRange(out int first, out int last)
        {
            var offset = CurrentScrollOffset();
            var viewportLength = IsVertical ? _viewportRect.rect.height : _viewportRect.rect.width;

            var firstLine = LineAt(offset) - _offscreenBuffer;
            var lastLine = LineAt(offset + viewportLength) + _offscreenBuffer;

            var firstSlot = Mathf.Clamp(firstLine * _crossCount, 0, _itemCount - 1);
            var lastSlot = Mathf.Clamp((lastLine + 1) * _crossCount - 1, 0, _itemCount - 1);

            if (_reverseArrangement)
            {
                first = _itemCount - 1 - lastSlot;
                last = _itemCount - 1 - firstSlot;
            }
            else
            {
                first = firstSlot;
                last = lastSlot;
            }
        }

        private int LineAt(float offset)
        {
            var lines = LineCount;
            if (lines <= 0)
            {
                return 0;
            }

            if (IsVariable)
            {
                var low = 0;
                var high = Mathf.Min(lines, _lineStartList.Count) - 1;
                while (low < high)
                {
                    var mid = (low + high + 1) / 2;
                    if (_lineStartList[mid] <= offset)
                    {
                        low = mid;
                    }
                    else
                    {
                        high = mid - 1;
                    }
                }

                return Mathf.Max(0, low);
            }

            var step = Step;
            var line = step > 0f ? Mathf.FloorToInt((offset - StartPad) / step) : 0;
            return Mathf.Clamp(line, 0, lines - 1);
        }

        private void RecycleOutOfRangeCells(int first, int last)
        {
            _recycleIndexBufferList.Clear();

            foreach (var pair in _idActiveCellDict)
            {
                if (pair.Key < first || pair.Key > last)
                    _recycleIndexBufferList.Add(pair.Key);
            }

            foreach (var index in _recycleIndexBufferList)
            {
                ReturnCellToPool(_idActiveCellDict[index]);
                _idActiveCellDict.Remove(index);
            }
        }

        private void InvalidateVisibleRange()
        {
            _visibleFirst = -1;
            _visibleLast = -1;
        }

        private void RecycleAllCells()
        {
            foreach (var pair in _idActiveCellDict)
                ReturnCellToPool(pair.Value);
            _idActiveCellDict.Clear();
        }

        private void DestroyAllCells()
        {
            foreach (var pair in _idActiveCellDict)
                Destroy(pair.Value.RectTransform.gameObject);
            _idActiveCellDict.Clear();

            while (_cellPoolQueue.Count > 0)
                Destroy(_cellPoolQueue.Dequeue().RectTransform.gameObject);
        }

        private IRecyclableItem CreateCell()
        {
            var instance = Instantiate(_activePrefab, content);

            instance.SetActive(true);
            var cell = instance.GetComponent<IRecyclableItem>();
            SetupCellAnchor(cell.RectTransform);
            return cell;
        }

        private IRecyclableItem GetCellFromPool()
        {
            if (_cellPoolQueue.Count > 0)
            {
                var cell = _cellPoolQueue.Dequeue();
                cell.RectTransform.gameObject.SetActive(true);
                return cell;
            }

            return CreateCell();
        }

        private void ReturnCellToPool(IRecyclableItem cell)
        {
            cell.RectTransform.gameObject.SetActive(false);
            _cellPoolQueue.Enqueue(cell);
        }

        private bool SetupCellAnchor(RectTransform rect)
        {
            var anchor = new Vector2(0f, 1f);
            if (rect.anchorMin == anchor && rect.anchorMax == anchor)
                return false;

            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            return true;
        }

        private void PositionCell(IRecyclableItem cell, int index)
        {
            var slot = SlotOf(index);
            var line = slot / _crossCount;
            LayoutCellRect(cell.RectTransform, slot % _crossCount, ItemsInLine(line), SlotLength(line), SlotStart(line));
        }

        private bool LayoutCellRect(RectTransform rect, int column, int itemsInLine, float cellLength, float mainOffset)
        {
            ComputeCellRect(column, itemsInLine, cellLength, mainOffset, out var corner, out var size);

            var position = new Vector2(
                corner.x + size.x * rect.pivot.x,
                -corner.y - size.y * (1f - rect.pivot.y));

            if (rect.sizeDelta == size && rect.anchoredPosition == position)
                return false;

            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return true;
        }

        private void ComputeCellRect(int column, int itemsInLine, float cellLength, float mainOffset,
            out Vector2 corner, out Vector2 size)
        {
            var main = mainOffset + MainAlignOffset();
            var usable = Mathf.Max(0f, _crossSpan - NearPad - FarPad);
            var lineCross = itemsInLine * _cellCross + (itemsInLine - 1) * CrossSpacing;
            var placed = _reverseCrossArrangement ? itemsInLine - 1 - column : column;
            var cross = NearPad + (usable - lineCross) * CrossAlign + placed * (_cellCross + CrossSpacing);

            if (IsVertical)
            {
                size = new Vector2(_cellCross, cellLength);
                corner = new Vector2(cross, main);
            }
            else
            {
                size = new Vector2(cellLength, _cellCross);
                corner = new Vector2(main, cross);
            }
        }

#if UNITY_EDITOR
        private bool _previewing;

        private List<RectTransform> _editorChildList = new();

        protected override void OnEnable()
        {
            base.OnEnable();
            if (Application.isPlaying)
                return;

            UnityEditor.EditorApplication.hierarchyChanged += ScheduleEditorRefresh;
            ScheduleEditorRefresh();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            UnityEditor.EditorApplication.hierarchyChanged -= ScheduleEditorRefresh;
            UnityEditor.EditorApplication.delayCall -= RunEditorRefresh;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            _padding ??= new RectOffset();
            ScheduleEditorRefresh();
        }

        public void RefreshEditorPreview()
        {
            if (Application.isPlaying || _previewing || content == null || _cellPrefab == null
                || gameObject.scene.IsValid() == false)
                return;

            _previewing = true;

            var changed = ApplyScrollAxis();
            changed |= ApplyContentAnchor();

            CollectEditorChildren();
            _itemCount = _editorChildList.Count;
            ResolveCrossMetrics();
            RebuildSlotMetrics();
            changed |= ResizeContent();

            for(int visual = 0; visual < _editorChildList.Count; ++visual)
            {
                var child = _editorChildList[visual];
                var slot = SlotOf(visual);
                var line = slot / _crossCount;
                changed |= SetupCellAnchor(child);
                changed |= LayoutCellRect(child, slot % _crossCount, ItemsInLine(line), SlotLength(line), SlotStart(line));
            }

            _previewing = false;

            if (changed == false)
                return;

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneView.RepaintAll();
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        }

        private void ScheduleEditorRefresh()
        {
            UnityEditor.EditorApplication.delayCall -= RunEditorRefresh;
            UnityEditor.EditorApplication.delayCall += RunEditorRefresh;
        }

        private void RunEditorRefresh()
        {
            if (this == null)
                return;

            if (Application.isPlaying)
            {
                if (_isInitialized)
                {
                    Reload();
                }
                return;
            }

            RefreshEditorPreview();
        }

        private void CollectEditorChildren()
        {
            _editorChildList.Clear();
            for(int i = 0; i < content.childCount; ++i)
            {
                var child = content.GetChild(i) as RectTransform;
                if (child != null && child.gameObject.activeSelf)
                    _editorChildList.Add(child);
            }
        }

        private float EditorChildLength(int slot)
        {
            var visual = IndexOfSlot(slot);
            if (visual < 0 || visual >= _editorChildList.Count)
            {
                return 0f;
            }

            var rect = _editorChildList[visual].rect;
            return IsVertical ? rect.height : rect.width;
        }

#endif
    }
}

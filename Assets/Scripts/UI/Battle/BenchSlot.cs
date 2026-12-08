using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Battle;
using Game.UIFramework;

using Game.Core;
using Game.DataLoader;
namespace Game.UI
{
    public class BenchSlot : BaseComponent, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public static readonly PrefabAuto<BenchSlot> Auto = PrefabAuto.Get<BenchSlot>("UI/Components/BenchSlot");

        [SerializeField] private Image _frame;
        [SerializeField] private Image _icon;
        [SerializeField] private SlicedFilledImage _healthFill;
        [SerializeField] private GameObject _healthRoot;
        [SerializeField] private GameObject _selectMark;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Color _emptyColor = Color.gray;

        private BattleUnit _unit;

        public event Action<BenchSlot> Clicked;
        public event Action<BenchSlot, PointerEventData> DragMoved;
        public event Action<BenchSlot, PointerEventData> DragEnded;

        public int Index { get; set; }
        public BattleUnit Unit => _unit;

        public void SetUnit(BattleUnit unit, bool isSelected)
        {
            _unit = unit;
            _icon.gameObject.SetActive(unit != null);
            _healthRoot.SetActive(unit != null);
            _selectMark.SetActive(unit != null && isSelected);
            _group.alpha = 1f;
            if (unit == null)
            {
                _frame.color = _emptyColor;
                return;
            }
            _frame.color = HeroHelper.GetGradeColor(unit.Hero);
            _icon.sprite = BattleHelper.GetHeroSprite(unit.Hero);
            _healthFill.fillAmount = (float)(unit.Health / unit.MaxHealth);
        }

        void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
        {
            if (_unit == null || eventData.dragging)
            {
                return;
            }
            Clicked?.Invoke(this);
        }

        void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
        {
            if (_unit == null)
            {
                return;
            }
            _group.alpha = Config.BenchSlotDragAlpha;
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            if (_unit == null)
            {
                return;
            }
            DragMoved?.Invoke(this, eventData);
        }

        void IEndDragHandler.OnEndDrag(PointerEventData eventData)
        {
            if (_unit == null)
            {
                return;
            }
            _group.alpha = 1f;
            DragEnded?.Invoke(this, eventData);
        }
    }
}

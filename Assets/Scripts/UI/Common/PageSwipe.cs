using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.UI
{
    public class PageSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private PagePager _pager;

        public void OnBeginDrag(PointerEventData eventData)
        {
        }

        public void OnDrag(PointerEventData eventData)
        {
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _pager.OnEndDrag(eventData);
        }
    }
}

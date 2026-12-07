using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.UI
{
    // 세로 스크롤처럼 드래그를 먼저 받는 자리에 붙여, 끝난 드래그를 PagePager 에 넘긴다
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

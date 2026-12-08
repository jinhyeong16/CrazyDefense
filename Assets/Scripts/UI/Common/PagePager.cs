using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.UI
{
    // 가로로 이어 붙인 쪽을 좌우로 밀거나 탭을 눌러 넘긴다
    public class PagePager : BaseComponent, IEndDragHandler, IBeginDragHandler, IDragHandler
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        [SerializeField] private RectTransform _pages;
        [SerializeField] private Button[] _tabButtonArray;
        [SerializeField] private Image[] _dotArray;
        [SerializeField] private Sprite _tabOnSprite;
        [SerializeField] private Sprite _tabOffSprite;
        [SerializeField] private Color _dotOnColor = Color.white;
        [SerializeField] private Color _dotOffColor = new Color(1f, 1f, 1f, 0.3f);

        private int _page;

        public int Page => _page;
        public bool IsLocked { get; set; }

        public void SetPage(int page, bool isInstant)
        {
            _page = Mathf.Clamp(page, 0, _tabButtonArray.Length - 1);
            var to = -_page * ((RectTransform)CachedTransform).rect.width;
            Tween.Kill(this);
            if (isInstant)
            {
                SetX(to);
            }
            else
            {
                Tween.Value(_pages.anchoredPosition.x, to, Config.PagerSlideSeconds, SetX).SetEase(EaseType.OutQuad).SetLink(this);
            }
            for(int i = 0; i < _tabButtonArray.Length; ++i)
            {
                _tabButtonArray[i].image.sprite = i == _page ? _tabOnSprite : _tabOffSprite;
                _dotArray[i].color = i == _page ? _dotOnColor : _dotOffColor;
            }
        }

        // 안쪽 스크롤이 드래그를 먼저 받아도 PageSwipe 가 여기로 넘겨 준다
        public void OnEndDrag(PointerEventData eventData)
        {
            var delta = eventData.position - eventData.pressPosition;
            if (IsLocked || Mathf.Abs(delta.x) < Config.PagerSwipeDistance || Mathf.Abs(delta.x) < Mathf.Abs(delta.y))
            {
                return;
            }
            SetPage(delta.x < 0f ? _page + 1 : _page - 1, false);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
        }

        public void OnDrag(PointerEventData eventData)
        {
        }

        protected override void Awake()
        {
            base.Awake();
            for(int i = 0; i < _tabButtonArray.Length; ++i)
            {
                var page = i;
                _tabButtonArray[i].onClick.AddListener(() => SetPage(page, false));
            }
        }

        private void SetX(float x)
        {
            _pages.anchoredPosition = new Vector2(x, 0f);
        }
    }
}

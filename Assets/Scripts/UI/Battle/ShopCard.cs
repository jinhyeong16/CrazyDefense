using System;
using TMPro;
using UnityEngine;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class ShopCard : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        [SerializeField] private GameObject _content;
        [SerializeField] private IconTile _tile;
        [SerializeField] private RectTransform _priceRect;
        [SerializeField] private TextMeshProUGUI _priceText;
        [SerializeField] private Color _affordColor = Color.white;
        [SerializeField] private Color _shortColor = Color.red;

        private Vector2 _priceOrigin;

        public event Action<ShopCard> Clicked;

        public HeroData Hero => _tile.Hero;

        public void Set(HeroData hero, int price, bool canAfford, bool isLocked)
        {
            Tween.Kill(_priceRect);
            _priceRect.anchoredPosition = _priceOrigin;
            _content.SetActive(true);
            _tile.SetHero(hero);
            _tile.SetState(false, false, isLocked);
            _priceText.text = price.ToString();
            _priceText.color = canAfford ? _affordColor : _shortColor;
        }

        public void SetSold()
        {
            Tween.Kill(_priceRect);
            _content.SetActive(false);
        }

        public void ShakePrice()
        {
            Tween.Kill(_priceRect);
            Tween.Play(Config.ShopPriceShakeSeconds, HandleShake).SetLink(_priceRect);
        }

        protected override void Awake()
        {
            base.Awake();
            _priceOrigin = _priceRect.anchoredPosition;
            _tile.Clicked += HandleTileClicked;
        }

        private void HandleShake(float progress)
        {
            var offset = Mathf.Sin(progress * Config.ShopPriceShakeCount * Mathf.PI * 2f) * Config.ShopPriceShakeDistance * (1f - progress);
            _priceRect.anchoredPosition = _priceOrigin + new Vector2(offset, 0f);
        }

        private void HandleTileClicked(IconTile tile)
        {
            Clicked?.Invoke(this);
        }
    }
}

using System;
using UnityEngine;
using Game.UIFramework;

namespace Game.UI
{
    public class ShopPanel : BaseComponent
    {
        [SerializeField] private ShopCard[] _cardArray;

        public event Action<int> CardClicked;

        public int CardCount => _cardArray.Length;

        public ShopCard GetCard(int index)
        {
            return _cardArray[index];
        }

        protected override void Awake()
        {
            base.Awake();
            for(int i = 0; i < _cardArray.Length; ++i)
            {
                var index = i;
                _cardArray[i].Clicked += card => CardClicked?.Invoke(index);
            }
        }
    }
}

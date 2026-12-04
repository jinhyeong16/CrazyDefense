using System;
using System.Collections.Generic;
using UnityEngine;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class RouletteReel : BaseComponent
    {
        public static readonly PrefabAuto<RouletteReel> Auto = PrefabAuto.Get<RouletteReel>("UI/Components/RouletteReel");

        private const int VisibleCount = 3;

        [SerializeField] private RectTransform _strip;
        [SerializeField] private GameObject _lastMark;
        [SerializeField] private float _pitch = 178f;
        [SerializeField] private float _backOvershoot = 1.4f;
        [SerializeField] private float _crawlPower = 4.2f;
        [SerializeField] private float _anticipationDistance = 120f;
        [SerializeField] private float _anticipationEndRate = 0.1f;
        [SerializeField] private float _blurStartRate = 0.1f;
        [SerializeField] private float _blurEndRate = 0.6f;
        [SerializeField] private float _slamRate = 0.8f;
        [SerializeField] private float _landSeconds = 0.28f;
        [SerializeField] private float _landDistance = 32f;
        [SerializeField] private float _landSquash = 0.96f;

        private RouletteCellItem[] _itemArray = new RouletteCellItem[VisibleCount + 2];
        private List<Sprite> _spriteList = new List<Sprite>(48);
        private Sprite[] _restArray = new Sprite[VisibleCount];
        private float _seconds;
        private float _elapsed;
        private float _total;
        private int _leadCount;
        private bool _isCrawl;

        public bool IsSpinning { get; private set; }

        public RouletteCellItem GetRow(int row)
        {
            return _itemArray[row];
        }

        protected override void Awake()
        {
            base.Awake();
            for(int i = 0; i < _itemArray.Length; ++i)
            {
                _itemArray[i] = RouletteCellItem.Auto.CreateForUI(_strip);
            }
        }

        public void Show(Sprite[] spriteArray)
        {
            Tween.Kill(this);
            IsSpinning = false;
            _strip.anchoredPosition = Vector2.zero;
            _strip.localScale = Vector3.one;
            _lastMark.SetActive(false);
            Array.Copy(spriteArray, _restArray, VisibleCount);
            Rest();
        }

        public void Spin(Sprite[] finalArray, Func<Sprite> rollFiller, int fillCount, float seconds, bool isCrawl)
        {
            _total = (fillCount + VisibleCount) * _pitch;
            var overshoot = isCrawl ? 0f : 4f * _backOvershoot * _backOvershoot * _backOvershoot / (27f * (_backOvershoot + 1f) * (_backOvershoot + 1f));
            _leadCount = 1 + Mathf.CeilToInt(_total * overshoot / _pitch);

            _spriteList.Clear();
            for(int i = 0; i < _leadCount; ++i)
            {
                _spriteList.Add(rollFiller());
            }
            _spriteList.AddRange(finalArray);
            for(int i = 0; i < fillCount; ++i)
            {
                _spriteList.Add(rollFiller());
            }
            _spriteList.AddRange(_restArray);
            _spriteList.Add(rollFiller());
            Array.Copy(finalArray, _restArray, VisibleCount);

            _seconds = seconds;
            _elapsed = 0f;
            _isCrawl = isCrawl;
            IsSpinning = true;
            _lastMark.SetActive(isCrawl);
            Layout(0f, false);
        }

        public void Slam()
        {
            if (IsSpinning && _isCrawl == false && _elapsed < _seconds * _slamRate)
            {
                _elapsed = _seconds * _slamRate;
            }
        }

        public bool Tick(float deltaTime)
        {
            if (IsSpinning == false)
            {
                return false;
            }

            _elapsed += deltaTime;
            var rate = Mathf.Min(1f, _elapsed / _seconds);
            if (rate >= 1f)
            {
                IsSpinning = false;
                _lastMark.SetActive(false);
                Rest();
                Tween.Value(1f, 0f, _landSeconds, HandleLand).SetEase(EaseType.OutBack).SetLink(this);
                return true;
            }

            var eased = _isCrawl ? 1f - Mathf.Pow(1f - rate, _crawlPower) : Back(rate);
            var anticipation = _anticipationDistance * Mathf.Sin(Mathf.Min(1f, rate / _anticipationEndRate) * Mathf.PI);
            Layout(_total * eased - anticipation, rate > _blurStartRate && rate < _blurEndRate);
            return false;
        }

        private float Back(float rate)
        {
            var value = rate - 1f;
            return 1f + (_backOvershoot + 1f) * value * value * value + _backOvershoot * value * value;
        }

        private void Layout(float position, bool isBlur)
        {
            var offset = _leadCount * _pitch + _total - position;
            var first = Mathf.FloorToInt(offset / _pitch);
            for(int i = 0; i < _itemArray.Length; ++i)
            {
                var index = first + i;
                var item = _itemArray[i];
                var isInside = index >= 0 && index < _spriteList.Count;
                item.gameObject.SetActive(isInside);
                if (isInside == false)
                {
                    continue;
                }
                item.SetSymbol(_spriteList[index]);
                item.SetBlur(isBlur);
                item.RectTransform.anchoredPosition = new Vector2(0f, offset - index * _pitch - _pitch * 0.5f);
            }
        }

        private void Rest()
        {
            for(int i = 0; i < _itemArray.Length; ++i)
            {
                var item = _itemArray[i];
                item.gameObject.SetActive(i < VisibleCount);
                if (i >= VisibleCount)
                {
                    continue;
                }
                item.SetSymbol(_restArray[i]);
                item.SetBlur(false);
                item.RectTransform.anchoredPosition = new Vector2(0f, -i * _pitch - _pitch * 0.5f);
            }
        }

        private void HandleLand(float rate)
        {
            _strip.anchoredPosition = new Vector2(0f, -_landDistance * rate);
            _strip.localScale = new Vector3(1f, Mathf.LerpUnclamped(1f, _landSquash, rate), 1f);
        }
    }
}

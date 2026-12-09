using System;
using System.Collections.Generic;
using UnityEngine;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.UI
{
    public class RouletteReel : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public static readonly PrefabAuto<RouletteReel> Auto = PrefabAuto.Get<RouletteReel>("UI/Components/RouletteReel");

        private const int VisibleCount = 3;

        [SerializeField] private RectTransform _strip;
        [SerializeField] private GameObject _lastMark;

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
            _total = (fillCount + VisibleCount) * Config.RouletteReelPitch;
            var overshoot = isCrawl ? 0f : 4f * Config.RouletteReelBackOvershoot * Config.RouletteReelBackOvershoot * Config.RouletteReelBackOvershoot / (27f * (Config.RouletteReelBackOvershoot + 1f) * (Config.RouletteReelBackOvershoot + 1f));
            _leadCount = 1 + Mathf.CeilToInt(_total * overshoot / Config.RouletteReelPitch);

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
            if (IsSpinning == false)
            {
                return;
            }
            if (_isCrawl)
            {
                _elapsed = _seconds;
                return;
            }
            if (_elapsed < _seconds * Config.RouletteReelSlamRate)
            {
                _elapsed = _seconds * Config.RouletteReelSlamRate;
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
                Tween.Value(1f, 0f, Config.RouletteReelLandSeconds, HandleLand).SetEase(EaseType.OutBack).SetLink(this);
                return true;
            }

            var eased = _isCrawl ? 1f - Mathf.Pow(1f - rate, Config.RouletteReelCrawlPower) : Back(rate);
            var anticipation = Config.RouletteReelAnticipationDistance * Mathf.Sin(Mathf.Min(1f, rate / Config.RouletteReelAnticipationEndRate) * Mathf.PI);
            Layout(_total * eased - anticipation, rate > Config.RouletteReelBlurStartRate && rate < Config.RouletteReelBlurEndRate);
            return false;
        }

        private float Back(float rate)
        {
            var value = rate - 1f;
            return 1f + (Config.RouletteReelBackOvershoot + 1f) * value * value * value + Config.RouletteReelBackOvershoot * value * value;
        }

        private void Layout(float position, bool isBlur)
        {
            var offset = _leadCount * Config.RouletteReelPitch + _total - position;
            var first = Mathf.FloorToInt(offset / Config.RouletteReelPitch);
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
                item.RectTransform.anchoredPosition = new Vector2(0f, offset - index * Config.RouletteReelPitch - Config.RouletteReelPitch * 0.5f);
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
                item.RectTransform.anchoredPosition = new Vector2(0f, -i * Config.RouletteReelPitch - Config.RouletteReelPitch * 0.5f);
            }
        }

        private void HandleLand(float rate)
        {
            _strip.anchoredPosition = new Vector2(0f, -Config.RouletteReelLandDistance * rate);
            _strip.localScale = new Vector3(1f, Mathf.LerpUnclamped(1f, Config.RouletteReelLandSquash, rate), 1f);
        }
    }
}

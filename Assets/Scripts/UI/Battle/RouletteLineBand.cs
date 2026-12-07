using UnityEngine;
using UnityEngine.UI;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    /// <summary>당첨선을 가로(금색), 세로(하늘색), 대각(분홍) 띠로 칸 위에 깐다.</summary>
    public class RouletteLineBand : BaseComponent
    {
        public static readonly PrefabAuto<RouletteLineBand> Auto = PrefabAuto.Get<RouletteLineBand>("UI/Components/RouletteLineBand");

        [SerializeField] private Image _image;
        [SerializeField] private Sprite _horizontalSprite;
        [SerializeField] private Sprite _verticalSprite;
        [SerializeField] private Sprite _diagonalSprite;
        [SerializeField] private float _thickness = 84f;
        [SerializeField] private float _padding = 80f;
        [SerializeField] private float _popSeconds = 0.32f;
        [SerializeField] private float _pulseSeconds = 0.5f;
        [SerializeField] private float _pulseAlpha = 0.78f;

        public float Length { get; private set; }
        public float Thickness => _thickness;
        public float AngleDegree { get; private set; }
        public Vector2 Center { get; private set; }

        public void Show(Vector2 from, Vector2 to, RouletteLineType type)
        {
            _image.sprite = GetSprite(type);
            var delta = to - from;
            Length = delta.magnitude + _padding * 2f;
            Center = (from + to) * 0.5f;
            AngleDegree = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            RectTransform.anchoredPosition = Center;
            RectTransform.sizeDelta = new Vector2(Length, _thickness);
            RectTransform.localRotation = Quaternion.Euler(0f, 0f, AngleDegree);
            Tween.Kill(this);
            Tween.Value(0f, 1f, _popSeconds, HandlePop).SetEase(EaseType.OutBack).SetLink(this).SetOnComplete(HandlePopped);
        }

        private Sprite GetSprite(RouletteLineType type)
        {
            switch (type)
            {
                case RouletteLineType.Vertical: return _verticalSprite;
                case RouletteLineType.Diagonal: return _diagonalSprite;
                default: return _horizontalSprite;
            }
        }

        private void HandlePop(float rate)
        {
            RectTransform.localScale = new Vector3(Mathf.Clamp01(rate * 1.4f), rate, 1f);
            _image.canvasRenderer.SetAlpha(Mathf.Clamp01(rate * 2f));
        }

        private void HandlePopped()
        {
            RectTransform.localScale = Vector3.one;
            Tween.Loop(HandlePulse).SetLink(this);
        }

        private void HandlePulse(float elapsed)
        {
            _image.canvasRenderer.SetAlpha(Mathf.Lerp(1f, _pulseAlpha, Mathf.PingPong(elapsed / _pulseSeconds, 1f)));
        }
    }
}

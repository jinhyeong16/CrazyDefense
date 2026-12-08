using UnityEngine;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.UI
{
    // 버튼 위를 비스듬한 빛줄기가 훑고 지나가길 되풀이한다. 같은 칸의 Mask 그림 모양 안에서만 보인다
    public class ShineEffect : MonoBehaviour
    {
        // 빛줄기를 위아래로 넉넉히 늘려 기울여도 모서리가 비지 않게 한다
        private const float LengthPadding = 400f;

        [SerializeField] private RectTransform _streak;

        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        private void OnEnable()
        {
            _streak.gameObject.SetActive(false);
            Tween.Delay(Config.ButtonShineStartDelay, Sweep).SetLink(this);
        }

        private void OnDisable()
        {
            Tween.Kill(this);
        }

        private void Sweep()
        {
            var rect = ((RectTransform)transform).rect;
            var tilt = Config.ButtonShineTilt * Mathf.Deg2Rad;
            var cos = Mathf.Max(Mathf.Abs(Mathf.Cos(tilt)), 0.5f);
            var footprint = Config.ButtonShineWidth * cos + rect.height * Mathf.Abs(Mathf.Sin(tilt)) / cos;
            var travel = (rect.width + footprint) * 0.5f;
            _streak.anchorMin = new Vector2(0.5f, 0f);
            _streak.anchorMax = new Vector2(0.5f, 1f);
            _streak.sizeDelta = new Vector2(Config.ButtonShineWidth, LengthPadding);
            _streak.localRotation = Quaternion.Euler(0f, 0f, Config.ButtonShineTilt);
            _streak.anchoredPosition = new Vector2(-travel, 0f);
            _streak.gameObject.SetActive(true);
            Tween.Value(0f, 1f, Config.ButtonShineSeconds, t => _streak.anchoredPosition = new Vector2(Mathf.Lerp(-travel, travel, t), 0f))
                .SetLink(this).SetOnComplete(HandleSwept);
        }

        private void HandleSwept()
        {
            _streak.gameObject.SetActive(false);
            Tween.Delay(Config.ButtonShineWaitSeconds, Sweep).SetLink(this);
        }
    }
}

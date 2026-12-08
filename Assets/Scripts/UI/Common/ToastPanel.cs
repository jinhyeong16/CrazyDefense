using TMPro;
using UnityEngine;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class ToastPanel : BaseComponent
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TextMeshProUGUI _text;

        public void Show(string text, float holdSeconds, float fadeSeconds)
        {
            Tween.Kill(_group);
            Tween.Kill(_text);
            _text.text = text;
            gameObject.SetActive(true);
            _group.alpha = 1f;
            PopHelper.Play(CachedTransform, Vector3.one);
            if (fadeSeconds <= 0f)
            {
                return;
            }
            if (holdSeconds > 0f)
            {
                Tween.Delay(holdSeconds, () => Fade(fadeSeconds)).SetLink(_group);
                return;
            }
            Fade(fadeSeconds);
        }

        public void Pulse(float scale, float seconds)
        {
            Tween.Kill(CachedTransform);
            Tween.Value(scale, 1f, seconds, value => CachedTransform.localScale = Vector3.one * value).SetEase(EaseType.OutQuad).SetLink(CachedTransform);
        }

        public void Fade(float seconds)
        {
            Tween.Kill(_group);
            Tween.Fade(_group, 0f, seconds).SetEase(EaseType.InQuad).SetLink(_group).SetOnComplete(Hide);
        }

        public void Hide()
        {
            Tween.Kill(_group);
            Tween.Kill(CachedTransform);
            _group.alpha = 0f;
            gameObject.SetActive(false);
        }
    }
}

using UnityEngine;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.World
{
    public class LevelUpFx : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public const string Path = "World/Effect/fx_levelup";

        [SerializeField] private SpriteRenderer _pillar;
        [SerializeField] private SpriteRenderer _ring;
        [SerializeField] private SpriteRenderer _sparkle;
        [SerializeField] private SpriteRenderer _chevron;

        public System.Action OnReleased { get; set; }

        private Color _color;
        private Vector2 _pillarSize;

        public void Play(Transform parent, Vector3 worldPosition)
        {
            CachedTransform.SetParent(parent, false);
            CachedTransform.position = worldPosition;
            CachedTransform.localScale = Vector3.one;
            _color = HeroHelper.ParseColor(Config.LevelUpColor);
            _pillarSize = _pillar.sprite.bounds.size * Config.LevelUpPillarScale;
            gameObject.SetActive(true);
            Apply(0f);
            Tween.Play(Config.LevelUpSeconds, Apply).SetScaled().SetLink(this).SetOnComplete(Finish);
        }

        private void Finish()
        {
            var released = OnReleased;
            OnReleased = null;
            released?.Invoke();
            PrefabLoader.Release(this);
        }

        private void Apply(float t)
        {
            var grow = 1f - Mathf.Pow(1f - Mathf.Min(1f, t * 3f), 2f);
            _pillar.transform.localPosition = new Vector3(0f, _pillarSize.y * grow * 0.5f, 0f);
            _pillar.transform.localScale = new Vector3(Config.LevelUpPillarScale, Config.LevelUpPillarScale * grow, 1f);
            SetAlpha(_pillar, 1f - t * t);

            var ringScale = Config.LevelUpRingScale * (0.4f + 0.9f * t);
            _ring.transform.localScale = new Vector3(ringScale, ringScale * BattleWorld.TiltRate, 1f);
            SetAlpha(_ring, 1f - t);

            var sparkleScale = Config.LevelUpSparkleScale * (1f + 0.4f * Mathf.Sin(t * Mathf.PI * 4f));
            _sparkle.transform.localPosition = new Vector3(0f, _pillarSize.y * 0.3f + Config.LevelUpRise * t, 0f);
            _sparkle.transform.localScale = Vector3.one * sparkleScale;
            SetAlpha(_sparkle, Mathf.Sin(t * Mathf.PI));

            _chevron.transform.localPosition = new Vector3(0f, _pillarSize.y * 0.45f + Config.LevelUpRise * t, 0f);
            _chevron.transform.localScale = Vector3.one * Config.LevelUpChevronScale;
            SetAlpha(_chevron, Mathf.Clamp01(t * 6f) * (1f - t));
        }

        private void SetAlpha(SpriteRenderer renderer, float alpha)
        {
            renderer.color = new Color(_color.r, _color.g, _color.b, _color.a * Mathf.Clamp01(alpha));
        }
    }
}

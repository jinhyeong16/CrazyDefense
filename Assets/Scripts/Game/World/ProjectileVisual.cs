using TMPro;
using UnityEngine;
using Game.Battle;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.World
{
    public class ProjectileVisual : BaseComponent
    {
        public const string Path = "World/ProjectileVisual";

        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private float _size = 16f;
        [SerializeField] private TrailRenderer _trail;
        [SerializeField] private float _trailWidthRate = 0.45f;

        private BattleProjectile _projectile;

        public bool IsDone => _projectile.IsDone;
        public double X => _projectile.X;
        public double Y => _projectile.Y;
        public string SplashEffectPath => _projectile.Style != null ? _projectile.Style.HitEffectPath : _projectile.Data.ProjectileType == ProjectileType.Sphere ? EffectHelper.WorldHitMagic : EffectHelper.WorldExplosion;
        public float SplashRadius => _projectile.IsEnemy ? 0f : _projectile.IsMythic ? _projectile.Data.MythicSplashRadius : _projectile.Data.SplashRadius;

        public void Bind(BattleProjectile projectile)
        {
            _projectile = projectile;
            var sprite = BattleHelper.GetSprite(string.IsNullOrEmpty(projectile.Style?.ProjectileIconPath) ? projectile.Data.IconPath : projectile.Style.ProjectileIconPath);
            _renderer.sprite = sprite;
            CachedTransform.localScale = Vector3.one * (_size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            Tick();
            _trail.widthMultiplier = CachedTransform.parent.lossyScale.x * _size * _trailWidthRate;
            _trail.Clear();
        }

        public void Tick()
        {
            CachedTransform.localPosition = new Vector3((float)_projectile.X, -(float)_projectile.Y, 0f);
            var angle = Mathf.Atan2(-(float)_projectile.DirectionY, (float)_projectile.DirectionX) * Mathf.Rad2Deg;
            CachedTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}

using TMPro;
using UnityEngine;
using Game.Battle;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.World
{
    public class ProjectileVisual : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public const string Path = "World/ProjectileVisual";

        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private TrailRenderer _trail;
        [SerializeField] private TrailRenderer _fuseTrail;

        private BattleProjectile _projectile;
        private double _startX;
        private double _startY;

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
            CachedTransform.localScale = Vector3.one * (Config.ProjectileSize / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            _startX = projectile.X;
            _startY = projectile.Y;
            var style = projectile.Style;
            var trailAlphaRate = style == null ? 1f : style.TrailAlphaRate;
            var trailWidthRate = style == null ? 1f : style.TrailWidthRate;
            var worldSize = CachedTransform.parent.lossyScale.x * Config.ProjectileSize;
            _trail.enabled = trailAlphaRate > 0f && trailWidthRate > 0f;
            _trail.time = Config.ProjectileTrailSeconds;
            _trail.widthMultiplier = worldSize * Config.ProjectileTrailWidthRate * trailWidthRate;
            _trail.startColor = new Color(1f, 1f, 1f, Config.ProjectileTrailAlpha * trailAlphaRate);
            _trail.endColor = new Color(1f, 1f, 1f, 0f);
            var hasFuse = style != null && style.FuseSize > 0f;
            _fuseTrail.gameObject.SetActive(hasFuse);
            if (hasFuse)
            {
                _fuseTrail.transform.localPosition = new Vector3(style.FuseX * sprite.bounds.size.x, style.FuseY * sprite.bounds.size.y, 0f);
                _fuseTrail.widthMultiplier = worldSize * style.FuseSize;
            }
            Tick();
            _trail.Clear();
            _fuseTrail.Clear();
        }

        public void Tick()
        {
            var position = BattleWorld.ToPlane(_projectile.X, _projectile.Y);
            var angle = Mathf.Atan2(-(float)_projectile.DirectionY * BattleWorld.TiltRate, (float)_projectile.DirectionX) * Mathf.Rad2Deg;
            var style = _projectile.Style;
            if (style != null && (style.ArcHeight > 0f || style.SwayDegrees > 0f))
            {
                var traveled = System.Math.Sqrt((_projectile.X - _startX) * (_projectile.X - _startX) + (_projectile.Y - _startY) * (_projectile.Y - _startY));
                var remain = System.Math.Sqrt((_projectile.TargetX - _projectile.X) * (_projectile.TargetX - _projectile.X) + (_projectile.TargetY - _projectile.Y) * (_projectile.TargetY - _projectile.Y));
                var progress = (float)(traveled / System.Math.Max(0.01d, traveled + remain));
                position.y += style.ArcHeight * Mathf.Sin(progress * Mathf.PI);
                angle += style.SwayDegrees * Mathf.Sin(progress * Mathf.PI * 2f);
            }
            CachedTransform.localPosition = position;
            CachedTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Game.Battle;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

using Game.Core;
using Game.DataLoader;
namespace Game.World
{
    public class UnitVisual : BaseComponent, IPoolable
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public const string Path = "World/UnitVisual";

        [SerializeField] private SortingGroup _sortingGroup;
        [SerializeField] private SpriteRenderer _icon;
        [SerializeField] private SpriteRenderer _base;
        [SerializeField] private Transform _motionRoot;
        [SerializeField] private Color _allyHealthColor = Color.green;
        [SerializeField] private Color _enemyHealthColor = Color.red;

        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static Material _normalMaterial;
        private static Material _recallMaterial;

        private BattleUnit _unit;
        private Material _iconMaterial;
        private bool _isAtlasApplied;
        private float _elapsed;
        private float _lungeRemain;
        private float _hitRemain;
        private UnitSpriteAnim _anim;
        private UnitHealthBar _healthBar;
        private float _recallRate;

        public BattleUnit Unit => _unit;
        public float DiscSize { get; private set; }

        public void Bind(BattleUnit unit)
        {
            _unit = unit;
            _elapsed = 0f;
            _lungeRemain = 0f;
            _hitRemain = 0f;
            _recallRate = 0f;
            _icon.flipX = false;
            PrepareMaterials();

            var iconPath = unit.IsEnemy ? unit.Enemy.IconPath : unit.Hero.IconPath;
            var scale = unit.IsEnemy ? Config.UnitVisualEnemyIconScale : Config.UnitVisualHeroIconScale;
            scale *= unit.IsTemp ? Config.UnitVisualTempScale : 1f;
            float size;
            _anim = UnitSpriteAnim.Create(iconPath, Config.UnitVisualIdleFrameSeconds, Config.UnitVisualRunFrameSeconds, Config.UnitVisualAttackFrameSeconds);
            if (_anim != null)
            {
                _anim.Reset();
                _icon.sprite = _anim.First;
                size = UnitSpriteAnim.CellPixels / _anim.First.pixelsPerUnit * scale;
            }
            else
            {
                var sprite = BattleHelper.GetSprite(iconPath);
                _icon.sprite = sprite;
                size = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y) * scale;
            }
            _icon.transform.localScale = Vector3.one * scale;
            _icon.color = Color.white;
            var foot = size * Config.UnitVisualFootRate;
            _icon.transform.localPosition = new Vector3(0f, foot, 0f);
            DiscSize = size * Config.UnitVisualDiscRate;
            _base.transform.localScale = new Vector3(DiscSize, DiscSize * BattleWorld.TiltRate, 1f);
            var grade = unit.IsEnemy ? (unit.IsBoss ? GradeType.Epic : GradeType.Normal) : unit.Hero.GradeType;
            var discColor = HeroHelper.ParseColor(GameRoot.Instance.GradeDataContainer.Get(grade).Color);
            discColor.a = Config.UnitVisualDiscAlpha;
            _base.color = discColor;
            ReleaseHealthBar();
            if (unit.IsEnemy == false || unit.IsBoss)
            {
                _healthBar = PrefabLoader.Get<UnitHealthBar>(UnitHealthBar.Path);
                _healthBar.Bind(CachedTransform, new Vector3(0f, unit.IsEnemy ? foot + size * Config.UnitVisualHealthHeightRate : size * Config.UnitVisualAllyHealthHeightRate, 0f),
                    unit.IsEnemy ? Config.UnitVisualHealthScale : Config.UnitVisualAllyHealthScale, unit.IsEnemy ? _enemyHealthColor : _allyHealthColor);
            }
            Tween.Kill(this);
            CachedTransform.localScale = Vector3.one;
            Tick(0f);
        }

        private void PrepareMaterials()
        {
            if (_normalMaterial == null)
            {
                _normalMaterial = _base.sharedMaterial;
                _recallMaterial = new Material(_icon.sharedMaterial);
                _recallMaterial.SetFloat(FlashId, 1f);
            }
            _iconMaterial = null;
            if (_isAtlasApplied)
            {
                return;
            }
            _isAtlasApplied = true;
            BattleHelper.ApplyAtlasShapes(GetComponentsInChildren<SpriteRenderer>(true));
        }

        public void PlayAttack()
        {
            _lungeRemain = Config.UnitVisualLungeSeconds;
            _anim?.PlayAttack();
        }

        public void SetHidden(bool isHidden)
        {
            Tween.Kill(this);
            if (isHidden)
            {
                CachedTransform.localScale = Vector3.zero;
                return;
            }
            Tween.Value(0f, 1f, Config.PopSeconds, HandlePop).SetEase(EaseType.OutBack).SetLink(this);
        }

        public bool Tick(float deltaTime)
        {
            _elapsed += deltaTime;
            _lungeRemain = Mathf.Max(0f, _lungeRemain - deltaTime);
            var isHit = _unit.HitFlashSeconds > 0d;
            if (isHit)
            {
                _unit.HitFlashSeconds = 0d;
                _hitRemain = Config.UnitVisualHitSeconds;
            }
            _hitRemain = Mathf.Max(0f, _hitRemain - deltaTime);

            CachedTransform.localPosition = BattleWorld.ToPlane(_unit.X, _unit.Y);
            _sortingGroup.sortingOrder = (int)_unit.Y;
            _base.enabled = _unit.IsEnemy == false;

            if (_unit.FacingX != 0d)
            {
                _icon.flipX = _unit.IsEnemy ? _unit.FacingX > 0d : _unit.FacingX < 0d;
            }
            var isAnimated = _anim != null;
            if (isAnimated)
            {
                var frame = _anim.Tick(deltaTime, _unit.IsMoving);
                if (_icon.sprite != frame)
                {
                    _icon.sprite = frame;
                }
            }
            var lunge = isAnimated ? 0f : Mathf.Sin(_lungeRemain / Config.UnitVisualLungeSeconds * Mathf.PI) * Config.UnitVisualLungeDistance * (_unit.IsEnemy ? -1f : 1f);
            var step = _unit.IsMoving && isAnimated == false ? Mathf.Sin(_elapsed * Config.UnitVisualBobSpeed) : 0f;
            var bob = Mathf.Abs(step) * Config.UnitVisualBobHeight;
            var hit = _hitRemain / Config.UnitVisualHitSeconds;
            _motionRoot.localPosition = new Vector3(lunge + hit * Config.UnitVisualHitPush * (_unit.IsEnemy ? 1f : -1f), bob + _recallRate * Config.CoreBreakRecallRise, 0f);
            _motionRoot.localRotation = Quaternion.Euler(0f, 0f, -step * Config.UnitVisualWalkTilt);
            var walkSquash = step == 0f ? 0f : (1f - Mathf.Abs(step)) * Config.UnitVisualWalkSquash;
            _motionRoot.localScale = new Vector3((1f - hit * Config.UnitVisualHitSquash + walkSquash) * (1f - _recallRate), (1f + hit * Config.UnitVisualHitSquash - walkSquash) * (1f + _recallRate * 1.5f), 1f);
            var shade = 1f - hit * Config.UnitVisualHitDarken;
            _icon.color = new Color(shade, shade, shade, _unit.IsHidden ? Config.UnitVisualHiddenAlpha : 1f - hit * Config.UnitVisualHitAlphaDrop);
            var material = _recallRate > 0f ? _recallMaterial : _normalMaterial;
            if (_iconMaterial != material)
            {
                _iconMaterial = material;
                _icon.sharedMaterial = material;
            }

            if (_healthBar != null)
            {
                _healthBar.Refresh(_unit.Health, _unit.MaxHealth, (_unit.Health < _unit.MaxHealth || _unit.IsBoss) && _recallRate == 0f && _unit.IsHidden == false);
            }
            return isHit;
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            ReleaseHealthBar();
        }

        private void ReleaseHealthBar()
        {
            PrefabLoader.Release(_healthBar);
            _healthBar = null;
        }

        public void Recall(float delay)
        {
            Tween.Kill(this);
            Tween.Delay(delay, () => Tween.Value(0f, 1f, Config.CoreBreakRecallSeconds, t => _recallRate = t).SetEase(EaseType.InQuad).SetLink(this).SetScaled()
                .SetOnComplete(() => CachedTransform.localScale = Vector3.zero)).SetLink(this).SetScaled();
        }

        private void HandlePop(float scale)
        {
            CachedTransform.localScale = Vector3.one * scale;
        }
    }
}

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
    public class UnitVisual : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public const string Path = "World/UnitVisual";

        [SerializeField] private SortingGroup _sortingGroup;
        [SerializeField] private SpriteRenderer _icon;
        [SerializeField] private Transform _motionRoot;
        [SerializeField] private GameObject _healthRoot;
        [SerializeField] private Transform _healthFill;
        [SerializeField] private SpriteRenderer _healthFillRenderer;
        [SerializeField] private TextMeshPro _healthText;
        [SerializeField] private Color _allyHealthColor = Color.green;
        [SerializeField] private Color _enemyHealthColor = Color.red;
        [SerializeField] private Color _hitColor = Color.red;

        private BattleUnit _unit;
        private float _elapsed;
        private float _lungeRemain;
        private float _hitRemain;
        private UnitSpriteAnim _anim;
        private int _shownHealth;

        public BattleUnit Unit => _unit;

        public void Bind(BattleUnit unit)
        {
            _unit = unit;
            _elapsed = 0f;
            _lungeRemain = 0f;
            _hitRemain = 0f;

            var iconPath = unit.IsEnemy ? unit.Enemy.IconPath : unit.Hero.IconPath;
            var size = unit.IsEnemy ? GetEnemyIconSize(unit) : Config.UnitVisualAllyIconSize;
            _anim = UnitSpriteAnim.Create(iconPath, Config.UnitVisualIdleFrameSeconds, Config.UnitVisualRunFrameSeconds, Config.UnitVisualAttackFrameSeconds);
            if (_anim != null)
            {
                _anim.Reset();
                _icon.sprite = _anim.First;
                _icon.transform.localScale = Vector3.one * (size / (UnitSpriteAnim.CellPixels / _anim.First.pixelsPerUnit));
            }
            else
            {
                var sprite = BattleHelper.GetSprite(iconPath);
                _icon.sprite = sprite;
                _icon.transform.localScale = Vector3.one * (size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            }
            _icon.color = Color.white;
            _healthRoot.transform.localPosition = new Vector3(0f, size * Config.UnitVisualHealthHeightRate, 0f);
            _shownHealth = -1;
            _healthFillRenderer.color = unit.IsEnemy ? _enemyHealthColor : _allyHealthColor;
            Tween.Kill(this);
            CachedTransform.localScale = Vector3.one * (float)unit.Radius;
            Tick(0f);
        }

        // 악마는 등급으로 그림 크기를 정한다. 몸통 반지름이 이미 곱해지므로 기준 반지름으로 나눠 값이 곧 화면 크기가 되게 한다
        private float GetEnemyIconSize(BattleUnit unit)
        {
            var type = unit.Enemy.EnemyType;
            var size = type == EnemyType.Boss ? Config.UnitVisualBossIconSize : type == EnemyType.Greater || type == EnemyType.Supreme ? Config.UnitVisualEnemyLargeIconSize : Config.UnitVisualEnemyIconSize;
            return size * Config.UnitVisualReferenceRadius / (float)unit.Radius;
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
            Tween.Value(0f, (float)_unit.Radius, Config.UnitVisualPopSeconds, HandlePop).SetEase(EaseType.OutBack).SetLink(this);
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

            CachedTransform.localPosition = new Vector3((float)_unit.X, -(float)_unit.Y, 0f);
            _sortingGroup.sortingOrder = (int)_unit.Y;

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
            // 그림이 한 장뿐인 병사만 걷게 보이도록 이동 중에 통통 뛰고 기우뚱한다. 시트가 있으면 idle, run, attack 그림만 쓴다
            var step = _unit.IsMoving && isAnimated == false ? Mathf.Sin(_elapsed * Config.UnitVisualBobSpeed) : 0f;
            var bob = Mathf.Abs(step) * Config.UnitVisualBobHeight;
            var hit = _hitRemain / Config.UnitVisualHitSeconds;
            _motionRoot.localPosition = new Vector3(lunge + hit * Config.UnitVisualHitPush * (_unit.IsEnemy ? 1f : -1f), bob, 0f);
            _motionRoot.localRotation = Quaternion.Euler(0f, 0f, -step * Config.UnitVisualWalkTilt);
            var walkSquash = step == 0f ? 0f : (1f - Mathf.Abs(step)) * Config.UnitVisualWalkSquash;
            _motionRoot.localScale = new Vector3(1f - hit * Config.UnitVisualHitSquash + walkSquash, 1f + hit * Config.UnitVisualHitSquash - walkSquash, 1f);
            _icon.color = _hitRemain > 0f ? _hitColor : Color.white;

            var rate = Mathf.Clamp01((float)(_unit.Health / _unit.MaxHealth));
            _healthRoot.SetActive(rate < 1f || _unit.IsBoss);
            _healthFill.localScale = new Vector3(rate, 1f, 1f);
            var health = Mathf.CeilToInt((float)_unit.Health);
            if (health != _shownHealth)
            {
                _shownHealth = health;
                _healthText.SetText("{0}", health);
            }
            return isHit;
        }

        private void HandlePop(float scale)
        {
            CachedTransform.localScale = Vector3.one * scale;
        }
    }
}

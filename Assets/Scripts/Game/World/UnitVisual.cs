using UnityEngine;
using UnityEngine.Rendering;
using Game.Battle;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.World
{
    public class UnitVisual : BaseComponent
    {
        public const string Path = "World/UnitVisual";

        [SerializeField] private SortingGroup _sortingGroup;
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private SpriteRenderer _icon;
        [SerializeField] private Transform _motionRoot;
        [SerializeField] private GameObject _healthRoot;
        [SerializeField] private Transform _healthFill;
        [SerializeField] private SpriteRenderer _healthFillRenderer;
        [SerializeField] private GameObject _mythicLabel;
        [SerializeField] private Color _allyHealthColor = Color.green;
        [SerializeField] private Color _enemyHealthColor = Color.red;
        [SerializeField] private Color _enemyBodyColor = Color.black;
        [SerializeField] private Color _hitColor = Color.red;
        [SerializeField] private float _allyIconSize = 1.5f;
        [SerializeField] private float _enemyIconSize = 2f;
        [SerializeField] private float _bobHeight = 0.2f;
        [SerializeField] private float _bobSpeed = 14f;
        [SerializeField] private float _lungeDistance = 0.6f;
        [SerializeField] private float _lungeSeconds = 0.2f;
        [SerializeField] private float _hitSeconds = 0.1f;
        [SerializeField] private float _popSeconds = 0.3f;

        private BattleUnit _unit;
        private float _elapsed;
        private float _lungeRemain;
        private float _hitRemain;

        public BattleUnit Unit => _unit;

        public void Bind(BattleUnit unit)
        {
            _unit = unit;
            _elapsed = 0f;
            _lungeRemain = 0f;
            _hitRemain = 0f;

            var sprite = BattleHelper.GetSprite(unit.IsEnemy ? unit.Enemy.IconPath : unit.Hero.IconPath);
            var size = unit.IsEnemy ? _enemyIconSize : _allyIconSize;
            _icon.sprite = sprite;
            _icon.transform.localScale = Vector3.one * (size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            _icon.color = Color.white;
            _body.color = unit.IsEnemy ? _enemyBodyColor : HeroHelper.GetRaceColor(unit.Hero);
            _healthFillRenderer.color = unit.IsEnemy ? _enemyHealthColor : _allyHealthColor;
            _mythicLabel.SetActive(unit.IsMythic);
            Tween.Kill(this);
            CachedTransform.localScale = Vector3.one * (float)unit.Radius;
            Tick(0f);
        }

        public void PlayAttack()
        {
            _lungeRemain = _lungeSeconds;
        }

        public void SetHidden(bool isHidden)
        {
            Tween.Kill(this);
            if (isHidden)
            {
                CachedTransform.localScale = Vector3.zero;
                return;
            }
            Tween.Value(0f, (float)_unit.Radius, _popSeconds, HandlePop).SetEase(EaseType.OutBack).SetLink(this);
        }

        public bool Tick(float deltaTime)
        {
            _elapsed += deltaTime;
            _lungeRemain = Mathf.Max(0f, _lungeRemain - deltaTime);
            var isHit = _unit.HitFlashSeconds > 0d;
            if (isHit)
            {
                _unit.HitFlashSeconds = 0d;
                _hitRemain = _hitSeconds;
            }
            _hitRemain = Mathf.Max(0f, _hitRemain - deltaTime);

            CachedTransform.localPosition = new Vector3((float)_unit.X, -(float)_unit.Y, 0f);
            _sortingGroup.sortingOrder = (int)_unit.Y;

            var lunge = Mathf.Sin(_lungeRemain / _lungeSeconds * Mathf.PI) * _lungeDistance * (_unit.IsEnemy ? -1f : 1f);
            var bob = _unit.IsMoving ? Mathf.Abs(Mathf.Sin(_elapsed * _bobSpeed)) * _bobHeight : 0f;
            _motionRoot.localPosition = new Vector3(lunge, bob, 0f);
            _icon.color = _hitRemain > 0f ? _hitColor : Color.white;

            var rate = Mathf.Clamp01((float)(_unit.Health / _unit.MaxHealth));
            _healthRoot.SetActive(rate < 1f || _unit.IsBoss);
            _healthFill.localScale = new Vector3(rate, 1f, 1f);
            return isHit;
        }

        private void HandlePop(float scale)
        {
            CachedTransform.localScale = Vector3.one * scale;
        }
    }
}

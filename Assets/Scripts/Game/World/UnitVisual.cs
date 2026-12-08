using TMPro;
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
        [SerializeField] private SpriteRenderer _icon;
        [SerializeField] private Transform _motionRoot;
        [SerializeField] private GameObject _healthRoot;
        [SerializeField] private Transform _healthFill;
        [SerializeField] private SpriteRenderer _healthFillRenderer;
        [SerializeField] private TextMeshPro _healthText;
        [SerializeField] private float _healthHeightRate = 0.5f;
        [SerializeField] private float _walkTilt = 9f;
        [SerializeField] private float _walkSquash = 0.08f;
        [SerializeField] private Color _allyHealthColor = Color.green;
        [SerializeField] private Color _enemyHealthColor = Color.red;
        [SerializeField] private Color _hitColor = Color.red;
        [SerializeField] private float _allyIconSize = 1.5f;
        [SerializeField] private float _enemyIconSize = 2f;
        [SerializeField] private float _bobHeight = 0.2f;
        [SerializeField] private float _bobSpeed = 14f;
        [SerializeField] private float _lungeDistance = 0.6f;
        [SerializeField] private float _lungeSeconds = 0.2f;
        [SerializeField] private float _hitSeconds = 0.1f;
        [SerializeField] private float _hitSquash = 0.18f;
        [SerializeField] private float _hitPush = 0.25f;
        [SerializeField] private float _popSeconds = 0.3f;
        [SerializeField] private float _idleFrameSeconds = 0.25f;
        [SerializeField] private float _runFrameSeconds = 0.12f;
        [SerializeField] private float _attackFrameSeconds = 0.1f;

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
            var size = unit.IsEnemy ? _enemyIconSize : _allyIconSize;
            _anim = UnitSpriteAnim.Create(iconPath, _idleFrameSeconds, _runFrameSeconds, _attackFrameSeconds);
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
            _healthRoot.transform.localPosition = new Vector3(0f, size * _healthHeightRate, 0f);
            _shownHealth = -1;
            _healthFillRenderer.color = unit.IsEnemy ? _enemyHealthColor : _allyHealthColor;
            Tween.Kill(this);
            CachedTransform.localScale = Vector3.one * (float)unit.Radius;
            Tick(0f);
        }

        public void PlayAttack()
        {
            _lungeRemain = _lungeSeconds;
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

            var isAnimated = _anim != null;
            if (isAnimated)
            {
                var frame = _anim.Tick(deltaTime, _unit.IsMoving);
                if (_icon.sprite != frame)
                {
                    _icon.sprite = frame;
                }
            }
            var lunge = isAnimated ? 0f : Mathf.Sin(_lungeRemain / _lungeSeconds * Mathf.PI) * _lungeDistance * (_unit.IsEnemy ? -1f : 1f);
            // 걷는 그림이 없는 병사도 걷게 보이도록 이동 중에는 통통 뛰고 좌우로 기우뚱한다. 걷는 그림이 있으면 거기에 겹쳐 쓴다
            var step = _unit.IsMoving ? Mathf.Sin(_elapsed * _bobSpeed) : 0f;
            var bob = Mathf.Abs(step) * _bobHeight * (isAnimated ? 0.5f : 1f);
            var hit = _hitRemain / _hitSeconds;
            _motionRoot.localPosition = new Vector3(lunge + hit * _hitPush * (_unit.IsEnemy ? 1f : -1f), bob, 0f);
            _motionRoot.localRotation = Quaternion.Euler(0f, 0f, -step * _walkTilt);
            var walkSquash = (1f - Mathf.Abs(step)) * _walkSquash;
            _motionRoot.localScale = new Vector3(1f - hit * _hitSquash + walkSquash, 1f + hit * _hitSquash - walkSquash, 1f);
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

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
        [SerializeField] private SpriteRenderer _base;
        [SerializeField] private Transform _motionRoot;
        [SerializeField] private GameObject _healthRoot;
        [SerializeField] private Transform _healthFill;
        [SerializeField] private SpriteRenderer _healthFillRenderer;
        [SerializeField] private TextMeshPro _healthText;
        [SerializeField] private Color _allyHealthColor = Color.green;
        [SerializeField] private Color _enemyHealthColor = Color.red;

        private static readonly int FlashId = Shader.PropertyToID("_Flash");

        private BattleUnit _unit;
        private MaterialPropertyBlock _block;
        private float _elapsed;
        private float _lungeRemain;
        private float _hitRemain;
        private UnitSpriteAnim _anim;
        private int _shownHealth;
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

            var iconPath = unit.IsEnemy ? unit.Enemy.IconPath : unit.Hero.IconPath;
            var scale = unit.IsEnemy ? Config.UnitVisualEnemyIconScale : Config.UnitVisualHeroIconScale;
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
            // 유닛 위치는 발밑이다. 그림은 발이 그 자리에 오도록 올리고, 등급 원판은 발밑에 깐다
            var foot = size * Config.UnitVisualFootRate;
            _icon.transform.localPosition = new Vector3(0f, foot, 0f);
            DiscSize = size * Config.UnitVisualDiscRate;
            _base.transform.localScale = new Vector3(DiscSize, DiscSize * BattleWorld.TiltRate, 1f);
            var grade = unit.IsEnemy ? (unit.IsBoss ? GradeType.Epic : GradeType.Normal) : unit.Hero.GradeType;
            var discColor = HeroHelper.ParseColor(GameRoot.Instance.GradeDataContainer.Get(grade).Color);
            discColor.a = Config.UnitVisualDiscAlpha;
            _base.color = discColor;
            _healthRoot.transform.localScale = Vector3.one * Config.UnitVisualHealthScale;
            _healthRoot.transform.localPosition = new Vector3(0f, foot + size * Config.UnitVisualHealthHeightRate, 0f);
            _shownHealth = -1;
            _healthFillRenderer.color = unit.IsEnemy ? _enemyHealthColor : _allyHealthColor;
            Tween.Kill(this);
            CachedTransform.localScale = Vector3.one;
            Tick(0f);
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
            Tween.Value(0f, 1f, Config.UnitVisualPopSeconds, HandlePop).SetEase(EaseType.OutBack).SetLink(this);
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

            // 그림은 영웅이 오른쪽, 악마가 왼쪽을 보는 쪽으로 그려져 있다. 향한 방향이 반대면 좌우를 뒤집는다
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
            // 그림이 한 장뿐인 병사만 걷게 보이도록 이동 중에 통통 뛰고 기우뚱한다. 시트가 있으면 idle, run, attack 그림만 쓴다
            var step = _unit.IsMoving && isAnimated == false ? Mathf.Sin(_elapsed * Config.UnitVisualBobSpeed) : 0f;
            var bob = Mathf.Abs(step) * Config.UnitVisualBobHeight;
            var hit = _hitRemain / Config.UnitVisualHitSeconds;
            _motionRoot.localPosition = new Vector3(lunge + hit * Config.UnitVisualHitPush * (_unit.IsEnemy ? 1f : -1f), bob + _recallRate * Config.CoreBreakRecallRise, 0f);
            _motionRoot.localRotation = Quaternion.Euler(0f, 0f, -step * Config.UnitVisualWalkTilt);
            var walkSquash = step == 0f ? 0f : (1f - Mathf.Abs(step)) * Config.UnitVisualWalkSquash;
            // 회수될 때는 가늘고 길게 늘어나며 위로 빨려 올라간다
            _motionRoot.localScale = new Vector3((1f - hit * Config.UnitVisualHitSquash + walkSquash) * (1f - _recallRate), (1f + hit * Config.UnitVisualHitSquash - walkSquash) * (1f + _recallRate * 1.5f), 1f);
            _block ??= new MaterialPropertyBlock();
            _icon.GetPropertyBlock(_block);
            _block.SetFloat(FlashId, _recallRate > 0f ? 1f : _hitRemain > 0f ? Config.UnitVisualHitFlash : 0f);
            _icon.SetPropertyBlock(_block);

            var rate = Mathf.Clamp01((float)(_unit.Health / _unit.MaxHealth));
            _healthRoot.SetActive((rate < 1f || _unit.IsBoss) && _recallRate == 0f);
            _healthFill.localScale = new Vector3(rate, 1f, 1f);
            var health = Mathf.CeilToInt((float)_unit.Health);
            if (health != _shownHealth)
            {
                _shownHealth = health;
                _healthText.SetText("{0}", health);
            }
            return isHit;
        }

        // 코어가 부서질 때 영웅이 하얗게 빛나며 위로 빨려 올라가듯 사라진다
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

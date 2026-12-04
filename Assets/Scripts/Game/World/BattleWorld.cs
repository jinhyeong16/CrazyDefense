using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Game.Battle;
using Game.Core;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.World
{
    public class BattleWorld : BaseComponent
    {
        public const string Path = "World/BattleWorld";

        [SerializeField] private Transform _fieldRoot;
        [SerializeField] private Transform _cellRoot;
        [SerializeField] private Transform _unitRoot;
        [SerializeField] private Transform _ground;
        [SerializeField] private Transform _sky;
        [SerializeField] private Transform _greatHeroRoot;
        [SerializeField] private SpriteRenderer _greatHeroIcon;
        [SerializeField] private Transform _greatHeroHealthFill;
        [SerializeField] private TextMeshPro _greatHeroHealthText;
        [SerializeField] private Transform _rangeCircle;
        [SerializeField] private Transform _selectRing;
        [SerializeField] private Color[] _floatColorArray;
        [SerializeField] private Color _cellFreeColor = Color.white;
        [SerializeField] private Color _cellUsedColor = Color.gray;
        [SerializeField] private Color _cellHotColor = Color.yellow;
        [SerializeField] private float _greatHeroIconSize = 40f;
        [SerializeField] private float _selectRingMargin = 5f;
        [SerializeField] private float _hitShakeSeconds = 0.35f;
        [SerializeField] private float _hitShakeDistance = 2f;
        [Header("Effect")]
        [SerializeField] private float _hitEffectRate = 2.6f;
        [SerializeField] private float _greatHeroHitEffectSize = 70f;
        [SerializeField] private float _deathEffectRate = 4f;
        [SerializeField] private float _bossDeathEffectRate = 6f;
        [SerializeField] private float _summonEffectRate = 5f;
        [SerializeField] private float _splashEffectRate = 2.4f;
        [SerializeField] private float _healEffectRate = 3.4f;
        [SerializeField] private float _castEffectRate = 3.2f;
        [SerializeField] private float _muzzleEffectSize = 16f;
        [SerializeField] private float _muzzleOffset = 14f;
        [SerializeField] private float _shakeDecay = 45f;
        [SerializeField] private float _deathShake = 1.2f;
        [SerializeField] private float _deathShakeLimit = 10f;
        [SerializeField] private float _splashShake = 1.5f;
        [SerializeField] private float _splashShakeLimit = 18f;
        [SerializeField] private float _bossDeathShake = 26f;

        private Dictionary<BattleUnit, UnitVisual> _unitVisualDict = new Dictionary<BattleUnit, UnitVisual>(64);
        private List<ProjectileVisual> _projectileList = new List<ProjectileVisual>(32);
        private List<FieldCellVisual> _cellList = new List<FieldCellVisual>(16);
        private Vector3[] _cornerArray = new Vector3[4];
        private BattleManager _manager;
        private Vector3 _greatHeroOrigin;
        private Vector3 _fieldOrigin;
        private float _shake;
        private int _lastHealth = -1;
        private float _hitShakeRemain;

        public double Bind(RectTransform fieldArea)
        {
            var config = GameRoot.Instance.BattleConfigDataContainer.Data;
            fieldArea.GetWorldCorners(_cornerArray);
            var scale = (_cornerArray[2].x - _cornerArray[1].x) / config.FieldWidth;
            var height = (_cornerArray[1].y - _cornerArray[0].y) / scale;

            _fieldOrigin = new Vector3(_cornerArray[1].x, _cornerArray[1].y, 0f);
            _shake = 0f;
            _fieldRoot.position = _fieldOrigin;
            _fieldRoot.localScale = new Vector3(scale, scale, 1f);
            _ground.localPosition = new Vector3(config.FieldWidth / 2f, -height / 2f, 0f);
            _ground.localScale = new Vector3(config.FieldWidth, height, 1f);
            _sky.localPosition = new Vector3(config.FieldWidth / 2f, -height * config.FieldTopRate / 2f, 0f);
            _sky.localScale = new Vector3(config.FieldWidth, height * config.FieldTopRate, 1f);
            return height;
        }

        public void Begin()
        {
            _manager = BattleHelper.Manager;
            _manager.UnitSpawned += HandleUnitSpawned;
            _manager.UnitRemoved += HandleUnitRemoved;
            _manager.UnitAttacked += HandleUnitAttacked;
            _manager.UnitHealed += HandleUnitHealed;
            _manager.ProjectileSpawned += HandleProjectileSpawned;
            _manager.FloatTextRaised += HandleFloatTextRaised;
            _manager.GreatHeroDamaged += HandleGreatHeroDamaged;

            var sprite = BattleHelper.GetGreatHeroSprite();
            _greatHeroIcon.sprite = sprite;
            _greatHeroIcon.transform.localScale = Vector3.one * (_greatHeroIconSize / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            _greatHeroOrigin = new Vector3((float)_manager.GreatHeroX, -(float)_manager.GreatHeroY, 0f);
            _greatHeroRoot.localPosition = _greatHeroOrigin;
            _lastHealth = -1;
            _hitShakeRemain = 0f;

            for(int i = 0; i < _manager.CellList.Count; ++i)
            {
                var cell = PrefabLoader.Get<FieldCellVisual>(FieldCellVisual.Path);
                cell.CachedTransform.SetParent(_cellRoot, false);
                cell.gameObject.SetActive(true);
                cell.Place(_manager.CellList[i]);
                _cellList.Add(cell);
            }
            SetSelection(null, false, false, -1);
        }

        public void End()
        {
            _manager.UnitSpawned -= HandleUnitSpawned;
            _manager.UnitRemoved -= HandleUnitRemoved;
            _manager.UnitAttacked -= HandleUnitAttacked;
            _manager.UnitHealed -= HandleUnitHealed;
            _manager.ProjectileSpawned -= HandleProjectileSpawned;
            _manager.FloatTextRaised -= HandleFloatTextRaised;
            _manager.GreatHeroDamaged -= HandleGreatHeroDamaged;

            foreach (var pair in _unitVisualDict)
            {
                PrefabLoader.Release(pair.Value);
            }
            _unitVisualDict.Clear();
            for(int i = 0; i < _projectileList.Count; ++i)
            {
                PrefabLoader.Release(_projectileList[i]);
            }
            _projectileList.Clear();
            for(int i = 0; i < _cellList.Count; ++i)
            {
                PrefabLoader.Release(_cellList[i]);
            }
            _cellList.Clear();
        }

        public Vector2 ToLogic(Vector3 worldPosition)
        {
            var local = _fieldRoot.InverseTransformPoint(worldPosition);
            return new Vector2(local.x, -local.y);
        }

        public Vector3 ToWorld(double x, double y)
        {
            return _fieldRoot.TransformPoint(new Vector3((float)x, -(float)y, 0f));
        }

        public void AddShake(float amount, float limit)
        {
            _shake = Mathf.Max(_shake, Mathf.Min(limit, _shake + amount));
        }

        public void SetUnitHidden(BattleUnit unit)
        {
            if (_unitVisualDict.TryGetValue(unit, out var visual))
            {
                visual.SetHidden(true);
            }
        }

        public void RevealUnit(BattleUnit unit)
        {
            if (_unitVisualDict.TryGetValue(unit, out var visual) == false)
            {
                return;
            }
            visual.SetHidden(false);
            PlayEffect(EffectHelper.WorldSummon, unit.X, unit.Y, unit.Radius * _summonEffectRate);
        }

        public void SetSelection(BattleUnit selectedUnit, bool isGreatHeroSelected, bool isGridVisible, int hotCellIndex)
        {
            _cellRoot.gameObject.SetActive(isGridVisible);
            if (isGridVisible)
            {
                for(int i = 0; i < _cellList.Count; ++i)
                {
                    _cellList[i].SetColor(i == hotCellIndex ? _cellHotColor : IsCellUsed(i) ? _cellUsedColor : _cellFreeColor);
                }
            }

            _selectRing.gameObject.SetActive(selectedUnit != null);
            _rangeCircle.gameObject.SetActive(selectedUnit != null || isGreatHeroSelected);
            if (selectedUnit != null)
            {
                var position = new Vector3((float)selectedUnit.X, -(float)selectedUnit.Y, 0f);
                _selectRing.localPosition = position;
                _selectRing.localScale = Vector3.one * (((float)selectedUnit.Radius + _selectRingMargin) * 2f);
                _rangeCircle.localPosition = position;
                _rangeCircle.localScale = Vector3.one * ((float)(selectedUnit.Range + selectedUnit.Radius) * 2f);
                return;
            }
            if (isGreatHeroSelected)
            {
                _rangeCircle.localPosition = _greatHeroOrigin;
                _rangeCircle.localScale = Vector3.one * (GameRoot.Instance.GreatHeroConfigDataContainer.Data.Range * 2f);
            }
        }

        public void Tick(float deltaTime)
        {
            foreach (var pair in _unitVisualDict)
            {
                if (pair.Value.Tick(deltaTime) == false)
                {
                    continue;
                }
                var hitPath = EffectHelper.GetHitPath(pair.Key.HitStyle, pair.Key.HitProjectile);
                if (hitPath != null)
                {
                    PlayEffect(hitPath, pair.Key.X, pair.Key.Y, pair.Key.Radius * _hitEffectRate);
                }
            }

            _shake = Mathf.Max(0f, _shake - _shakeDecay * deltaTime);
            var scale = _fieldRoot.localScale.x * _shake;
            _fieldRoot.position = _fieldOrigin + new Vector3((float)RandomUtil.Range(-0.5d, 0.5d) * scale, (float)RandomUtil.Range(-0.5d, 0.5d) * scale, 0f);

            for(int i = _projectileList.Count - 1; i >= 0; --i)
            {
                var projectile = _projectileList[i];
                if (projectile.IsDone)
                {
                    if (projectile.SplashRadius > 0f)
                    {
                        PlayEffect(projectile.SplashEffectPath, projectile.X, projectile.Y, projectile.SplashRadius * _splashEffectRate);
                        AddShake(_splashShake, _splashShakeLimit);
                    }
                    PrefabLoader.Release(projectile);
                    _projectileList.RemoveAt(i);
                    continue;
                }
                projectile.Tick();
            }

            var health = Mathf.CeilToInt((float)_manager.GreatHeroHealth);
            if (health != _lastHealth)
            {
                _lastHealth = health;
                _greatHeroHealthText.text = health.ToString();
                _greatHeroHealthFill.localScale = new Vector3((float)(_manager.GreatHeroHealth / _manager.GreatHeroMaxHealth), 1f, 1f);
            }

            _hitShakeRemain = Mathf.Max(0f, _hitShakeRemain - deltaTime);
            var shake = _hitShakeRemain > 0f ? Mathf.Sin(_hitShakeRemain * 60f) * _hitShakeDistance : 0f;
            _greatHeroRoot.localPosition = _greatHeroOrigin + Vector3.right * shake;
        }

        private bool IsCellUsed(int cellIndex)
        {
            foreach (var pair in _unitVisualDict)
            {
                if (pair.Key.IsEnemy == false && pair.Key.CellIndex == cellIndex)
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleUnitSpawned(BattleUnit unit)
        {
            var visual = PrefabLoader.Get<UnitVisual>(UnitVisual.Path);
            visual.CachedTransform.SetParent(_unitRoot, false);
            visual.gameObject.SetActive(true);
            visual.Bind(unit);
            _unitVisualDict.Add(unit, visual);
        }

        private void HandleUnitRemoved(BattleUnit unit)
        {
            if (_unitVisualDict.TryGetValue(unit, out var visual) == false)
            {
                return;
            }
            _unitVisualDict.Remove(unit);
            PrefabLoader.Release(visual);
            if (unit.Health > 0d)
            {
                return;
            }
            if (unit.IsBoss)
            {
                PlayEffect(EffectHelper.WorldExplosion, unit.X, unit.Y, unit.Radius * _bossDeathEffectRate);
                AddShake(_bossDeathShake, _bossDeathShake);
                return;
            }
            PlayEffect(EffectHelper.WorldPoof, unit.X, unit.Y, unit.Radius * _deathEffectRate);
            AddShake(_deathShake, _deathShakeLimit);
        }

        private void PlayEffect(string path, double x, double y, double size)
        {
            EffectHelper.PlayWorld(path, _unitRoot, new Vector3((float)x, -(float)y, 0f), (float)size);
        }

        private void HandleUnitAttacked(BattleUnit unit)
        {
            _unitVisualDict[unit].PlayAttack();
            if (unit.IsEnemy)
            {
                return;
            }
            var castPath = HeroHelper.GetAttackStyle(unit.Hero).CastEffectPath;
            if (string.IsNullOrEmpty(castPath) == false)
            {
                PlayEffect(castPath, unit.X, unit.Y, unit.Radius * _castEffectRate);
            }
        }

        private void HandleUnitHealed(BattleUnit healer, BattleUnit target)
        {
            if (_unitVisualDict.TryGetValue(target, out var visual) == false)
            {
                return;
            }
            var position = new Vector3((float)target.X, -(float)target.Y, 0f);
            var size = (float)target.Radius * _healEffectRate;
            EffectHelper.PlayWorld(EffectHelper.WorldHealGround, _unitRoot, position, size, visual.CachedTransform);
            EffectHelper.PlayWorld(HeroHelper.GetAttackStyle(healer.Hero).HitEffectPath, _unitRoot, position, size, visual.CachedTransform);
        }

        private void HandleProjectileSpawned(BattleProjectile projectile)
        {
            var visual = PrefabLoader.Get<ProjectileVisual>(ProjectileVisual.Path);
            visual.CachedTransform.SetParent(_unitRoot, false);
            visual.gameObject.SetActive(true);
            visual.Bind(projectile);
            _projectileList.Add(visual);
            PlayEffect(EffectHelper.WorldHit, projectile.X + projectile.DirectionX * _muzzleOffset, projectile.Y + projectile.DirectionY * _muzzleOffset, _muzzleEffectSize);
        }

        private void HandleFloatTextRaised(BattleFloatText floatText)
        {
            var visual = PrefabLoader.Get<FloatTextVisual>(FloatTextVisual.Path);
            visual.CachedTransform.SetParent(_unitRoot, false);
            visual.gameObject.SetActive(true);
            visual.Play(floatText, _floatColorArray[(int)floatText.Type]);
        }

        private void HandleGreatHeroDamaged()
        {
            _hitShakeRemain = _hitShakeSeconds;
            PlayEffect(EffectHelper.WorldHit, _manager.GreatHeroX, _manager.GreatHeroY, _greatHeroHitEffectSize);
        }
    }
}

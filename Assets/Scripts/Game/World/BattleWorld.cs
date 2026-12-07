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
        [SerializeField] private int _arrowSortingOrder = 500;
        [SerializeField] private float _arrowWidth = 3.5f;
        [SerializeField] private float _arrowHeadLength = 16f;
        [SerializeField] private float _arrowHeadWidth = 12f;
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
        private float _baseScale;
        private LineRenderer _arrowLine;
        private LineRenderer _arrowHead;
        private float _fieldHeight;
        private float _prepareBlend;

        public double Bind(RectTransform fieldArea)
        {
            var config = GameRoot.Instance.BattleConfigDataContainer.Data;
            fieldArea.GetWorldCorners(_cornerArray);
            var scale = (_cornerArray[2].x - _cornerArray[1].x) / config.FieldWidth;
            var height = (_cornerArray[1].y - _cornerArray[0].y) / scale;

            _fieldOrigin = new Vector3(_cornerArray[1].x, _cornerArray[1].y, 0f);
            _shake = 0f;
            _baseScale = scale;
            _fieldHeight = height;
            _prepareBlend = 1f;
            _fieldRoot.position = _fieldOrigin;
            _fieldRoot.localScale = new Vector3(scale, scale, 1f);
            // 전투 때 카메라가 물러나 밭 바깥이 보이므로 바닥과 하늘을 사방으로 늘려 둔다
            var extend = config.FieldWidth;
            var skyHeight = height * config.FieldTopRate;
            _ground.localPosition = new Vector3(config.FieldWidth / 2f, -height / 2f, 0f);
            _ground.localScale = new Vector3(config.FieldWidth + extend * 2f, height + extend * 2f, 1f);
            _sky.localPosition = new Vector3(config.FieldWidth / 2f, (extend - skyHeight) / 2f, 0f);
            _sky.localScale = new Vector3(config.FieldWidth + extend * 2f, skyHeight + extend, 1f);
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
            _manager.StoneDamaged += HandleGreatHeroDamaged;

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
            _manager.StoneDamaged -= HandleGreatHeroDamaged;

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

        // 병사를 끌 때 병사에서 놓을 칸까지 잇는 화살표. 선은 월드 좌표라 폭에 전장 배율을 곱한다
        public void SetDragArrow(bool isVisible, double fromX, double fromY, double toX, double toY)
        {
            if (_arrowLine == null)
            {
                _arrowLine = CreateArrowLine("DragArrowLine");
                _arrowHead = CreateArrowLine("DragArrowHead");
            }
            var from = ToWorld(fromX, fromY);
            var to = ToWorld(toX, toY);
            var scale = _fieldRoot.localScale.x;
            var length = Vector3.Distance(from, to);
            var headLength = _arrowHeadLength * scale;
            isVisible = isVisible && length > headLength;
            _arrowLine.gameObject.SetActive(isVisible);
            _arrowHead.gameObject.SetActive(isVisible);
            if (isVisible == false)
            {
                return;
            }

            var direction = (to - from) / length;
            var headBase = to - direction * headLength;
            _arrowLine.startWidth = _arrowWidth * scale;
            _arrowLine.endWidth = _arrowWidth * scale;
            _arrowLine.SetPosition(0, from);
            _arrowLine.SetPosition(1, headBase);
            _arrowHead.startWidth = _arrowHeadWidth * scale;
            _arrowHead.endWidth = 0f;
            _arrowHead.SetPosition(0, headBase);
            _arrowHead.SetPosition(1, to);
        }

        private LineRenderer CreateArrowLine(string objectName)
        {
            var line = new GameObject(objectName).AddComponent<LineRenderer>();
            line.transform.SetParent(_fieldRoot, false);
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 0;
            line.sharedMaterial = _greatHeroIcon.sharedMaterial;
            line.startColor = _cellHotColor;
            line.endColor = _cellHotColor;
            line.sortingOrder = _arrowSortingOrder;
            return line;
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
                _rangeCircle.localScale = Vector3.one * (GameRoot.Instance.GreatHero.Range * 2f);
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

            // 정비 단계에서는 내 칸 위주로 가까이, 웨이브가 시작되면 전장 전체가 보이게 물러난다
            var config = GameRoot.Instance.BattleConfigDataContainer.Data;
            var blendTarget = _manager.Phase == BattlePhaseType.Prepare ? 1f : 0f;
            _prepareBlend = Mathf.MoveTowards(_prepareBlend, blendTarget, deltaTime / config.ViewMoveSeconds);
            var eased = Mathf.SmoothStep(0f, 1f, _prepareBlend);
            // 전투 때는 전장 가운데를 기준으로 WaveViewZoom 만큼 물러난다
            var viewScale = _baseScale * Mathf.Lerp(config.WaveViewZoom, config.PrepareViewZoom, eased);
            _fieldRoot.localScale = new Vector3(viewScale, viewScale, 1f);
            var waveOrigin = _fieldOrigin + new Vector3(config.FieldWidth, -_fieldHeight, 0f) * (_baseScale * (1f - config.WaveViewZoom) / 2f);
            var prepareOrigin = _fieldOrigin + new Vector3(0f, config.PrepareViewTopRate * _fieldHeight * _baseScale * config.PrepareViewZoom, 0f);
            var viewOrigin = Vector3.Lerp(waveOrigin, prepareOrigin, eased);

            _shake = Mathf.Max(0f, _shake - _shakeDecay * deltaTime);
            var scale = _fieldRoot.localScale.x * _shake;
            _fieldRoot.position = viewOrigin + new Vector3((float)RandomUtil.Range(-0.5d, 0.5d) * scale, (float)RandomUtil.Range(-0.5d, 0.5d) * scale, 0f);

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

            var health = Mathf.CeilToInt((float)_manager.StoneHealth);
            if (health != _lastHealth)
            {
                _lastHealth = health;
                _greatHeroHealthText.text = health.ToString();
                _greatHeroHealthFill.localScale = new Vector3((float)(_manager.StoneHealth / _manager.StoneMaxHealth), 1f, 1f);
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

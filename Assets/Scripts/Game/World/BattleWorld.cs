using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using Game.Battle;
using Game.Core;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

using Game.DataLoader;
namespace Game.World
{
    public class BattleWorld : BaseComponent
    {
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public const string Path = "World/BattleWorld";
        private const string StoneIconPath = "summon_stone";

        [SerializeField] private Transform _fieldRoot;
        [SerializeField] private Transform _cellRoot;
        [SerializeField] private Transform _unitRoot;
        [SerializeField] private Transform _ground;
        [SerializeField] private Transform _greatHeroRoot;
        [SerializeField] private SpriteRenderer _greatHeroIcon;
        [SerializeField] private Transform _stoneRoot;
        [SerializeField] private SpriteRenderer _stoneIcon;
        [FormerlySerializedAs("_greatHeroHealthFill")] [SerializeField] private Transform _stoneHealthFill;
        [FormerlySerializedAs("_greatHeroHealthText")] [SerializeField] private TextMeshPro _stoneHealthText;
        [SerializeField] private Transform _rangeCircle;
        [SerializeField] private Transform _selectRing;
        [SerializeField] private Color[] _floatColorArray;
        [SerializeField] private Color _cellFreeColor = Color.white;
        [SerializeField] private Color _cellUsedColor = Color.gray;
        [SerializeField] private Color _cellHotColor = Color.yellow;

        private Dictionary<BattleUnit, UnitVisual> _unitVisualDict = new Dictionary<BattleUnit, UnitVisual>(64);
        private List<ProjectileVisual> _projectileList = new List<ProjectileVisual>(32);
        private List<FieldCellVisual> _cellList = new List<FieldCellVisual>(16);
        private FieldCellVisual _coreCell;
        private Vector3[] _cornerArray = new Vector3[4];
        private BattleManager _manager;
        private Vector3 _greatHeroOrigin;
        private Vector3 _stoneOrigin;
        private Vector3 _fieldOrigin;
        private float _shake;
        private int _lastHealth = -1;
        private float _hitShakeRemain;
        private LineRenderer _arrowLine;
        private LineRenderer _arrowHead;

        public double Bind(RectTransform fieldArea)
        {
            var config = GameRoot.Instance.BattleConfigDataContainer.Data;
            fieldArea.GetWorldCorners(_cornerArray);
            var scale = (_cornerArray[2].x - _cornerArray[1].x) / config.FieldWidth;
            var height = (_cornerArray[1].y - _cornerArray[0].y) / scale;

            // 사방에서 오는 악마가 보이도록 전장 가운데를 기준으로 _viewZoom 만큼 물러난다
            _fieldOrigin = new Vector3(_cornerArray[1].x, _cornerArray[1].y, 0f) + new Vector3(config.FieldWidth, -height, 0f) * (scale * (1f - config.ViewZoom) / 2f);
            _fieldOrigin.y -= height * scale * config.ViewDownRate;
            scale *= config.ViewZoom;
            _shake = 0f;
            _fieldRoot.position = _fieldOrigin;
            _fieldRoot.localScale = new Vector3(scale, scale, 1f);
            // 악마가 화면 밖에서 걸어 들어오므로 바닥을 사방으로 늘려 둔다
            var extend = config.FieldWidth * 2f;
            _ground.localPosition = new Vector3(config.FieldWidth / 2f, -height / 2f, 0f);
            _ground.localScale = new Vector3(config.FieldWidth + extend * 2f, height + extend * 2f, 1f);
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
            _greatHeroIcon.transform.localScale = Vector3.one * (Config.BattleWorldGreatHeroIconSize / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            _greatHeroOrigin = new Vector3((float)_manager.GreatHeroX, -(float)_manager.GreatHeroY, 0f);
            _greatHeroRoot.localPosition = _greatHeroOrigin;

            var stoneSprite = SpriteLoader.Instance.Get(StoneIconPath);
            _stoneIcon.sprite = stoneSprite;
            _stoneIcon.transform.localScale = Vector3.one * ((float)_manager.StoneRadius * Config.BattleWorldStoneIconRate / Mathf.Max(stoneSprite.bounds.size.x, stoneSprite.bounds.size.y));
            _stoneOrigin = new Vector3((float)_manager.StoneX, -(float)_manager.StoneY, 0f);
            _stoneRoot.localPosition = _stoneOrigin;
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
            // 가운데 코어 자리도 같은 벌집이지만 영웅은 놓을 수 없는 칸이다
            _coreCell = PrefabLoader.Get<FieldCellVisual>(FieldCellVisual.Path);
            _coreCell.CachedTransform.SetParent(_cellRoot, false);
            _coreCell.gameObject.SetActive(true);
            _coreCell.Place(_manager.CoreCell);
            _coreCell.SetColor(_cellUsedColor);
            // 시작 영웅은 StartBattle 안에서 이미 놓였으므로 구독 전에 생긴 유닛의 모습을 여기서 만든다
            for(int i = 0; i < _manager.UnitList.Count; ++i)
            {
                HandleUnitSpawned(_manager.UnitList[i]);
            }
            SetSelection(null, false, -1);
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
            PrefabLoader.Release(_coreCell);
            _coreCell = null;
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
            var headLength = Config.BattleWorldArrowHeadLength * scale;
            isVisible = isVisible && length > headLength;
            _arrowLine.gameObject.SetActive(isVisible);
            _arrowHead.gameObject.SetActive(isVisible);
            if (isVisible == false)
            {
                return;
            }

            var direction = (to - from) / length;
            var headBase = to - direction * headLength;
            _arrowLine.startWidth = Config.BattleWorldArrowWidth * scale;
            _arrowLine.endWidth = Config.BattleWorldArrowWidth * scale;
            _arrowLine.SetPosition(0, from);
            _arrowLine.SetPosition(1, headBase);
            _arrowHead.startWidth = Config.BattleWorldArrowHeadWidth * scale;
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
            line.sortingOrder = Config.BattleWorldArrowSortingOrder;
            return line;
        }

        public void SetSelection(BattleUnit selectedUnit, bool isGreatHeroSelected, int hotCellIndex)
        {
            for(int i = 0; i < _cellList.Count; ++i)
            {
                _cellList[i].SetColor(i == hotCellIndex ? _cellHotColor : IsCellUsed(i) ? _cellUsedColor : _cellFreeColor);
            }

            _selectRing.gameObject.SetActive(selectedUnit != null);
            _rangeCircle.gameObject.SetActive(selectedUnit != null || isGreatHeroSelected);
            if (selectedUnit != null)
            {
                var position = new Vector3((float)selectedUnit.X, -(float)selectedUnit.Y, 0f);
                _selectRing.localPosition = position;
                _selectRing.localScale = Vector3.one * (((float)selectedUnit.Radius + Config.BattleWorldSelectRingMargin) * 2f);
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
                    PlayEffect(hitPath, pair.Key.X, pair.Key.Y, pair.Key.Radius * Config.BattleWorldHitEffectRate);
                }
            }

            _shake = Mathf.Max(0f, _shake - Config.BattleWorldShakeDecay * deltaTime);
            var shakeRange = _fieldRoot.localScale.x * _shake;
            _fieldRoot.position = _fieldOrigin + new Vector3((float)RandomUtil.Range(-0.5d, 0.5d) * shakeRange, (float)RandomUtil.Range(-0.5d, 0.5d) * shakeRange, 0f);

            for(int i = _projectileList.Count - 1; i >= 0; --i)
            {
                var projectile = _projectileList[i];
                if (projectile.IsDone)
                {
                    if (projectile.SplashRadius > 0f)
                    {
                        PlayEffect(projectile.SplashEffectPath, projectile.X, projectile.Y, projectile.SplashRadius * Config.BattleWorldSplashEffectRate);
                        AddShake(Config.BattleWorldSplashShake, Config.BattleWorldSplashShakeLimit);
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
                _stoneHealthText.text = health.ToString();
                _stoneHealthFill.localScale = new Vector3((float)(_manager.StoneHealth / _manager.StoneMaxHealth), 1f, 1f);
            }

            _hitShakeRemain = Mathf.Max(0f, _hitShakeRemain - deltaTime);
            var shake = _hitShakeRemain > 0f ? Mathf.Sin(_hitShakeRemain * 60f) * Config.BattleWorldHitShakeDistance : 0f;
            _stoneRoot.localPosition = _stoneOrigin + Vector3.right * shake;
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
                PlayEffect(EffectHelper.WorldExplosion, unit.X, unit.Y, unit.Radius * Config.BattleWorldBossDeathEffectRate);
                AddShake(Config.BattleWorldBossDeathShake, Config.BattleWorldBossDeathShake);
                return;
            }
            PlayEffect(EffectHelper.WorldPoof, unit.X, unit.Y, unit.Radius * Config.BattleWorldDeathEffectRate);
            AddShake(Config.BattleWorldDeathShake, Config.BattleWorldDeathShakeLimit);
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
                PlayEffect(castPath, unit.X, unit.Y, unit.Radius * Config.BattleWorldCastEffectRate);
            }
        }

        private void HandleUnitHealed(BattleUnit healer, BattleUnit target)
        {
            if (_unitVisualDict.TryGetValue(target, out var visual) == false)
            {
                return;
            }
            var position = new Vector3((float)target.X, -(float)target.Y, 0f);
            var size = (float)target.Radius * Config.BattleWorldHealEffectRate;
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
            PlayEffect(EffectHelper.WorldHit, projectile.X + projectile.DirectionX * Config.BattleWorldMuzzleOffset, projectile.Y + projectile.DirectionY * Config.BattleWorldMuzzleOffset, Config.BattleWorldMuzzleEffectSize);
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
            _hitShakeRemain = Config.BattleWorldHitShakeSeconds;
            PlayEffect(EffectHelper.WorldHit, _manager.StoneX, _manager.StoneY, Config.BattleWorldStoneHitEffectSize);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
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

        public static float TiltRate { get; private set; } = 1f;

        public static Vector3 ToPlane(double x, double y)
        {
            return new Vector3((float)x, -(float)y * TiltRate, 0f);
        }
        private const string StoneIconPath = "summon_stone";

        [SerializeField] private Transform _fieldRoot;
        [SerializeField] private Transform _cellRoot;
        [SerializeField] private Transform _unitRoot;
        [SerializeField] private SpriteRenderer _ground;
        [SerializeField] private SpriteRenderer _dirt;
        [SerializeField] private SpriteRenderer _backdrop;
        [SerializeField] private Transform _stoneRoot;
        [SerializeField] private SpriteRenderer _stoneIcon;
        [SerializeField] private Transform _coreFxRoot;
        [SerializeField] private LineRenderer _arrowLine;
        [SerializeField] private LineRenderer _arrowHead;
        [SerializeField] private Transform _rangeCircle;
        [SerializeField] private Transform _selectRing;
        [SerializeField] private Color[] _floatColorArray;
        [SerializeField] private Color _cellFreeColor = Color.white;
        [SerializeField] private Color _cellHotColor = Color.yellow;

        private Dictionary<BattleUnit, UnitVisual> _unitVisualDict = new Dictionary<BattleUnit, UnitVisual>(64);
        private List<ProjectileVisual> _projectileList = new List<ProjectileVisual>(32);
        private List<FieldCellVisual> _cellList = new List<FieldCellVisual>(16);
        private FieldCellVisual _coreCell;
        private ParticleFx _coreGlow;
        private ParticleFx _breakVfx;
        private ParticleFx _breakEndVfx;
        private Vector3[] _cornerArray = new Vector3[4];
        private BattleManager _manager;
        private Vector3 _stoneOrigin;
        private bool _isArrowReady;
        private float _stoneFlashRemain;
        private bool _isCoreFlashHeld;
        private float _breakShakeElapsed = -1f;
        private float _boingElapsed = -1f;
        private MaterialPropertyBlock _flashBlock;
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private Vector3 _fieldOrigin;
        private float _shake;
        private float _hitShakeRemain;

        public double Bind(RectTransform fieldArea)
        {
            var config = GameRoot.Instance.BattleConfigDataContainer.Data;
            fieldArea.GetWorldCorners(_cornerArray);
            TiltRate = config.ViewTiltRate;
            var screenWidth = _cornerArray[2].x - _cornerArray[1].x;
            var screenHeight = _cornerArray[1].y - _cornerArray[0].y;
            var height = screenHeight / (screenWidth / config.FieldWidth * TiltRate);

            var scale = screenWidth / config.ViewWidth;
            var center = new Vector3((_cornerArray[1].x + _cornerArray[2].x) / 2f, (_cornerArray[0].y + _cornerArray[1].y) / 2f - screenHeight * Config.BattleWorldFieldDropRate, 0f);
            _fieldOrigin = center + new Vector3(-config.FieldWidth * scale / 2f, height * TiltRate * scale / 2f, 0f);
            _cellRoot.localScale = new Vector3(1f, TiltRate, 1f);
            _shake = 0f;
            _fieldRoot.position = _fieldOrigin;
            _fieldRoot.localScale = new Vector3(scale, scale, 1f);
            var extend = config.FieldWidth * 4f;
            _ground.transform.localPosition = new Vector3(config.FieldWidth / 2f, -height * TiltRate / 2f, 0f);
            _ground.size = new Vector2(config.FieldWidth + extend * 2f, height * TiltRate + extend * 2f);
            var dirtSize = _dirt.sprite.bounds.size;
            _dirt.transform.localPosition = _ground.transform.localPosition;
            var radius = Mathf.Min(config.FieldWidth / config.FieldCellWidthDivisor, height / config.FieldCellHeightDivisor);
            var dirtWidth = radius * 8f * Config.BattleWorldDirtRate;
            var dirtHeight = radius * Mathf.Sqrt(3f) * 5f * TiltRate * Config.BattleWorldDirtRate;
            _dirt.transform.localScale = new Vector3(dirtWidth / dirtSize.x, dirtHeight / dirtSize.y, 1f);

            var cam = Camera.main;
            var halfH = cam.orthographicSize;
            var halfW = halfH * cam.aspect;
            var viewCenter = ((Vector2)(cam.transform.position - _fieldOrigin)) / scale;
            var backdropSize = _backdrop.sprite.bounds.size;
            var cover = Mathf.Max(halfW * 2f / scale / backdropSize.x, halfH * 2f / scale / backdropSize.y);
            _backdrop.transform.localScale = new Vector3(cover, cover, 1f);
            _backdrop.transform.localPosition = new Vector3(viewCenter.x, viewCenter.y, 0f);
            return height;
        }

        private static readonly string[] WarmEffectPathArray =
        {
            EffectHelper.WorldHitSword,
            EffectHelper.WorldHitArrow,
            EffectHelper.WorldHitMagic,
            EffectHelper.WorldHeal,
            EffectHelper.WorldTelegraph,
            EffectHelper.WorldPoof,
            EffectHelper.WorldExplosion,
            EffectHelper.WorldMerge,
            EffectHelper.WorldSkillBurst,
            EffectHelper.WorldSkillAura,
        };

        private System.Collections.Generic.HashSet<string> _warmPathSet = new System.Collections.Generic.HashSet<string>();

        private void Prewarm()
        {
            PrefabLoader.Prewarm<UnitVisual>(UnitVisual.Path, Config.PoolUnitVisualCount);
            PrefabLoader.Prewarm<FloatTextVisual>(FloatTextVisual.Path, Config.PoolFloatTextCount, FloatTextVisual.Warm);
            PrefabLoader.Prewarm<ProjectileVisual>(ProjectileVisual.Path, Config.PoolProjectileCount);
            PrefabLoader.Prewarm<UnitHealthBar>(UnitHealthBar.Path, Config.PoolHealthBarCount);
            PrefabLoader.Prewarm<LevelUpFx>(LevelUpFx.Path, Config.PoolLevelUpCount);
            _warmPathSet.Clear();
            for(int i = 0; i < WarmEffectPathArray.Length; ++i)
            {
                _warmPathSet.Add(WarmEffectPathArray[i]);
            }
            foreach (var path in _warmPathSet)
            {
                if (string.IsNullOrEmpty(path) == false)
                {
                    PrefabLoader.Prewarm<ParticleFx>(path, Config.PoolEffectCount);
                }
            }
        }

        public void Begin()
        {
            _manager = BattleHelper.Manager;
            Prewarm();
            EffectHelper.WorldActiveCount = 0;
            _levelUpActive = 0;
            _manager.UnitSpawned += HandleUnitSpawned;
            _manager.UnitRemoved += HandleUnitRemoved;
            _manager.UnitAttacked += HandleUnitAttacked;
            _manager.UnitHealed += HandleUnitHealed;
            _manager.UnitUpgraded += HandleUnitUpgraded;
            _manager.AreaEffectRaised += HandleAreaEffectRaised;
            _manager.ProjectileSpawned += HandleProjectileSpawned;
            _manager.FloatTextRaised += HandleFloatTextRaised;
            _manager.StoneDamaged += HandleStoneDamaged;
            _manager.SkillCast += HandleSkillCast;
            _manager.SkillHit += HandleSkillHit;

            var stage = _manager.Stage;
            _backdrop.sprite = BattleHelper.GetSprite(stage.BackdropPath);
            _ground.sprite = BattleHelper.GetSprite(stage.GroundPath);
            _dirt.sprite = BattleHelper.GetSprite(stage.DirtPath);


            var stoneSprite = SpriteLoader.Instance.Get(StoneIconPath);
            _stoneIcon.sprite = stoneSprite;
            _stoneIcon.transform.localScale = Vector3.one * ((float)_manager.StoneRadius * Config.BattleWorldStoneIconRate / Mathf.Max(stoneSprite.bounds.size.x, stoneSprite.bounds.size.y));
            _stoneOrigin = ToPlane(_manager.StoneX, _manager.StoneY);
            _stoneRoot.localPosition = _stoneOrigin;
            _hitShakeRemain = 0f;
            _stoneRoot.gameObject.SetActive(true);
            ReleaseCoreGlow();
            _coreGlow = PrefabLoader.Get<ParticleFx>(EffectHelper.WorldCoreGlow);
            _coreGlow.CachedTransform.SetParent(_coreFxRoot, false);
            _coreGlow.CachedTransform.localPosition = _stoneIcon.transform.localPosition;
            _coreGlow.gameObject.SetActive(true);
            _coreGlow.Play(stoneSprite.bounds.size.x * _stoneIcon.transform.localScale.x * Config.CoreGlowSizeRate, false);
            _isCoreFlashHeld = false;
            _stoneFlashRemain = 0f;
            _breakShakeElapsed = -1f;
            _boingElapsed = -1f;
            _stoneRoot.localScale = Vector3.one;
            ReleaseBreakVfx();

            for(int i = 0; i < _manager.CellList.Count; ++i)
            {
                var cell = PrefabLoader.Get<FieldCellVisual>(FieldCellVisual.Path);
                cell.CachedTransform.SetParent(_cellRoot, false);
                cell.gameObject.SetActive(true);
                cell.Place(_manager.CellList[i]);
                _cellList.Add(cell);
            }
            _coreCell = PrefabLoader.Get<FieldCellVisual>(FieldCellVisual.Path);
            _coreCell.CachedTransform.SetParent(_cellRoot, false);
            _coreCell.gameObject.SetActive(true);
            _coreCell.Place(_manager.CoreCell);
            _coreCell.SetColor(_cellFreeColor);
            for(int i = 0; i < _manager.UnitList.Count; ++i)
            {
                HandleUnitSpawned(_manager.UnitList[i]);
            }
            SetSelection(null, -1);
        }

        public void End()
        {
            _manager.UnitSpawned -= HandleUnitSpawned;
            _manager.UnitRemoved -= HandleUnitRemoved;
            _manager.UnitAttacked -= HandleUnitAttacked;
            _manager.UnitHealed -= HandleUnitHealed;
            _manager.UnitUpgraded -= HandleUnitUpgraded;
            _manager.AreaEffectRaised -= HandleAreaEffectRaised;
            _manager.ProjectileSpawned -= HandleProjectileSpawned;
            _manager.FloatTextRaised -= HandleFloatTextRaised;
            _manager.StoneDamaged -= HandleStoneDamaged;
            _manager.SkillCast -= HandleSkillCast;
            _manager.SkillHit -= HandleSkillHit;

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
            ReleaseCoreGlow();
            ReleaseBreakVfx();
        }

        public void StopCoreGlow()
        {
            ReleaseCoreGlow();
        }

        private void ReleaseCoreGlow()
        {
            PrefabLoader.Release(_coreGlow);
            _coreGlow = null;
        }

        public Vector2 ToLogic(Vector3 worldPosition)
        {
            var local = _fieldRoot.InverseTransformPoint(worldPosition);
            return new Vector2(local.x, -local.y / TiltRate);
        }

        public Vector3 ToWorld(double x, double y)
        {
            return _fieldRoot.TransformPoint(ToPlane(x, y));
        }

        public Vector3 GetButtonWorld(double x, double y)
        {
            return ToWorld(x, y) + Vector3.up * (Config.BattleWorldButtonLift * _fieldRoot.localScale.x);
        }

        public void PlayCoreBreak(Action onBurst)
        {
            ReleaseBreakVfx();
            _isCoreFlashHeld = true;
            var center = _stoneIcon.transform.position;
            _breakVfx = PlayVfx(EffectHelper.WorldCoreBreak, center);
            _breakShakeElapsed = 0f;
            _boingElapsed = 0f;
            Tween.Delay(Config.CoreBreakFlashSeconds, () => HandleCoreBurst(onBurst)).SetLink(this);
        }

        private ParticleFx PlayVfx(string path, Vector3 position)
        {
            var vfx = PrefabLoader.Get<ParticleFx>(path);
            vfx.Play(_fieldRoot, position, Config.CoreBreakVfxScale);
            return vfx;
        }

        private void ReleaseBreakVfx()
        {
            PrefabLoader.Release(_breakVfx);
            PrefabLoader.Release(_breakEndVfx);
            _breakVfx = null;
            _breakEndVfx = null;
        }

        private void HandleCoreBurst(Action onBurst)
        {
            _isCoreFlashHeld = false;
            _boingElapsed = -1f;
            _breakVfx.StopEmit();
            ReleaseCoreGlow();
            _breakEndVfx = PlayVfx(EffectHelper.WorldCoreBreakEnd, _stoneIcon.transform.position);
            Tween.Value(1f, 0f, Config.CoreBreakShrinkSeconds, t => _stoneRoot.localScale = Vector3.one * t).SetEase(EaseType.OutCubic).SetLink(this)
                .SetOnComplete(() => _stoneRoot.gameObject.SetActive(false));
            foreach (var pair in _unitVisualDict)
            {
                if (pair.Key.IsEnemy)
                {
                    continue;
                }
                var distance = (float)Math.Sqrt(Math.Pow(pair.Key.X - _manager.StoneX, 2d) + Math.Pow(pair.Key.Y - _manager.StoneY, 2d));
                pair.Value.Recall(Config.CoreBreakRecallDelay + distance * Config.CoreBreakRecallStep);
            }
            onBurst?.Invoke();
        }

        private Vector3 GetBoingScale(float time)
        {
            var weightSum = 0f;
            for(int i = 0; i < Config.CoreBreakBoingCycles; ++i)
            {
                weightSum += Mathf.Pow(Config.CoreBreakBoingSlowdown, i);
            }
            for(int i = 0; i < Config.CoreBreakBoingCycles; ++i)
            {
                var duration = Config.CoreBreakBoingSeconds * Mathf.Pow(Config.CoreBreakBoingSlowdown, i) / weightSum;
                if (time >= duration)
                {
                    time -= duration;
                    continue;
                }
                var amplitude = Mathf.Pow(Config.CoreBreakBoingDamping, i);
                var squash = new Vector3(1f + (Config.CoreBreakBoingSquashX - 1f) * amplitude, 1f + (Config.CoreBreakBoingSquashY - 1f) * amplitude, 1f);
                var stretch = new Vector3(1f + (Config.CoreBreakBoingStretchX - 1f) * amplitude, 1f + (Config.CoreBreakBoingStretchY - 1f) * amplitude, 1f);
                var squashEnd = duration * 0.3f;
                var stretchEnd = squashEnd + duration * 0.35f;
                if (time < squashEnd)
                {
                    var u = time / squashEnd - 1f;
                    return Vector3.LerpUnclamped(Vector3.one, squash, 1f + 2.70158f * u * u * u + 1.70158f * u * u);
                }
                if (time < stretchEnd)
                {
                    return Vector3.Lerp(squash, stretch, 0.5f - 0.5f * Mathf.Cos((time - squashEnd) / (stretchEnd - squashEnd) * Mathf.PI));
                }
                return Vector3.Lerp(stretch, Vector3.one, 0.5f - 0.5f * Mathf.Cos((time - stretchEnd) / (duration - stretchEnd) * Mathf.PI));
            }
            return Vector3.one;
        }

        public void AddShake(float amount, float limit)
        {
            _shake = Mathf.Max(_shake, Mathf.Min(limit, _shake + amount));
        }

        public void PlayMerge(BattleUnit unit)
        {
            EffectHelper.PlayWorld(EffectHelper.WorldMerge, _unitRoot, ToPlane(unit.X, unit.Y) + Vector3.up * Config.MergeEffectLift, Config.MergeEffectSize, null, true);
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

        public void SetDragArrow(bool isVisible, double fromX, double fromY, double toX, double toY)
        {
            if (_isArrowReady == false)
            {
                _isArrowReady = true;
                ConfigureArrowLine(_arrowLine);
                ConfigureArrowLine(_arrowHead);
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

        private void ConfigureArrowLine(LineRenderer line)
        {
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 0;
            line.sharedMaterial = _stoneIcon.sharedMaterial;
            line.startColor = _cellHotColor;
            line.endColor = _cellHotColor;
            line.sortingOrder = Config.BattleWorldArrowSortingOrder;
        }

        public void SetSelection(BattleUnit selectedUnit, int hotCellIndex)
        {
            for(int i = 0; i < _cellList.Count; ++i)
            {
                _cellList[i].SetColor(i == hotCellIndex ? _cellHotColor : _cellFreeColor);
            }

            _selectRing.gameObject.SetActive(selectedUnit != null);
            _rangeCircle.gameObject.SetActive(selectedUnit != null);
            if (selectedUnit != null)
            {
                var position = ToPlane(selectedUnit.X, selectedUnit.Y);
                _selectRing.localPosition = position;
                var ringSize = _unitVisualDict.TryGetValue(selectedUnit, out var visual) ? visual.DiscSize * Config.BattleWorldSelectRingRate : (float)selectedUnit.Radius * 2f;
                _selectRing.localScale = new Vector3(1f, TiltRate, 1f) * ringSize;
                _rangeCircle.localPosition = position;
                _rangeCircle.localScale = new Vector3(1f, TiltRate, 1f) * ((float)(selectedUnit.Range + selectedUnit.Radius) * 2f);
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

            if (_breakShakeElapsed >= 0f)
            {
                _breakShakeElapsed += Time.deltaTime;
                var u = _breakShakeElapsed / Config.CoreBreakRumbleSeconds;
                _shake = Mathf.Max(_shake, Config.CoreBreakRumbleAmount * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u)));
                if (u >= 1f)
                {
                    _breakShakeElapsed = -1f;
                }
            }
            if (_boingElapsed >= 0f)
            {
                _boingElapsed += Time.unscaledDeltaTime;
                _stoneRoot.localScale = GetBoingScale(_boingElapsed);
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

            _stoneFlashRemain = Mathf.Max(0f, _stoneFlashRemain - deltaTime);
            SetFlash(_stoneIcon, _isCoreFlashHeld || _stoneFlashRemain > 0f);
            _hitShakeRemain = Mathf.Max(0f, _hitShakeRemain - deltaTime);
            var shake = _hitShakeRemain > 0f ? Mathf.Sin(_hitShakeRemain * 60f) * Config.BattleWorldHitShakeDistance : 0f;
            _stoneRoot.localPosition = _stoneOrigin + Vector3.right * shake;
        }

        private void SetFlash(SpriteRenderer renderer, bool isOn)
        {
            _flashBlock ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_flashBlock);
            _flashBlock.SetFloat(FlashId, isOn ? Config.UnitVisualHitFlash : 0f);
            renderer.SetPropertyBlock(_flashBlock);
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
                PlayEffect(EffectHelper.WorldExplosion, unit.X, unit.Y, unit.Radius * Config.BattleWorldBossDeathEffectRate * Config.BattleWorldDeathEffectScale);
                AddShake(Config.BattleWorldBossDeathShake, Config.BattleWorldBossDeathShake);
                return;
            }
            PlayEffect(EffectHelper.WorldPoof, unit.X, unit.Y, unit.Radius * Config.BattleWorldDeathEffectRate * Config.BattleWorldDeathEffectScale);
            AddShake(Config.BattleWorldDeathShake, Config.BattleWorldDeathShakeLimit);
        }

        private void PlayEffect(string path, double x, double y, double size, bool isScaled = false)
        {
            EffectHelper.PlayWorld(path, _unitRoot, ToPlane(x, y), (float)size, null, isScaled);
        }

        private void HandleStoneDamaged()
        {
            _stoneFlashRemain = Config.UnitVisualHitSeconds;
            _hitShakeRemain = Config.BattleWorldHitShakeSeconds;
            PlayEffect(EffectHelper.WorldHitSword, _manager.StoneX, _manager.StoneY, Config.BattleWorldStoneHitEffectSize);
        }

        private void HandleUnitAttacked(BattleUnit unit)
        {
            _unitVisualDict[unit].PlayAttack();
        }

        private void HandleSkillCast(BattleUnit unit)
        {
            if (unit.IsMythic)
            {
                PlayEffect(EffectHelper.WorldSkillAura, unit.X, unit.Y, unit.Radius * Config.BattleWorldSkillAuraRate);
            }
        }

        private void HandleSkillHit(BattleUnit enemy)
        {
            PlayEffect(EffectHelper.WorldSkillBurst, enemy.X, enemy.Y, enemy.Radius * Config.BattleWorldSkillBurstRate);
        }

        private void HandleAreaEffectRaised(AreaEffectType effect, double x, double y, double radius)
        {
            var path = effect == AreaEffectType.Telegraph ? EffectHelper.WorldTelegraph : effect == AreaEffectType.Poison ? EffectHelper.WorldHitMagic : EffectHelper.WorldExplosion;
            PlayEffect(path, x, y, radius * Config.BattleWorldAreaEffectRate);
            if (effect == AreaEffectType.Shockwave || effect == AreaEffectType.Blast)
            {
                AddShake(Config.BattleWorldSplashShake, Config.BattleWorldSplashShakeLimit);
            }
        }

        private int _levelUpActive;
        private int _levelUpBatch;
        private int _levelUpFrame = -1;

        private void HandleUnitUpgraded(BattleUnit unit)
        {
            if (_levelUpActive >= Config.PoolLevelUpCount)
            {
                return;
            }
            if (_levelUpFrame != Time.frameCount)
            {
                _levelUpFrame = Time.frameCount;
                _levelUpBatch = 0;
            }
            ++_levelUpActive;
            Tween.Delay(_levelUpBatch++ * Config.LevelUpStaggerSeconds, () => PlayLevelUp(unit)).SetScaled().SetLink(this);
        }

        private void PlayLevelUp(BattleUnit unit)
        {
            if (unit.IsDead || _unitVisualDict.ContainsKey(unit) == false)
            {
                --_levelUpActive;
                return;
            }
            var fx = PrefabLoader.Get<LevelUpFx>(LevelUpFx.Path);
            fx.OnReleased = () => --_levelUpActive;
            fx.Play(_fieldRoot, ToWorld(unit.X, unit.Y));
        }

        private void HandleUnitHealed(BattleUnit healer, BattleUnit target)
        {
            if (_unitVisualDict.TryGetValue(healer, out var visual) == false)
            {
                return;
            }
            var side = healer.FacingX < 0d ? -1f : 1f;
            var offset = new Vector3(side * Config.BattleWorldHealCrossX, Config.BattleWorldHealCrossY, 0f) * (float)healer.Radius;
            var size = (float)healer.Radius * Config.BattleWorldHealEffectRate;
            EffectHelper.PlayWorld(EffectHelper.WorldHeal, _unitRoot, ToPlane(healer.X, healer.Y) + offset, size, visual.CachedTransform, false, offset);
        }

        private void HandleProjectileSpawned(BattleProjectile projectile)
        {
            var visual = PrefabLoader.Get<ProjectileVisual>(ProjectileVisual.Path);
            visual.CachedTransform.SetParent(_unitRoot, false);
            visual.gameObject.SetActive(true);
            visual.Bind(projectile);
            _projectileList.Add(visual);
        }

        private void HandleFloatTextRaised(BattleFloatText floatText)
        {
            var visual = PrefabLoader.Get<FloatTextVisual>(FloatTextVisual.Path);
            visual.CachedTransform.SetParent(_unitRoot, false);
            visual.gameObject.SetActive(true);
            visual.Play(floatText, _floatColorArray[(int)floatText.Type]);
        }

    }
}

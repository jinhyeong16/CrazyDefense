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
        private float _gridAlpha = 1f;
        private int _hotCell = -1;
        private GameConfigData Config => GameRoot.Instance.GameConfigDataContainer.Data;

        public const string Path = "World/BattleWorld";

        public static float TiltRate { get; private set; } = 1f;

        public static Vector3 ToPlane(double x, double y)
        {
            return new Vector3((float)x, -(float)y * TiltRate, 0f);
        }
        [SerializeField] private Transform _fieldRoot;
        [SerializeField] private Transform _cellRoot;
        [SerializeField] private Transform _unitRoot;
        [SerializeField] private SpriteRenderer _dirt;
        [SerializeField] private SpriteRenderer _backdrop;
        [SerializeField] private SpriteRenderer _backdropNext;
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
        private Vector3[] _cornerArray = new Vector3[4];
        private BattleManager _manager;
        private bool _isArrowReady;
        private float _defeatShakeElapsed = -1f;
        private Vector3 _fieldOrigin;
        private float _shake;
        private float _scale;
        private float _viewHeight;
        private float _cameraTop;
        private float _cameraTarget;
        private float _scenery;
        private float _topLeftX;
        private float _topY;

        public void Bind(RectTransform fieldArea)
        {
            _manager = BattleHelper.Manager;
            var config = GameRoot.Instance.BattleConfigDataContainer.Data;
            fieldArea.GetWorldCorners(_cornerArray);
            TiltRate = config.ViewTiltRate;
            var screenWidth = _cornerArray[2].x - _cornerArray[1].x;
            var screenHeight = _cornerArray[1].y - _cornerArray[0].y;
            _scale = screenWidth / config.ViewWidth;
            _viewHeight = screenHeight / (_scale * TiltRate);
            _topLeftX = (_cornerArray[1].x + _cornerArray[2].x) / 2f - config.FieldWidth * _scale / 2f;
            _topY = _cornerArray[1].y;
            _shake = 0f;
            _cellRoot.localScale = new Vector3(1f, TiltRate, 1f);
            _fieldRoot.localScale = new Vector3(_scale, _scale, 1f);

            var fieldHeight = (float)_manager.FieldHeight;
            var dirtCenter = new Vector3(config.FieldWidth / 2f, -fieldHeight * TiltRate / 2f, 0f);
            var dirtSize = _dirt.sprite.bounds.size;
            _scenery = _manager.WaveIndex * Config.BattleWorldSceneSegment;
            _dirt.transform.localPosition = dirtCenter;
            var dirtWidth = (float)_manager.GridPitch * config.GridSize * Config.BattleWorldDirtRate;
            var dirtHeight = fieldHeight * TiltRate;
            _dirt.transform.localScale = new Vector3(dirtWidth / dirtSize.x, dirtHeight / dirtSize.y, 1f);

            var cam = Camera.main;
            var halfH = cam.orthographicSize;
            var halfW = halfH * cam.aspect;
            var backdropSize = _backdrop.sprite.bounds.size;
            var cover = Mathf.Max(halfW * 2f / _scale / backdropSize.x, halfH * 2f / _scale / backdropSize.y);
            _backdrop.transform.localScale = new Vector3(cover, cover, 1f);
            _backdropNext.transform.localScale = new Vector3(cover, cover, 1f);
            _cameraTop = GetPlaceCamera();
            _cameraTarget = _cameraTop;
            ApplyCamera();
        }

        private float GetPlaceCamera()
        {
            return (float)_manager.FieldHeight + _viewHeight * Config.BattleWorldFieldDropRate - _viewHeight;
        }

        private float GetPreviewCamera()
        {
            var top = double.MaxValue;
            var bottom = double.MinValue;
            var list = _manager.UnitList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].IsEnemy && list[i].IsDead == false)
                {
                    top = Math.Min(top, list[i].Y);
                    bottom = Math.Max(bottom, list[i].Y);
                }
            }
            return top == double.MaxValue ? GetEnemyGridCamera() : (float)((top + bottom) * 0.5d) - (_topY - Camera.main.transform.position.y) / (_scale * TiltRate);
        }

        private float GetEnemyGridCamera()
        {
            return (float)(_manager.EnemyGridTop + _manager.GridPitch * _manager.GridSize * 0.5d) - _viewHeight * 0.5f;
        }

        private void ApplyCamera()
        {
            _fieldOrigin = new Vector3(_topLeftX, _topY + _cameraTop * TiltRate * _scale, 0f);
            var cam = Camera.main;
            var viewCenter = ((Vector2)(cam.transform.position - _fieldOrigin)) / _scale;
            var height = _backdrop.sprite.bounds.size.y * _backdrop.transform.localScale.y;
            var rate = _scenery / height;
            var index = Mathf.FloorToInt(rate);
            var drop = (rate - index) * height;
            _backdrop.transform.localPosition = new Vector3(viewCenter.x, viewCenter.y - drop, 0f);
            _backdrop.flipY = index % 2 != 0;
            _backdropNext.transform.localPosition = new Vector3(viewCenter.x, viewCenter.y - drop + height, 0f);
            _backdropNext.flipY = index % 2 == 0;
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
            _manager.SkillCast += HandleSkillCast;
            _manager.SkillHit += HandleSkillHit;

            var stage = _manager.Stage;
            _backdrop.sprite = BattleHelper.GetSprite(stage.BackdropPath);
            _backdropNext.sprite = _backdrop.sprite;
            _dirt.sprite = BattleHelper.GetSprite(stage.DirtPath);

            for(int i = 0; i < _manager.CellList.Count; ++i)
            {
                var cell = PrefabLoader.Get<FieldCellVisual>(FieldCellVisual.Path);
                cell.CachedTransform.SetParent(_cellRoot, false);
                cell.gameObject.SetActive(true);
                cell.Place(_manager.CellList[i]);
                _cellList.Add(cell);
            }
            for(int i = 0; i < _manager.UnitList.Count; ++i)
            {
                HandleUnitSpawned(_manager.UnitList[i]);
            }
            _gridAlpha = 1f;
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

        public void PlayDefeat(Action onBurst)
        {
            _defeatShakeElapsed = 0f;
            Tween.Delay(Config.DefeatFlashSeconds, () => HandleDefeat(onBurst)).SetLink(this);
        }

        private void HandleDefeat(Action onBurst)
        {
            var centerX = _manager.FieldWidth * 0.5d;
            var centerY = _manager.MyGridTop + _manager.GridPitch * _manager.GridSize * 0.5d;
            foreach (var pair in _unitVisualDict)
            {
                if (pair.Key.IsEnemy)
                {
                    continue;
                }
                var distance = (float)Math.Sqrt(Math.Pow(pair.Key.X - centerX, 2d) + Math.Pow(pair.Key.Y - centerY, 2d));
                pair.Value.Recall(Config.DefeatRecallDelay + distance * Config.DefeatRecallStep);
            }
            onBurst?.Invoke();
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
            line.sharedMaterial = _dirt.sharedMaterial;
            line.startColor = _cellHotColor;
            line.endColor = _cellHotColor;
            line.sortingOrder = Config.BattleWorldArrowSortingOrder;
        }

        private void RefreshCells()
        {
            for(int i = 0; i < _cellList.Count; ++i)
            {
                var color = i == _hotCell ? _cellHotColor : _cellFreeColor;
                if (i != _hotCell) color.a = GameRoot.Instance.BattleConfigDataContainer.Data.FieldCellFreeAlpha;
                color.a *= _gridAlpha;
                _cellList[i].SetColor(color);
            }
        }

        public void BeginPlaceIn(float fadeSeconds, float gridSeconds)
        {
            _gridAlpha = 0f;
            RefreshCells();
            foreach (var pair in _unitVisualDict)
            {
                if (pair.Key.IsEnemy == false)
                {
                    pair.Value.FadeOut(fadeSeconds);
                }
            }
            Tween.Value(0f, 1f, gridSeconds, t =>
            {
                _gridAlpha = Mathf.Pow(t, Config.PlaceAlphaPower);
                RefreshCells();
            }).SetLink(this).SetScaled();
        }

        public void AppearUnit(BattleUnit unit)
        {
            if (_unitVisualDict.TryGetValue(unit, out var visual))
            {
                visual.Appear(Config.PlaceUnitSeconds, Config.PlaceAlphaPower);
            }
        }

        public void SetSelection(BattleUnit selectedUnit, int hotCellIndex)
        {
            _hotCell = hotCellIndex;
            RefreshCells();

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

            if (_defeatShakeElapsed >= 0f)
            {
                _defeatShakeElapsed += Time.deltaTime;
                var u = _defeatShakeElapsed / Config.DefeatRumbleSeconds;
                _shake = Mathf.Max(_shake, Config.DefeatRumbleAmount * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u)));
                if (u >= 1f)
                {
                    _defeatShakeElapsed = -1f;
                }
            }
            _shake = Mathf.Max(0f, _shake - Config.BattleWorldShakeDecay * deltaTime);
            UpdateCamera(Time.unscaledDeltaTime);
            _cellRoot.gameObject.SetActive(_manager.Step == BattleStepType.Place && _gridAlpha > 0f);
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
        }

        private void UpdateCamera(float deltaTime)
        {
            if (_manager.IsFightStep)
            {
                _cameraTarget = GetFightCamera();
            }
            else
            {
                _cameraTarget = _manager.IsPreview ? GetPreviewCamera() : GetPlaceCamera();
            }
            UpdateScenery(deltaTime);
            var follow = _manager.IsFightStep ? Config.BattleWorldCameraFollowRate : Config.BattleWorldCameraMoveRate;
            _cameraTop = Mathf.MoveTowards(_cameraTop, _cameraTarget, Mathf.Max(Mathf.Abs(_cameraTarget - _cameraTop) * follow, Config.BattleWorldCameraMinimumSpeed) * deltaTime);
            ApplyCamera();
        }

        private void UpdateScenery(float deltaTime)
        {
            _scenery = Mathf.MoveTowards(_scenery, _manager.WaveIndex * Config.BattleWorldSceneSegment, Config.BattleWorldSceneSpeed * deltaTime);
        }

        private float GetFightCamera()
        {
            var front = double.MaxValue;
            var target = 0d;
            var list = _manager.UnitList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].IsEnemy == false && list[i].IsDead == false && list[i].IsHealer == false && list[i].Y < front)
                {
                    front = list[i].Y;
                }
            }
            if (front == double.MaxValue)
            {
                return _cameraTop;
            }
            var near = double.MinValue;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].IsEnemy && list[i].IsDead == false && list[i].Y > near && list[i].Y < front)
                {
                    near = list[i].Y;
                }
            }
            target = near == double.MinValue ? front : (front + near) * 0.5d;
            return Mathf.Clamp((float)target - _viewHeight * (0.5f + Config.BattleWorldFightLead),GetEnemyGridCamera() - _viewHeight * Config.BattleWorldFieldDropRate, GetPlaceCamera());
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

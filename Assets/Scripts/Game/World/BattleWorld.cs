using System;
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

        // 땅을 비스듬히 내려다보는 시점. 땅 위 세로 거리를 이 비율로 줄여 보이고, 그림은 그대로 세워 둔다
        public static float TiltRate { get; private set; } = 1f;

        public static Vector3 ToPlane(double x, double y)
        {
            return new Vector3((float)x, -(float)y * TiltRate, 0f);
        }
        private const string StoneIconPath = "summon_stone";

        [SerializeField] private Transform _fieldRoot;
        [SerializeField] private Transform _cellRoot;
        [SerializeField] private Transform _unitRoot;
        [SerializeField] private Transform _ground;
        [SerializeField] private Transform _dirt;
        [SerializeField] private Transform _backdrop;
        [SerializeField] private Transform _greatHeroRoot;
        [SerializeField] private SpriteRenderer _greatHeroIcon;
        [SerializeField] private Transform _stoneRoot;
        [SerializeField] private SpriteRenderer _stoneIcon;
        [FormerlySerializedAs("_greatHeroHealthFill")] [SerializeField] private Transform _stoneHealthFill;
        [FormerlySerializedAs("_greatHeroHealthText")] [SerializeField] private TextMeshPro _stoneHealthText;
        [SerializeField] private Transform _rangeCircle;
        [SerializeField] private Transform _selectRing;
        [SerializeField] private SpriteRenderer _coreRays;
        [SerializeField] private SpriteRenderer _coreGlow;
        [SerializeField] private Color[] _floatColorArray;
        [SerializeField] private Color _cellFreeColor = Color.white;
        [SerializeField] private Color _cellHotColor = Color.yellow;

        private Dictionary<BattleUnit, UnitVisual> _unitVisualDict = new Dictionary<BattleUnit, UnitVisual>(64);
        private List<ProjectileVisual> _projectileList = new List<ProjectileVisual>(32);
        private List<FieldCellVisual> _cellList = new List<FieldCellVisual>(16);
        private FieldCellVisual _coreCell;
        private Vector3[] _cornerArray = new Vector3[4];
        private BattleManager _manager;
        private Vector3 _stoneOrigin;
        private float _stoneFlashRemain;
        private float _greatHeroFlashRemain;
        private bool _isCoreFlashHeld;
        private float _rumbleRemain;
        private float _chargeRate;
        private Vector3 _greatHeroIconOrigin;
        private float _rumbleTotal;
        private MaterialPropertyBlock _flashBlock;
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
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
            TiltRate = config.ViewTiltRate;
            var screenWidth = _cornerArray[2].x - _cornerArray[1].x;
            var screenHeight = _cornerArray[1].y - _cornerArray[0].y;
            var height = screenHeight / (screenWidth / config.FieldWidth * TiltRate);

            // 화면 가로에 전장 ViewWidth 만큼이 담긴다. 전장은 가운데에 놓이고 바깥은 바닥이 이어진다
            var scale = screenWidth / config.ViewWidth;
            // 사용자는 화면 중앙에서 중앙 하단을 주로 보므로 전장을 장면 높이의 일부만큼 아래로 내린다
            var center = new Vector3((_cornerArray[1].x + _cornerArray[2].x) / 2f, (_cornerArray[0].y + _cornerArray[1].y) / 2f - screenHeight * Config.BattleWorldFieldDropRate, 0f);
            _fieldOrigin = center + new Vector3(-config.FieldWidth * scale / 2f, height * TiltRate * scale / 2f, 0f);
            _cellRoot.localScale = new Vector3(1f, TiltRate, 1f);
            _shake = 0f;
            _fieldRoot.position = _fieldOrigin;
            _fieldRoot.localScale = new Vector3(scale, scale, 1f);
            // 악마가 화면 밖에서 걸어 들어오므로 바닥을 사방으로 늘려 둔다
            var extend = config.FieldWidth * 4f;
            // 바닥 풀은 타일로 깔아 어디까지 늘려도 늘어지지 않고, 흙은 전장 칸이 놓인 영역만 덮는다
            _ground.localPosition = new Vector3(config.FieldWidth / 2f, -height * TiltRate / 2f, 0f);
            _ground.GetComponent<SpriteRenderer>().size = new Vector2(config.FieldWidth + extend * 2f, height * TiltRate + extend * 2f);
            var dirtSize = _dirt.GetComponent<SpriteRenderer>().sprite.bounds.size;
            _dirt.localPosition = _ground.localPosition;
            // 흙은 큰 육각형 벌집(가로 8칸 반지름, 세로 5칸 높이)을 타원 가장자리까지 넉넉히 덮는다
            var radius = Mathf.Min(config.FieldWidth / config.FieldCellWidthDivisor, height / config.FieldCellHeightDivisor);
            var dirtWidth = radius * 8f * Config.BattleWorldDirtRate;
            var dirtHeight = radius * Mathf.Sqrt(3f) * 5f * TiltRate * Config.BattleWorldDirtRate;
            _dirt.localScale = new Vector3(dirtWidth / dirtSize.x, dirtHeight / dirtSize.y, 1f);

            // 풀과 나무를 한 장으로 그린 배경을 화면 전체(UI 뒤 포함)에 덮는다. 비율이 다르면 가장자리가 잘린다
            var cam = Camera.main;
            var halfH = cam.orthographicSize;
            var halfW = halfH * cam.aspect;
            var viewCenter = ((Vector2)(cam.transform.position - _fieldOrigin)) / scale;
            var backdropSize = _backdrop.GetComponent<SpriteRenderer>().sprite.bounds.size;
            var cover = Mathf.Max(halfW * 2f / scale / backdropSize.x, halfH * 2f / scale / backdropSize.y);
            _backdrop.localScale = new Vector3(cover, cover, 1f);
            _backdrop.localPosition = new Vector3(viewCenter.x, viewCenter.y, 0f);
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
            _manager.GreatHeroAttacked += HandleGreatHeroAttacked;
            _greatHeroIconOrigin = _greatHeroIcon.transform.localPosition;

            var sprite = BattleHelper.GetGreatHeroSprite();
            _greatHeroIcon.sprite = sprite;
            // 병사 배율은 256 칸 기준이고 그림은 칸의 일부만 채운다. 대영웅 그림은 통째로 몸이라 같은 기준으로 맞춘다
            _greatHeroIcon.transform.localScale = Vector3.one * (Config.UnitVisualGreatHeroIconScale * UnitSpriteAnim.CellPixels / sprite.rect.width * Config.UnitVisualCellFillRate);
            _greatHeroRoot.localPosition = ToPlane(_manager.GreatHeroX, _manager.GreatHeroY);

            var stoneSprite = SpriteLoader.Instance.Get(StoneIconPath);
            _stoneIcon.sprite = stoneSprite;
            _stoneIcon.transform.localScale = Vector3.one * ((float)_manager.StoneRadius * Config.BattleWorldStoneIconRate / Mathf.Max(stoneSprite.bounds.size.x, stoneSprite.bounds.size.y));
            _stoneOrigin = ToPlane(_manager.StoneX, _manager.StoneY);
            _stoneRoot.localPosition = _stoneOrigin;
            _lastHealth = -1;
            _hitShakeRemain = 0f;
            _stoneRoot.gameObject.SetActive(true);
            _isCoreFlashHeld = false;
            _stoneFlashRemain = 0f;
            _greatHeroFlashRemain = 0f;
            _rumbleRemain = 0f;
            _chargeRate = 0f;
            _coreRays.gameObject.SetActive(false);
            _coreGlow.gameObject.SetActive(false);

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
            _coreCell.SetColor(_cellFreeColor);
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
            _manager.GreatHeroAttacked -= HandleGreatHeroAttacked;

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
            return new Vector2(local.x, -local.y / TiltRate);
        }

        public Vector3 ToWorld(double x, double y)
        {
            return _fieldRoot.TransformPoint(ToPlane(x, y));
        }

        // 병사 머리 위에 뜨는 버튼 자리. 발밑 기준 위치에서 그림 키만큼 올린다
        public Vector3 GetButtonWorld(double x, double y)
        {
            return ToWorld(x, y) + Vector3.up * (Config.BattleWorldButtonLift * _fieldRoot.localScale.x);
        }

        // 코어가 부서진다: 코어가 붉게 달아오르며 빛줄기가 뻗고 땅이 떨리다가, 펑 터지며 영웅이 모두 회수된다. 대영웅은 그 자리에 선다
        public void PlayCoreBreak()
        {
            var seconds = Config.CoreBreakFlashSeconds;
            _isCoreFlashHeld = true;
            _chargeRate = 0f;
            var center = _stoneIcon.transform.position;
            _coreRays.transform.position = center;
            _coreGlow.transform.position = center;
            _coreRays.gameObject.SetActive(true);
            _coreGlow.gameObject.SetActive(true);
            Tween.Value(0f, 1f, seconds, t =>
            {
                _chargeRate = t;
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * seconds * 30f);
                SetCoreFx(_coreRays, Config.CoreBreakRaySize * (0.35f + 0.65f * t), Config.CoreBreakRayAlpha * t, new Color(1f, 0.55f, 0.5f), t * seconds * Config.CoreBreakRaySpin);
                SetCoreFx(_coreGlow, Config.CoreBreakGlowSize * (0.3f + 0.4f * t) * (0.92f + 0.08f * pulse), 0.2f + 0.6f * t, new Color(1f, 0.8f, 0.75f), 0f);
            }).SetEase(EaseType.InQuad).SetLink(this).SetOnComplete(HandleCoreBurst);
            foreach (var pair in _unitVisualDict)
            {
                if (pair.Key.IsEnemy)
                {
                    continue;
                }
                var distance = (float)Math.Sqrt(Math.Pow(pair.Key.X - _manager.StoneX, 2d) + Math.Pow(pair.Key.Y - _manager.StoneY, 2d));
                pair.Value.Recall(Config.CoreBreakFlashSeconds + Config.CoreBreakRecallDelay + distance * Config.CoreBreakRecallStep);
            }
        }

        private void HandleCoreBurst()
        {
            _isCoreFlashHeld = false;
            _chargeRate = 0f;
            _stoneRoot.gameObject.SetActive(false);
            // 모였던 빛이 한꺼번에 터지고 곧바로 사그라든다
            var rayStart = _coreRays.transform.localScale.x;
            Tween.Value(0f, 1f, Config.CoreBreakBurstSeconds, t =>
            {
                SetCoreFx(_coreGlow, Config.CoreBreakGlowSize * (1f + 1.6f * t), 1f - t, Color.white, 0f);
                SetCoreFx(_coreRays, rayStart * (1f + 0.5f * t), Config.CoreBreakRayAlpha * (1f - t), new Color(1f, 0.55f, 0.5f), 0f);
            }).SetEase(EaseType.OutQuad).SetLink(this).SetScaled().SetOnComplete(() =>
            {
                _coreRays.gameObject.SetActive(false);
                _coreGlow.gameObject.SetActive(false);
            });
            _rumbleTotal = Config.CoreBreakRumbleSeconds;
            _rumbleRemain = _rumbleTotal;
            for(int i = 0; i < Config.CoreBreakExplosionCount; ++i)
            {
                var x = _manager.StoneX + RandomUtil.Range(-Config.CoreBreakExplosionSpread, Config.CoreBreakExplosionSpread) * (i == 0 ? 0d : 1d);
                var y = _manager.StoneY + RandomUtil.Range(-Config.CoreBreakExplosionSpread, Config.CoreBreakExplosionSpread) * (i == 0 ? 0d : 1d);
                var size = Config.CoreBreakExplosionSize * (i == 0 ? 1.3f : 0.8f);
                var path = i % 2 == 0 ? EffectHelper.WorldExplosion : EffectHelper.WorldPoof;
                Tween.Delay(i * Config.CoreBreakExplosionStep, () => PlayEffect(path, x, y, size, true)).SetLink(this).SetScaled();
            }
            var ring = Instantiate(_selectRing, _fieldRoot);
            ring.gameObject.SetActive(true);
            var ringRenderer = ring.GetComponentInChildren<SpriteRenderer>();
            ring.localPosition = ToPlane(_manager.StoneX, _manager.StoneY);
            ringRenderer.color = Color.white;
            Tween.Value(0f, 1f, Config.CoreBreakRingSeconds, t =>
            {
                ring.localScale = new Vector3(1f, TiltRate, 1f) * (Config.CoreBreakRingSize * t);
                var color = Color.white;
                color.a = 1f - t;
                ringRenderer.color = color;
            }).SetEase(EaseType.OutQuad).SetLink(ring.gameObject).SetScaled().SetOnComplete(() => Destroy(ring.gameObject));
        }

        private void SetCoreFx(SpriteRenderer renderer, float size, float alpha, Color color, float angle)
        {
            color.a = alpha;
            renderer.color = color;
            renderer.transform.localScale = new Vector3(size, size, 1f);
            if (angle != 0f)
            {
                renderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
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
                _cellList[i].SetColor(i == hotCellIndex ? _cellHotColor : _cellFreeColor);
            }

            _selectRing.gameObject.SetActive(selectedUnit != null);
            _rangeCircle.gameObject.SetActive(selectedUnit != null || isGreatHeroSelected);
            if (selectedUnit != null)
            {
                var position = ToPlane(selectedUnit.X, selectedUnit.Y);
                _selectRing.localPosition = position;
                var ringSize = _unitVisualDict.TryGetValue(selectedUnit, out var visual) ? visual.DiscSize * Config.BattleWorldSelectRingRate : (float)selectedUnit.Radius * 2f;
                _selectRing.localScale = new Vector3(1f, TiltRate, 1f) * ringSize;
                _rangeCircle.localPosition = position;
                _rangeCircle.localScale = new Vector3(1f, TiltRate, 1f) * ((float)(selectedUnit.Range + selectedUnit.Radius) * 2f);
                return;
            }
            if (isGreatHeroSelected)
            {
                _rangeCircle.localPosition = _greatHeroRoot.localPosition;
                _rangeCircle.localScale = new Vector3(1f, TiltRate, 1f) * (GameRoot.Instance.GreatHero.Range * 2f);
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

            if (_chargeRate > 0f)
            {
                var pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 40f);
                _shake = Mathf.Max(_shake, Config.CoreBreakRumbleAmount * Config.CoreBreakChargeRumble * _chargeRate * pulse);
            }
            if (_rumbleRemain > 0f)
            {
                // 쿠구구궁: 가라앉으며 일렁이는 긴 진동. 느려진 시간과 상관없이 실제 시간으로 센다
                _rumbleRemain -= Time.unscaledDeltaTime;
                var pulse = 0.65f + 0.35f * Mathf.Sin((_rumbleTotal - _rumbleRemain) * Config.CoreBreakRumblePulse);
                _shake = Mathf.Max(_shake, Config.CoreBreakRumbleAmount * pulse * Mathf.Clamp01(_rumbleRemain / _rumbleTotal));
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

            _greatHeroRoot.localPosition = ToPlane(_manager.GreatHeroX, _manager.GreatHeroY);
            _greatHeroIcon.flipX = _manager.GreatHeroFacingX < 0d;
            _stoneFlashRemain = Mathf.Max(0f, _stoneFlashRemain - deltaTime);
            _greatHeroFlashRemain = Mathf.Max(0f, _greatHeroFlashRemain - deltaTime);
            SetFlash(_stoneIcon, _isCoreFlashHeld || _stoneFlashRemain > 0f);
            SetFlash(_greatHeroIcon, _greatHeroFlashRemain > 0f);
            _hitShakeRemain = Mathf.Max(0f, _hitShakeRemain - deltaTime);
            var shake = _hitShakeRemain > 0f ? Mathf.Sin(_hitShakeRemain * 60f) * Config.BattleWorldHitShakeDistance : 0f;
            var jitter = new Vector3((float)RandomUtil.Range(-1d, 1d), (float)RandomUtil.Range(-1d, 1d), 0f) * (_chargeRate * Config.BattleWorldHitShakeDistance);
            _stoneRoot.localPosition = _stoneOrigin + Vector3.right * shake + jitter;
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
                PlayEffect(EffectHelper.WorldExplosion, unit.X, unit.Y, unit.Radius * Config.BattleWorldBossDeathEffectRate);
                AddShake(Config.BattleWorldBossDeathShake, Config.BattleWorldBossDeathShake);
                return;
            }
            PlayEffect(EffectHelper.WorldPoof, unit.X, unit.Y, unit.Radius * Config.BattleWorldDeathEffectRate);
            AddShake(Config.BattleWorldDeathShake, Config.BattleWorldDeathShakeLimit);
        }

        private void PlayEffect(string path, double x, double y, double size, bool isScaled = false)
        {
            EffectHelper.PlayWorld(path, _unitRoot, ToPlane(x, y), (float)size, null, isScaled);
        }

        // 대영웅이 휘두를 때 맞는 쪽으로 몸을 찌르듯 내밀었다 돌아온다
        private void HandleGreatHeroAttacked(BattleUnit target)
        {
            var dx = (float)(target.X - _manager.GreatHeroX);
            var dy = (float)(target.Y - _manager.GreatHeroY);
            var length = Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dy * dy));
            var push = new Vector3(dx / length, -dy / length * TiltRate, 0f) * (GameRoot.Instance.GreatHero.Radius * Config.BattleWorldGreatHeroLunge);
            Tween.Kill(_greatHeroIcon);
            Tween.Value(0f, 1f, Config.UnitVisualLungeSeconds, t => _greatHeroIcon.transform.localPosition = _greatHeroIconOrigin + push * Mathf.Sin(t * Mathf.PI)).SetLink(_greatHeroIcon);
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
            var position = ToPlane(target.X, target.Y);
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
            _stoneFlashRemain = Config.UnitVisualHitSeconds;
            _greatHeroFlashRemain = Config.UnitVisualHitSeconds;
            _hitShakeRemain = Config.BattleWorldHitShakeSeconds;
            PlayEffect(EffectHelper.WorldHit, _manager.StoneX, _manager.StoneY, Config.BattleWorldStoneHitEffectSize);
        }
    }
}

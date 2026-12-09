using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.Utility;

namespace Game.Battle
{
    public class SpinOutcome
    {
        public List<RoulettePattern> PatternList = new List<RoulettePattern>(8);
        public bool IsJackpot;
        public int UnitCount;
        public int CoinCount;
    }

    public partial class BattleManager : BaseManager, IGameUpdate
    {
        private struct SummonEntry
        {
            public HeroData Hero;
            public double Delay;
            public RouletteCell Cell;
        }

        private BattleConfigData _config;
        private SpawnConfigData _spawn;
        private MonsterConfigData _monster;
        private ChapterStageData _chapterStage;
        private EnemyData _burstEnemy;
        private Dictionary<(EnemyTierType, int), EnemyData> _stageEnemyDict = new Dictionary<(EnemyTierType, int), EnemyData>(16);
        private List<BattleZone> _zoneList = new List<BattleZone>(16);
        private RouletteConfigData _rouletteConfig;
        private HeroConfigData _heroConfig;
        private GreatHeroData _greatHero;
        private List<BattleUnit> _unitList = new List<BattleUnit>(64);
        private const int GridSize = 1024;
        private int[] _gridHead = new int[GridSize];
        private int[] _gridNext = new int[512];
        private Dictionary<int, List<AbilityMod>> _abilityModDict = new Dictionary<int, List<AbilityMod>>(32);
        private List<BattleUnit> _allyList = new List<BattleUnit>(32);
        private List<BattleUnit> _enemyList = new List<BattleUnit>(256);
        private List<BattleUnit> _workList = new List<BattleUnit>(16);
        private List<BattleProjectile> _projectileList = new List<BattleProjectile>(32);
        private List<BattleSpawn> _spawnList = new List<BattleSpawn>(256);
        private List<SpawnKindData> _openKindList = new List<SpawnKindData>(8);
        private Dictionary<(int, int), int> _craftCountDict = new Dictionary<(int, int), int>(128);
        private int[] _cellOrder;
        private List<SummonEntry> _summonList = new List<SummonEntry>(16);
        private List<FieldCell> _cellList = new List<FieldCell>(16);        private List<HeroData> _heroWorkList = new List<HeroData>(32);
        private Dictionary<int, int> _upgradeIdLevelDict = new Dictionary<int, int>(4);
        private BattleUnit[] _benchArray;
        private SpinOutcome _spinOutcome = new SpinOutcome();
        private int[,] _grid = new int[RouletteEvaluator.RowCount, RouletteEvaluator.ColumnCount];
        private int _uidSeed;
        private int _spinCount;
        private int _dryCount;
        private double _stageMultiplier;
        private double _mythicMultiplier;
        private double _battleSeconds;
        private double _waveHealthScale;
        private double _waveAttackScale;
        private int _mainDirection;
        private double _tauntSeconds;
        private double _teamAttack;
        private double _teamSpeed;
        private double _teamMana;
        private double _enemyDefenseDown;
        private double _teamHealth;
        private double _appliedTeamHealth;
        private List<HealSong> _songList = new List<HealSong>(8);
        private double _enemySlow;
        private double _greatHeroCooldown;
        private bool _hasGreatHeroOrder;
        private double _greatHeroHoldRemain;
        private double _greatHeroOrderX;
        private double _greatHeroOrderY;
        private double _heroWeightTotal;

        public event Action<BattleUnit> UnitSpawned;
        public event Action<AreaEffectType, double, double, double> AreaEffectRaised;
        public event Action<BattleUnit> UnitRemoved;
        public event Action<BattleUnit> UnitAttacked;
        public event Action<BattleUnit, BattleUnit> UnitHealed;
        public event Action<BattleProjectile> ProjectileSpawned;
        public event Action<BattleFloatText> FloatTextRaised;
        public event Action<string, string> BannerRaised;
        public event Action<BattleRewardOffer> RewardOffered;
        public event Action<bool, int> Ended;

        public string RewardText { get; private set; }
        public event Action StoneDamaged;
        public event Action<BattleUnit> GreatHeroAttacked;
        public event Action<BattleUnit, int, RouletteCell> HeroSummoned;
        public event Action<BattleUnit> HeroMerged;

        public StageData Stage { get; private set; }
        public int StageNumber { get; private set; }
        public BattlePhaseType Phase { get; private set; }
        public BattleRewardOffer RewardOffer { get; private set; }
        public bool IsPaused { get; set; }
        public bool IsIntro { get; private set; }
        public bool IsSpinning { get; private set; }
        public bool IsFreeSpin { get; private set; }
        public int Revision { get; private set; }
        public int Coin { get; private set; }
        public int WaveIndex { get; private set; }
        public int LuckLevel { get; private set; }
        public double FieldHeight { get; private set; }
        public double WaveSeconds { get; private set; }
        public double StoneHealth { get; private set; }
        public FieldCell CoreCell { get; private set; }
        public double StoneX { get; private set; }
        public double StoneY { get; private set; }
        public double StoneRadius { get; private set; }
        public double GreatHeroX { get; private set; }
        public double GreatHeroFacingX { get; private set; } = 1d;
        public double GreatHeroY { get; private set; }
        public double GreatHeroHomeX { get; private set; }
        public double GreatHeroHomeY { get; private set; }
        public double UltimateSeconds { get; private set; }

        public IReadOnlyList<BattleUnit> UnitList => _unitList;
        public IReadOnlyList<BattleUnit> BenchList => _benchArray;
        public IReadOnlyList<FieldCell> CellList => _cellList;
        public int[,] Grid => _grid;
        public int ChapterStage => (StageNumber - 1) % _config.ChapterStageCount + 1;
        public int WaveCount => Stage.WaveCount;
        public double WaveLength => _spawn.WaveSeconds;
        public int WaveEnemyTotal { get; private set; }
        public int WaveEnemyLeft
        {
            get
            {
                var count = _spawnList.Count;
                for(int i = 0; i < _unitList.Count; ++i)
                {
                    if (_unitList[i].IsEnemy && _unitList[i].IsDead == false)
                    {
                        ++count;
                    }
                }
                return count;
            }
        }
        public double FieldWidth => _config.FieldWidth;
        public int SpinCost => _rouletteConfig.SpinCost + _spinCount * _rouletteConfig.SpinCostIncrease;
        public int LuckCost => (int)Math.Round(_rouletteConfig.LuckBaseCost * (1d + LuckLevel * _rouletteConfig.LuckCostGrowth));
        public bool IsLuckMax => LuckLevel >= _rouletteConfig.LuckMaxLevel;
        public bool IsFighting => Phase == BattlePhaseType.Wave;
        public bool CanAct => IsFighting && IsPaused == false && IsIntro == false;
        public bool IsLocked => IsSpinning || IsIntro;
        public bool CanSpin => CanAct && IsSpinning == false && SpinBlock == SpinBlockType.None;
        public int HeroCount => CountField();
        public int MaxHeroCount => _config.MaxHeroCount;
        public bool IsHeroFull => HeroCount + _summonList.Count >= _config.MaxHeroCount;
        public SpinBlockType SpinBlock => IsHeroFull ? SpinBlockType.Full : IsFreeSpin == false && Coin < SpinCost ? SpinBlockType.Coin : SpinBlockType.None;
        public double NoticeX => _config.FieldWidth / 2d;
        public double NoticeY => FieldHeight * 0.08d;
        public double StoneMaxHealth => _config.SummonStoneHealth;
        public double DryRate => Math.Min(_rouletteConfig.FailCap, _dryCount * (double)_rouletteConfig.FailStep);

        public void StartBattle(int stageNumber, double fieldHeight)
        {
            var root = GameRoot.Instance;
            _config = root.BattleConfigDataContainer.Data;
            _spawn = root.SpawnConfigDataContainer.Data;
            _monster = root.MonsterConfigDataContainer.Data;
            _rouletteConfig = root.RouletteConfigDataContainer.Data;
            _heroConfig = root.HeroConfigDataContainer.Data;
            _greatHero = root.GreatHero;
            StageNumber = stageNumber;
            Stage = root.StageDataContainer.Get((stageNumber - 1) / _config.ChapterStageCount + 1);
            _stageMultiplier = Math.Pow(_config.StageMultiplier, stageNumber - 1);
            _chapterStage = root.ChapterStageDataContainer.Get(ChapterStage);
            BuildStageEnemies();
            _zoneList.Clear();

            for(int i = _unitList.Count - 1; i >= 0; --i)
            {
                UnitRemoved?.Invoke(_unitList[i]);
            }
            _unitList.Clear();
            _allyList.Clear();
            _abilityModDict.Clear();
            _enemyList.Clear();
            for(int i = 0; i < _projectileList.Count; ++i)
            {
                _projectileList[i].IsDone = true;
            }
            _projectileList.Clear();
            _spawnList.Clear();
            _summonList.Clear();
            _upgradeIdLevelDict.Clear();
            _craftCountDict.Clear();
            _benchArray = new BattleUnit[_config.BenchCount];

            FieldHeight = fieldHeight;
            BuildCells();

            _heroWeightTotal = 0d;
            var heroList = root.HeroDataContainer.RouletteHeroList;
            for(int i = 0; i < heroList.Count; ++i)
            {
                _heroWeightTotal += heroList[i].RouletteWeight;
            }

            Coin = _config.StartCoin;
            IsFreeSpin = true;
            IsSpinning = false;
            IsPaused = false;
            IsIntro = true;
            _spinCount = 0;
            _dryCount = 0;
            LuckLevel = 0;
            WaveIndex = 0;
            WaveSeconds = 0d;
            _mythicMultiplier = 1d;
            _greatHeroCooldown = 0d;
            _hasGreatHeroOrder = false;
            _battleSeconds = 0d;
            _tauntSeconds = 0d;
            _teamHealth = 0d;
            _appliedTeamHealth = 0d;
            _songList.Clear();
            StoneHealth = _config.SummonStoneHealth;
            UltimateSeconds = _greatHero.UltimateStartCooldown;
            RewardOffer = null;

            for(int row = 0; row < RouletteEvaluator.RowCount; ++row)
            {
                for(int column = 0; column < RouletteEvaluator.ColumnCount; ++column)
                {
                    _grid[row, column] = RollSymbol();
                }
            }

            Phase = BattlePhaseType.Wave;
            BeginWave();
            for(int i = 0; i < _config.StartHeroCount; ++i)
            {
                var grade = RandomUtil.PickWeighted(root.GradeDataContainer.AllValueList, x => x.StartRate);
                GainHero(RandomUtil.Pick(root.HeroDataContainer.GetGradeList(grade.GradeType)));
            }
            Touch();
        }

        public void EndIntro()
        {
            IsIntro = false;
            Touch();
        }

        public void StopBattle()
        {
            Phase = BattlePhaseType.None;
        }

        public int GetUpgradeLevel(int upgradeId)
        {
            return _upgradeIdLevelDict.TryGetValue(upgradeId, out var level) ? level : 0;
        }

        public int GetUpgradeCost(UpgradeData upgrade)
        {
            return (int)Math.Round(upgrade.BaseCost * (1d + GetUpgradeLevel(upgrade.Id) * upgrade.CostGrowth));
        }

        public double GetLuckRate(GradeData grade)
        {
            return grade.LuckRateMinimum + (grade.LuckRateMaximum - grade.LuckRateMinimum) * LuckLevel / _rouletteConfig.LuckMaxLevel;
        }

        public bool Upgrade(UpgradeData upgrade)
        {
            var level = GetUpgradeLevel(upgrade.Id);
            var cost = GetUpgradeCost(upgrade);
            if (CanAct == false || level >= upgrade.MaxLevel || Coin < cost)
            {
                return false;
            }

            var before = GetLevelMultiplier(upgrade.Id);
            Coin -= cost;
            _upgradeIdLevelDict[upgrade.Id] = level + 1;
            var rate = GetLevelMultiplier(upgrade.Id) / before;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                ScaleHealth(_unitList[i], upgrade.Id, rate);
            }
            for(int i = 0; i < _benchArray.Length; ++i)
            {
                ScaleHealth(_benchArray[i], upgrade.Id, rate);
            }
            RaiseUpgraded();
            return true;
        }

        public bool UpgradeLuck()
        {
            var cost = LuckCost;
            if (CanAct == false || IsLuckMax || Coin < cost)
            {
                return false;
            }
            Coin -= cost;
            ++LuckLevel;
            RaiseUpgraded();
            return true;
        }

        public RouletteReach BeginSpin()
        {
            if (IsFreeSpin)
            {
                IsFreeSpin = false;
            }
            else
            {
                Coin -= SpinCost;
                ++_spinCount;
            }
            IsSpinning = true;
            RollGrid();
            Touch();
            return RouletteEvaluator.FindReach(_grid, _rouletteConfig.ReachMissRate);
        }

        public SpinOutcome CompleteSpin()
        {
            var root = GameRoot.Instance;
            var outcome = _spinOutcome;
            outcome.UnitCount = 0;
            outcome.CoinCount = 0;
            IsSpinning = false;

            RouletteEvaluator.Evaluate(_grid, outcome.PatternList);
            var isJackpot = RouletteEvaluator.IsJackpot(_grid);
            var hasHero = false;
            var delay = (double)_config.SummonDelay;
            if (isJackpot)
            {
                hasHero = true;
                var symbol = RouletteEvaluator.GetJackpotSymbol(_grid);
                _heroWorkList.Clear();
                if (symbol > RouletteEvaluator.CoinSymbol)
                {
                    var jackpotHero = root.HeroDataContainer.Get(symbol);
                    for(int j = 0; j < _rouletteConfig.JackpotHeroCount; ++j)
                    {
                        _heroWorkList.Add(jackpotHero);
                    }
                }
                else
                {
                    _heroWorkList.AddRange(root.HeroDataContainer.RouletteHeroList);
                    RandomUtil.Shuffle(_heroWorkList);
                    if (_heroWorkList.Count > _rouletteConfig.JackpotHeroCount)
                    {
                        _heroWorkList.RemoveRange(_rouletteConfig.JackpotHeroCount, _heroWorkList.Count - _rouletteConfig.JackpotHeroCount);
                    }
                }
                for(int j = 0; j < _heroWorkList.Count; ++j)
                {
                    var cell = new RouletteCell(j % RouletteEvaluator.RowCount, j / RouletteEvaluator.RowCount % RouletteEvaluator.ColumnCount);
                    _summonList.Add(new SummonEntry { Hero = _heroWorkList[j], Delay = delay, Cell = cell });
                    delay += _config.JackpotSummonInterval;
                }
                outcome.UnitCount = _heroWorkList.Count;
                outcome.CoinCount = _rouletteConfig.JackpotCoinCount;
            }
            else
            {
                for(int i = 0; i < outcome.PatternList.Count; ++i)
                {
                    var pattern = outcome.PatternList[i];
                    var line = root.RouletteLineDataContainer.Get(pattern.LineType);
                    outcome.CoinCount += line.CoinCount;
                    if (pattern.Symbol == RouletteEvaluator.CoinSymbol)
                    {
                        continue;
                    }

                    hasHero = true;
                    var hero = root.HeroDataContainer.Get(pattern.Symbol);
                    for(int j = 0; j < line.HeroCount; ++j)
                    {
                        _summonList.Add(new SummonEntry { Hero = hero, Delay = delay, Cell = pattern.CellList[j % pattern.CellList.Count] });
                        delay += _config.SummonInterval;
                    }
                    outcome.UnitCount += line.HeroCount;
                }
            }

            outcome.IsJackpot = isJackpot;
            _dryCount = hasHero ? 0 : _dryCount + 1;
            Coin += outcome.CoinCount;
            Touch();
            return outcome;
        }

        public bool CastUltimate()
        {
            if (CanAct == false || UltimateSeconds > 0d)
            {
                return false;
            }

            _workList.Clear();
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy && unit.IsDead == false && IsOnField(unit))
                {
                    _workList.Add(unit);
                }
            }
            if (_workList.Count == 0)
            {
                RaiseFloatText(NoticeX, NoticeY, Localization.GetString(LocalKey.Battle_NoEnemyInRange), FloatTextType.Warning);
                return false;
            }

            UltimateSeconds = _greatHero.UltimateCooldown;
            _tauntSeconds = _greatHero.UltimateDuration;
            if (_greatHero.UltimateDamage > 0f)
            {
                for(int i = 0; i < _workList.Count; ++i)
                {
                    Damage(_workList[i], _greatHero.UltimateDamage);
                }
            }
            RaiseFloatText(GreatHeroX, GreatHeroY - _greatHero.Radius * 2d, _greatHero.UltimateName, FloatTextType.Notice);
            return true;
        }

        public void ClaimRewardHero(HeroData hero)
        {
            GiveHero(hero);
            FinishReward();
        }

        public HeroData RollRewardRoulette()
        {
            var roulette = RewardOffer.Roulette;
            if (RandomUtil.Chance(roulette.WinRate) == false)
            {
                return null;
            }
            return RandomUtil.Pick(GameRoot.Instance.HeroDataContainer.GetGradeList(roulette.GradeType));
        }

        public void ClaimRewardRoulette(HeroData hero)
        {
            if (hero != null)
            {
                GiveHero(hero);
            }
            FinishReward();
        }

        void IGameUpdate.OnUpdate(float deltaTime)
        {
            if (IsFighting == false || IsPaused || IsIntro || RewardOffer != null)
            {
                return;
            }

            double dt = deltaTime;
            _battleSeconds += dt;
            WaveSeconds += dt;
            if (IsTestMode == false)
            {
                UpdateSpawn();
            }
            if (IsTestMode == false && WaveSeconds >= _spawn.WaveSeconds)
            {
                AdvanceWave();
                if (Phase == BattlePhaseType.Ended)
                {
                    return;
                }
            }

            UpdateTeamPassives();
            UpdateGreatHero(dt);
            UpdateSummon(dt);
            UpdateUnits(dt);
            UpdateSongs(dt);
            UpdateZones(dt);
            if (Phase == BattlePhaseType.Ended)
            {
                return;
            }
            UpdateOverlap();
            UpdateProjectiles(dt);
            RemoveDeadUnits();
        }

        void IGameUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }

        private void Touch()
        {
            ++Revision;
        }

        private void RaiseUpgraded()
        {
            RaiseFloatText(NoticeX, NoticeY, Localization.GetString(LocalKey.Battle_Upgraded), FloatTextType.Heal);
            Touch();
        }

        private void RaiseFloatText(double x, double y, string text, FloatTextType type)
        {
            FloatTextRaised?.Invoke(new BattleFloatText { X = x, Y = y, Text = text, Type = type });
        }

        private void AddCoin(int amount, double x, double y)
        {
            Coin += amount;
            RaiseFloatText(x, y, Localization.GetString(LocalKey.Battle_CoinGain, amount), FloatTextType.Coin);
            Touch();
        }

        private double GetLevelMultiplier(int upgradeId)
        {
            var upgrade = GameRoot.Instance.UpgradeDataContainer.Get(upgradeId);
            return 1d + GetUpgradeLevel(upgradeId) * (double)upgrade.StatStep;
        }

        private double GetHeroMultiplier(HeroData hero)
        {
            var multiplier = GetLevelMultiplier(HeroHelper.GetGrade(hero).UpgradeId);
            return hero.GradeType == GradeType.Mythic ? multiplier * _mythicMultiplier : multiplier;
        }

        private void ScaleHealth(BattleUnit unit, int upgradeId, double rate)
        {
            if (unit == null || unit.IsEnemy || HeroHelper.GetGrade(unit.Hero).UpgradeId != upgradeId)
            {
                return;
            }
            unit.Health = Math.Round(unit.Health * rate);
            unit.MaxHealth = Math.Round(unit.MaxHealth * rate);
        }

        private void BuildCells()
        {
            _cellList.Clear();
            var radius = Math.Min(_config.FieldWidth / _config.FieldCellWidthDivisor, FieldHeight / _config.FieldCellHeightDivisor);
            var slotHeight = radius * Math.Sqrt(3d);
            var centerX = _config.FieldWidth / 2d;
            var centerY = FieldHeight / 2d;
            CoreCell = new FieldCell { X = centerX, Y = centerY, Radius = radius };
            StoneX = centerX;
            StoneY = centerY + slotHeight * _config.StoneYOffsetRate;
            StoneRadius = radius * _config.StoneRadiusRate;
            GreatHeroHomeX = centerX;
            GreatHeroHomeY = centerY + slotHeight * _config.GreatHeroYOffsetRate;
            GreatHeroX = GreatHeroHomeX;
            GreatHeroFacingX = 1d;
            GreatHeroY = GreatHeroHomeY;

            var columnArray = new[]
            {
                new[] { -1d, 0d, 1d },
                new[] { -1.5d, -0.5d, 0.5d, 1.5d },
                new[] { -2d, -1d, 1d, 2d },
                new[] { -1.5d, -0.5d, 0.5d, 1.5d },
                new[] { -1d, 0d, 1d },
            };
            for(int column = 0; column < columnArray.Length; ++column)
            {
                var x = centerX + (column - 2) * radius * 1.5d;
                for(int i = 0; i < columnArray[column].Length; ++i)
                {
                    _cellList.Add(new FieldCell { X = x, Y = centerY + columnArray[column][i] * slotHeight, Radius = radius });
                }
            }

            if (_cellList.Count != _config.FieldCellCount)
            {
                throw new InvalidOperationException($"BattleConfigData.FieldCellCount {_config.FieldCellCount} 와 배치한 칸 수 {_cellList.Count} 가 다르다");
            }

            _cellOrder = new int[_cellList.Count];
            for(int i = 0; i < _cellOrder.Length; ++i)
            {
                _cellOrder[i] = i;
            }
            Array.Sort(_cellOrder, (a, b) => Distance(_cellList[a].X, _cellList[a].Y, StoneX, StoneY).CompareTo(Distance(_cellList[b].X, _cellList[b].Y, StoneX, StoneY)));
        }

        private int RollSymbol()
        {
            var roll = RandomUtil.Range(0d, _rouletteConfig.CoinWeight + _rouletteConfig.WildWeight + _heroWeightTotal);
            if (roll < _rouletteConfig.CoinWeight)
            {
                return RouletteEvaluator.CoinSymbol;
            }
            if (roll < _rouletteConfig.CoinWeight + _rouletteConfig.WildWeight)
            {
                return RouletteEvaluator.WildSymbol;
            }

            return RollHero().Id;
        }

        private HeroData RollHero()
        {
            var root = GameRoot.Instance;
            var grade = RandomUtil.PickWeighted(root.GradeDataContainer.AllValueList, GetLuckRate);
            return RandomUtil.PickWeighted(root.HeroDataContainer.GetGradeList(grade.GradeType), hero => hero.RouletteWeight);
        }

        private void RollGrid()
        {
            var hasHeroLine = false;
            for(int row = 0; row < RouletteEvaluator.RowCount; ++row)
            {
                for(int column = 0; column < RouletteEvaluator.ColumnCount; ++column)
                {
                    _grid[row, column] = RollSymbol();
                }
            }

            if (RandomUtil.Chance(DryRate) == false)
            {
                return;
            }
            RouletteEvaluator.Evaluate(_grid, _spinOutcome.PatternList);
            for(int i = 0; i < _spinOutcome.PatternList.Count; ++i)
            {
                hasHeroLine |= _spinOutcome.PatternList[i].Symbol != RouletteEvaluator.CoinSymbol;
            }
            if (hasHeroLine)
            {
                return;
            }

            var forcedRow = RandomUtil.Index(RouletteEvaluator.RowCount);
            var forcedColumn = RandomUtil.Index(RouletteEvaluator.ColumnCount - RouletteEvaluator.MinimumLineLength + 1);
            var forcedHero = RollHero();
            for(int i = 0; i < RouletteEvaluator.MinimumLineLength; ++i)
            {
                _grid[forcedRow, forcedColumn + i] = forcedHero.Id;
            }
        }

        private void BeginWave()
        {
            var waveNumber = WaveIndex + 1;
            WaveSeconds = 0d;
            _mainDirection = RandomUtil.Index(_spawn.DirectionCount);
            var stageScale = Math.Pow(_stageMultiplier, waveNumber / (double)WaveCount);
            _waveHealthScale = stageScale * Math.Pow(_spawn.HealthGrowth, waveNumber - 1);
            _waveAttackScale = stageScale * (1d + (waveNumber - 1) * (double)_config.EnemyGrowthPerWave) * _config.EnemyAttackRate;
            PlanSpawn(waveNumber);
            RollWavePassives();
            Touch();
        }

        private void AdvanceWave()
        {
            var finished = WaveIndex + 1;
            if (finished >= WaveCount)
            {
                ClearStage();
                return;
            }

            ++WaveIndex;
            _mythicMultiplier *= _config.MythicGrowthPerWave;
            BeginWave();
            BannerRaised?.Invoke(Localization.GetString(LocalKey.Battle_WaveStart, WaveIndex + 1), Localization.GetString(LocalKey.Battle_EnemyIncoming));
            if (finished % _spawn.RewardWaveInterval == 0)
            {
                OfferReward();
            }
        }

        private void OfferReward()
        {
            var root = GameRoot.Instance;
            var offer = new BattleRewardOffer();
            _heroWorkList.Clear();
            var heroList = root.HeroDataContainer.RouletteHeroList;
            for(int i = 0; i < heroList.Count; ++i)
            {
                if (heroList[i].GradeType != GradeType.Legendary)
                {
                    _heroWorkList.Add(heroList[i]);
                }
            }
            RandomUtil.Shuffle(_heroWorkList);
            for(int i = 0; i < _config.RewardHeroCardCount; ++i)
            {
                offer.HeroList.Add(_heroWorkList[i]);
            }
            offer.Roulette = RandomUtil.Pick(root.RewardRouletteDataContainer.AllValueList);
            RewardOffer = offer;
            Touch();
            RewardOffered?.Invoke(offer);
        }

        private void FinishReward()
        {
            RewardOffer = null;
            Touch();
        }

        private void ClearStage()
        {
            Phase = BattlePhaseType.Ended;
            var lastStageNumber = GameRoot.Instance.StageDataContainer.Count * _config.ChapterStageCount;
            GameManager.Instance.SaveMgr.RecordClear(StageNumber, WaveCount, Stage.ClearGem, Math.Min(StageNumber + 1, lastStageNumber));
            var save = GameManager.Instance.SaveMgr;
            var heroList = GameRoot.Instance.HeroDataContainer.RouletteHeroList;
            save.AddGold(Stage.ClearGold);
            for(int i = 0; i < heroList.Count; ++i)
            {
                if (heroList[i].GradeType != GradeType.Mythic)
                {
                    save.AddHeroCard(heroList[i], Stage.ClearCard);
                }
            }
            save.AddHeroCard(GameRoot.Instance.HeroDataContainer.MythicHeroList[0], Stage.ClearMythicStone);
            RewardText = Localization.GetString(LocalKey.Result_Reward, Stage.ClearGem, Stage.ClearGold, Stage.ClearCard, Stage.ClearMythicStone);
            Touch();
            Ended?.Invoke(true, Stage.ClearGem);
        }

        private void LoseBattle()
        {
            Phase = BattlePhaseType.Ended;
            GameManager.Instance.SaveMgr.RecordWave(StageNumber, WaveIndex + 1);
            Touch();
            Ended?.Invoke(false, 0);
        }
    }
}

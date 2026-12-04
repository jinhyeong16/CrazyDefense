using System;
using System.Collections.Generic;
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
        public bool IsFiveLine;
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
        private RouletteConfigData _rouletteConfig;
        private HeroConfigData _heroConfig;
        private GreatHeroConfigData _greatHeroConfig;
        private List<BattleUnit> _unitList = new List<BattleUnit>(64);
        private List<BattleUnit> _allyList = new List<BattleUnit>(16);
        private List<BattleUnit> _enemyList = new List<BattleUnit>(48);
        private List<BattleUnit> _workList = new List<BattleUnit>(16);
        private List<BattleProjectile> _projectileList = new List<BattleProjectile>(32);
        private List<BattleSpawn> _spawnList = new List<BattleSpawn>(32);
        private List<SummonEntry> _summonList = new List<SummonEntry>(16);
        private List<FieldCell> _cellList = new List<FieldCell>(16);
        private List<HeroData> _heroWorkList = new List<HeroData>(32);
        private Dictionary<int, int> _upgradeIdLevelDict = new Dictionary<int, int>(4);
        private BattleUnit[] _benchArray;
        private SpinOutcome _spinOutcome = new SpinOutcome();
        private int[,] _grid = new int[RouletteEvaluator.RowCount, RouletteEvaluator.ColumnCount];
        private int _uidSeed;
        private int _spinCount;
        private int _dryCount;
        private double _stageMultiplier;
        private double _mythicMultiplier;
        private double _incomeSeconds;
        private double _spawnSeconds;
        private double _greatHeroCooldown;
        private double _heroWeightTotal;

        public event Action<BattleUnit> UnitSpawned;
        public event Action<BattleUnit> UnitRemoved;
        public event Action<BattleUnit> UnitAttacked;
        public event Action<BattleUnit, BattleUnit> UnitHealed;
        public event Action<BattleProjectile> ProjectileSpawned;
        public event Action<BattleFloatText> FloatTextRaised;
        public event Action<string, string> BannerRaised;
        public event Action<BattleRewardOffer> RewardOffered;
        public event Action<bool, int> Ended;
        public event Action GreatHeroDamaged;
        public event Action<BattleUnit, int, RouletteCell> HeroSummoned;

        public StageData Stage { get; private set; }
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
        public double PrepareSeconds { get; private set; }
        public double WaveSeconds { get; private set; }
        public double GreatHeroHealth { get; private set; }
        public double UltimateSeconds { get; private set; }

        public IReadOnlyList<BattleUnit> UnitList => _unitList;
        public IReadOnlyList<BattleUnit> BenchList => _benchArray;
        public IReadOnlyList<FieldCell> CellList => _cellList;
        public int[,] Grid => _grid;
        public int WaveCount => GameRoot.Instance.WaveDataContainer.Count;
        public int SpinCost => _rouletteConfig.SpinCost + _spinCount / _rouletteConfig.SpinCostIncreaseEvery;
        public int LuckCost => (int)Math.Round(_rouletteConfig.LuckBaseCost * (1d + LuckLevel * _rouletteConfig.LuckCostGrowth));
        public bool IsLuckMax => LuckLevel >= _rouletteConfig.LuckMaxLevel;
        public bool IsFighting => Phase == BattlePhaseType.Prepare || Phase == BattlePhaseType.Wave;
        public bool CanAct => IsFighting && IsPaused == false && IsIntro == false;
        public bool IsLocked => IsSpinning || IsIntro;
        public bool CanSpin => CanAct && IsSpinning == false && (IsFreeSpin || Coin >= SpinCost);
        public double FieldTop => FieldHeight * _config.FieldTopRate;
        public double FieldBottom => FieldHeight * _config.FieldBottomRate;
        public double GreatHeroX => _config.GreatHeroX;
        public double GreatHeroY => (FieldTop + FieldBottom) / 2d + _config.GreatHeroOffsetY;
        public double GreatHeroMaxHealth => _greatHeroConfig.Health;
        public double DryRate => Math.Min(_rouletteConfig.FailCap, _dryCount * (double)_rouletteConfig.FailStep);

        public void StartBattle(int stageId, double fieldHeight)
        {
            var root = GameRoot.Instance;
            _config = root.BattleConfigDataContainer.Data;
            _rouletteConfig = root.RouletteConfigDataContainer.Data;
            _heroConfig = root.HeroConfigDataContainer.Data;
            _greatHeroConfig = root.GreatHeroConfigDataContainer.Data;
            Stage = root.StageDataContainer.Get(stageId);
            _stageMultiplier = Math.Pow(_config.StageMultiplier, stageId - 1);

            for(int i = _unitList.Count - 1; i >= 0; --i)
            {
                UnitRemoved?.Invoke(_unitList[i]);
            }
            _unitList.Clear();
            for(int i = 0; i < _projectileList.Count; ++i)
            {
                _projectileList[i].IsDone = true;
            }
            _projectileList.Clear();
            _spawnList.Clear();
            _summonList.Clear();
            _upgradeIdLevelDict.Clear();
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
            _incomeSeconds = 0d;
            _greatHeroCooldown = 0d;
            GreatHeroHealth = _greatHeroConfig.Health;
            UltimateSeconds = _greatHeroConfig.UltimateStartCooldown;
            RewardOffer = null;

            for(int row = 0; row < RouletteEvaluator.RowCount; ++row)
            {
                for(int column = 0; column < RouletteEvaluator.ColumnCount; ++column)
                {
                    _grid[row, column] = RollSymbol();
                }
            }

            Phase = BattlePhaseType.Prepare;
            PrepareSeconds = _config.PrepareSeconds;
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
            outcome.IsFiveLine = false;
            outcome.UnitCount = 0;
            outcome.CoinCount = 0;
            IsSpinning = false;

            RouletteEvaluator.Evaluate(_grid, outcome.PatternList);
            var isAllSame = RouletteEvaluator.IsJackpot(_grid);
            var hasHero = false;
            var delay = (double)_config.SummonDelay;
            for(int i = 0; i < outcome.PatternList.Count; ++i)
            {
                var pattern = outcome.PatternList[i];
                var line = root.RouletteLineDataContainer.Get(pattern.LineType);
                if (pattern.Symbol == RouletteEvaluator.CoinSymbol)
                {
                    outcome.CoinCount += line.CoinCount * (isAllSame ? _rouletteConfig.JackpotCoinMultiplier : 1);
                    continue;
                }

                hasHero = true;
                if (pattern.LineType == RouletteLineType.Horizontal5 && outcome.IsFiveLine == false)
                {
                    outcome.IsFiveLine = true;
                    _heroWorkList.Clear();
                    _heroWorkList.AddRange(root.HeroDataContainer.RouletteHeroList);
                    RandomUtil.Shuffle(_heroWorkList);
                    var count = Math.Min(_rouletteConfig.JackpotHeroCount, _heroWorkList.Count);
                    for(int j = 0; j < count; ++j)
                    {
                        _summonList.Add(new SummonEntry { Hero = _heroWorkList[j], Delay = delay, Cell = pattern.CellList[j % pattern.CellList.Count] });
                        delay += _config.JackpotSummonInterval;
                    }
                    outcome.UnitCount += count;
                    continue;
                }

                var hero = root.HeroDataContainer.Get(pattern.Symbol);
                for(int j = 0; j < line.HeroCount; ++j)
                {
                    _summonList.Add(new SummonEntry { Hero = hero, Delay = delay, Cell = pattern.CellList[j % pattern.CellList.Count] });
                    delay += _config.SummonInterval;
                }
                outcome.UnitCount += line.HeroCount;
            }

            outcome.IsJackpot = isAllSame || outcome.IsFiveLine;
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
                if (unit.IsEnemy && unit.IsDead == false && unit.X - _config.FrontLineX < _greatHeroConfig.UltimateRange)
                {
                    _workList.Add(unit);
                }
            }
            if (_workList.Count == 0)
            {
                RaiseFloatText(_config.FrontLineX + _config.GridOffsetX, FieldTop, Localization.GetString(LocalKey.Battle_NoEnemyInRange), FloatTextType.Warning);
                return false;
            }

            UltimateSeconds = _greatHeroConfig.UltimateCooldown;
            for(int i = 0; i < _workList.Count; ++i)
            {
                Damage(_workList[i], _greatHeroConfig.UltimateDamage);
            }
            RaiseFloatText(GreatHeroX, FieldTop, _greatHeroConfig.UltimateName, FloatTextType.Notice);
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
            if (IsFighting == false || IsPaused || IsIntro)
            {
                return;
            }

            double dt = deltaTime;
            _incomeSeconds += dt;
            if (_incomeSeconds >= _config.IncomeSeconds)
            {
                _incomeSeconds -= _config.IncomeSeconds;
                AddCoin(1, _config.FrontLineX, FieldTop);
            }

            if (Phase == BattlePhaseType.Prepare)
            {
                PrepareSeconds -= dt;
                if (PrepareSeconds <= 0d)
                {
                    StartWave();
                }
            }
            else
            {
                WaveSeconds += dt;
                UpdateSpawn(dt);
                if (_spawnList.Count == 0 && HasEnemy() == false)
                {
                    ClearWave();
                    return;
                }
            }

            UpdateGreatHero(dt);
            UpdateSummon(dt);
            UpdateUnits(dt);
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
            RaiseFloatText(_config.FrontLineX + _config.GridOffsetX, FieldTop, Localization.GetString(LocalKey.Battle_Upgraded), FloatTextType.Heal);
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
            var columnArray = _config.FieldColumnCountArray;
            var maxCount = 0;
            for(int i = 0; i < columnArray.Length; ++i)
            {
                maxCount = Math.Max(maxCount, columnArray[i]);
            }

            var pitch = (FieldBottom - FieldTop) / maxCount;
            var radius = pitch / Math.Sqrt(3d);
            var startX = _config.FrontLineX + _config.GridOffsetX;
            for(int column = 0; column < columnArray.Length; ++column)
            {
                var x = startX + (columnArray.Length - 1 - column) * radius * 1.5d;
                var count = columnArray[column];
                for(int i = 0; i < count; ++i)
                {
                    var y = FieldTop + pitch * (i + 0.5d + (maxCount - count) * 0.5d);
                    _cellList.Add(new FieldCell { X = x, Y = y, Radius = radius });
                }
            }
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

            var root = GameRoot.Instance;
            var grade = RandomUtil.PickWeighted(root.GradeDataContainer.AllValueList, GetLuckRate);
            return RandomUtil.PickWeighted(root.HeroDataContainer.GetGradeList(grade.GradeType), hero => hero.RouletteWeight).Id;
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
            var forcedHero = RandomUtil.Pick(GameRoot.Instance.HeroDataContainer.RouletteHeroList);
            for(int i = 0; i < RouletteEvaluator.MinimumLineLength; ++i)
            {
                _grid[forcedRow, forcedColumn + i] = forcedHero.Id;
            }
        }

        private void StartWave()
        {
            var root = GameRoot.Instance;
            var waveId = WaveIndex + 1;
            var wave = root.WaveDataContainer.Get(waveId);
            var groupList = root.WaveGroupDataContainer.GetWaveList(waveId);

            Phase = BattlePhaseType.Wave;
            WaveSeconds = 0d;
            _spawnSeconds = _config.WaveStartDelay;
            _spawnList.Clear();
            for(int i = 0; i < groupList.Count; ++i)
            {
                var group = groupList[i];
                var enemy = ResolveEnemy(root.EnemyDataContainer.Get(group.EnemyId));
                for(int j = 0; j < group.Count; ++j)
                {
                    _spawnList.Add(new BattleSpawn { Enemy = enemy, Gap = j < group.Count - 1 ? group.SpawnInterval : group.RestSeconds });
                }
            }
            if (wave.HasBoss)
            {
                _spawnList.Add(new BattleSpawn { Enemy = root.EnemyDataContainer.Get(Stage.BossEnemyId), Gap = 0d });
            }

            BannerRaised?.Invoke(Localization.GetString(LocalKey.Battle_WaveStart, waveId),
                Localization.GetString(wave.HasBoss ? LocalKey.Battle_BossWave : LocalKey.Battle_EnemyIncoming));
            Touch();
        }

        private EnemyData ResolveEnemy(EnemyData enemy)
        {
            if (enemy.GradeOrder <= Stage.EnemyGradeCount)
            {
                return enemy;
            }

            var enemyList = GameRoot.Instance.EnemyDataContainer.AllValueList;
            for(int i = 0; i < enemyList.Count; ++i)
            {
                if (enemyList[i].GradeOrder == Stage.EnemyGradeCount)
                {
                    return enemyList[i];
                }
            }
            return enemy;
        }

        private void ClearWave()
        {
            if (WaveIndex + 1 >= WaveCount)
            {
                ClearStage();
                return;
            }

            AddCoin(_config.WaveCoin + _config.WaveCoinStep * WaveIndex, _config.FrontLineX + _config.GridOffsetX, FieldTop);
            ++WaveIndex;
            _mythicMultiplier *= _config.MythicGrowthPerWave;
            Phase = BattlePhaseType.Reward;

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
            Phase = BattlePhaseType.Prepare;
            PrepareSeconds = _config.PrepareSeconds;
            BannerRaised?.Invoke(Localization.GetString(LocalKey.Battle_WaveStart, WaveIndex + 1), Localization.GetString(LocalKey.Battle_PrepareTime));
            Touch();
        }

        private void ClearStage()
        {
            Phase = BattlePhaseType.Ended;
            var stageContainer = GameRoot.Instance.StageDataContainer;
            var nextStageId = stageContainer.ContainsKey(Stage.Id + 1) ? Stage.Id + 1 : Stage.Id;
            GameManager.Instance.SaveMgr.RecordClear(Stage.Id, WaveCount, Stage.ClearGem, nextStageId);
            Touch();
            Ended?.Invoke(true, Stage.ClearGem);
        }

        private void LoseBattle()
        {
            Phase = BattlePhaseType.Ended;
            GameManager.Instance.SaveMgr.RecordWave(Stage.Id, WaveIndex + 1);
            Touch();
            Ended?.Invoke(false, 0);
        }
    }
}

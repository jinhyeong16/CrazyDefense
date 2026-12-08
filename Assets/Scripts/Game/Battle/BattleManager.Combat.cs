using System;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.Utility;

namespace Game.Battle
{
    public partial class BattleManager
    {
        private static int GridBucket(int x, int y)
        {
            return ((x * 73856093) ^ (y * 19349663)) & (GridSize - 1);
        }

        private bool IsOnField(BattleUnit unit)
        {
            var margin = _config.EnemyVisibleMargin;
            return unit.X >= margin && unit.X <= _config.FieldWidth - margin && unit.Y >= margin && unit.Y <= FieldHeight - margin;
        }

        private double GetKindRate(SpawnKindData kind, int waveNumber)
        {
            return Math.Min(kind.RateLimit, kind.RateStep * (waveNumber - kind.OpenWave + 1));
        }

        private EnemyData PickEnemy(int waveNumber, EnemyData fallback)
        {
            var roll = RandomUtil.Range(0d, 1d);
            for(int i = 0; i < _openKindList.Count; ++i)
            {
                roll -= GetKindRate(_openKindList[i], waveNumber);
                if (roll < 0d)
                {
                    return FindStageEnemy(_openKindList[i].Tier, _openKindList[i].TierOrder);
                }
            }
            return fallback;
        }

        private int PickDirection()
        {
            if (RandomUtil.Chance(_spawn.MainDirectionRate))
            {
                return _mainDirection;
            }
            var index = RandomUtil.Index(_spawn.DirectionCount - 1);
            return index >= _mainDirection ? index + 1 : index;
        }

        private void PlanSpawn(int waveNumber)
        {
            _spawnList.Clear();
            var root = GameRoot.Instance;
            var apprentice = FindStageEnemy(EnemyTierType.Grunt, 1);
            var rush = _burstEnemy;
            _openKindList.Clear();
            var kindList = root.SpawnKindDataContainer.AllValueList;
            for(int i = 0; i < kindList.Count; ++i)
            {
                var kind = kindList[i];
                var isOpen = kind.Tier == EnemyTierType.Grunt ? kind.TierOrder <= _chapterStage.GruntCount : Array.IndexOf(_chapterStage.EliteOrderArray, kind.TierOrder) >= 0;
                if (isOpen && waveNumber >= kind.OpenWave)
                {
                    _openKindList.Add(kind);
                }
            }

            var seconds = (double)_spawn.WaveSeconds;
            var waveRate = _spawn.BaseRate + _spawn.RateStep * (waveNumber - 1);
            var clumpRate = Math.Min(_spawn.ClumpLimit, _spawn.ClumpBase + _spawn.ClumpStep * waveNumber);
            var totalHealth = 0d;
            var time = 0d;
            while (time < seconds)
            {
                var progress = time / seconds;
                var beat = progress < _spawn.BeatOneEnd ? _spawn.BeatOneRate : progress < _spawn.BeatTwoEnd ? _spawn.BeatTwoRate : _spawn.BeatThreeRate;
                var interval = RandomUtil.Range(_spawn.IntervalMin, _spawn.IntervalMax) / (waveRate * beat);
                var enemy = PickEnemy(waveNumber, apprentice);
                var count = RandomUtil.Chance(clumpRate) ? _spawn.ClumpMinCount + RandomUtil.Index(_spawn.ClumpMaxCount - _spawn.ClumpMinCount + 1) : 1;
                var direction = PickDirection();
                var along = RandomUtil.Range(0d, 1d);
                for(int i = 0; i < count; ++i)
                {
                    var health = enemy.Health * _waveHealthScale;
                    totalHealth += health;
                    _spawnList.Add(new BattleSpawn { Enemy = enemy, Time = time, Direction = direction, Along = along, Health = health });
                }
                time += interval * count;
            }

            if (waveNumber >= _spawn.BurstStartWave && rush != null)
            {
                var burstStart = RandomUtil.Range(_spawn.BurstWindowStart, _spawn.BurstWindowEnd) * seconds;
                var burstCount = _spawn.BurstBaseCount + waveNumber / _spawn.BurstWaveDivisor;
                var direction = PickDirection();
                var along = RandomUtil.Range(0d, 1d);
                for(int i = 0; i < burstCount; ++i)
                {
                    var health = rush.Health * _waveHealthScale;
                    totalHealth += health;
                    _spawnList.Add(new BattleSpawn { Enemy = rush, Time = burstStart + _spawn.BurstSeconds * i / burstCount, Direction = direction, Along = along, Health = health });
                }
            }

            if (_chapterStage.MidBossOrder > 0 && waveNumber % _spawn.MidBossWaveInterval == 0)
            {
                _spawnList.Add(new BattleSpawn
                {
                    Enemy = FindStageEnemy(EnemyTierType.MidBoss, _chapterStage.MidBossOrder),
                    Time = _spawn.MidBossTimeRate * seconds,
                    Direction = _mainDirection,
                    Along = 0.5d,
                    Health = totalHealth * _spawn.MidBossHealthRate,
                });
            }

            if (_chapterStage.HasBoss && waveNumber == WaveCount)
            {
                _spawnList.Add(new BattleSpawn
                {
                    Enemy = root.EnemyDataContainer.Get(Stage.BossEnemyId),
                    Time = _spawn.BossTimeRate * seconds,
                    Direction = _mainDirection,
                    Along = 0.5d,
                    Health = totalHealth * _spawn.BossHealthRate,
                });
            }
            _spawnList.Sort((x, y) => x.Time.CompareTo(y.Time));
            WaveEnemyTotal = _spawnList.Count;
        }

        private void UpdateSpawn()
        {
            while (_spawnList.Count > 0 && _spawnList[0].Time <= WaveSeconds)
            {
                var spawn = _spawnList[0];
                _spawnList.RemoveAt(0);
                SpawnEnemy(spawn);
            }
        }

        private void SpawnEnemy(BattleSpawn spawn)
        {
            var enemy = spawn.Enemy;
            if (enemy.Tier == EnemyTierType.Boss)
            {
                BannerRaised?.Invoke(enemy.Name, Localization.GetString(LocalKey.Battle_BossAppear));
            }

            var offset = (double)_config.EnemySpawnOffset;
            var x = spawn.Along * _config.FieldWidth;
            var y = spawn.Along * FieldHeight;
            switch (spawn.Direction)
            {
                case 0:
                    y = -offset;
                    break;
                case 1:
                    x = _config.FieldWidth + offset;
                    break;
                case 2:
                    y = FieldHeight + offset;
                    break;
                default:
                    x = -offset;
                    break;
            }
            x += RandomUtil.Range(-_config.EnemySpawnJitter, _config.EnemySpawnJitter);
            y += RandomUtil.Range(-_config.EnemySpawnJitter, _config.EnemySpawnJitter);

            CreateEnemy(enemy, x, y, spawn.Health);
        }

        private void CreateEnemy(EnemyData enemy, double x, double y, double health)
        {
            var unit = new BattleUnit
            {
                Uid = ++_uidSeed,
                Enemy = enemy,
                X = x,
                Y = y,
                Health = health,
                MaxHealth = health,
                SummonClock = _spawn.SummonInterval,
                Attack = enemy.Attack * _waveAttackScale,
                Radius = enemy.Radius,
                Range = enemy.Range,
                MoveSpeed = enemy.MoveSpeed * RandomUtil.Range(1d - _config.EnemySpeedJitter, 1d + _config.EnemySpeedJitter),
                AttackInterval = enemy.Cooldown,
                Cooldown = RandomUtil.Range((double)_config.EnemyFirstCooldownMinimum, _config.EnemyFirstCooldownMaximum),
                Coin = enemy.KillCoin,
            };
            AddUnit(unit);
            UnitSpawned?.Invoke(unit);
        }

        private void UpdateGreatHero(double dt)
        {
            UltimateSeconds = Math.Max(0d, UltimateSeconds - dt);
            _tauntSeconds = Math.Max(0d, _tauntSeconds - dt);
            MoveGreatHero(dt);
            _greatHeroCooldown -= dt;
            if (_greatHeroCooldown > 0d)
            {
                return;
            }

            var target = FindNearest(GreatHeroX, GreatHeroY, true, _greatHero.Range);
            if (target == null)
            {
                return;
            }
            _greatHeroCooldown = _greatHero.Cooldown;
            if (Math.Abs(target.X - GreatHeroX) > 0.5d)
            {
                GreatHeroFacingX = Math.Sign(target.X - GreatHeroX);
            }
            if (_greatHero.AttackType == AttackType.Melee)
            {
                SweepByGreatHero(target);
                return;
            }
            var data = GameRoot.Instance.ProjectileDataContainer.Get(_greatHero.ProjectileType);
            var damage = _greatHero.Attack * _stageMultiplier;
            if (_greatHero.WeakHealthRate > 0f && target.Health <= target.MaxHealth * _greatHero.WeakHealthRate)
            {
                damage *= _greatHero.WeakDamageRate;
            }
            SpawnProjectile(data, null, GreatHeroX, GreatHeroY, target, damage, false, false);
        }

        private void SweepByGreatHero(BattleUnit target)
        {
            var style = GameRoot.Instance.AttackStyleDataContainer.Get(_greatHero.AttackStyleId);
            var damage = _greatHero.Attack * _stageMultiplier;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy && unit.IsDead == false && IsOnField(unit) && Distance(GreatHeroX, GreatHeroY, unit.X, unit.Y) <= _greatHero.Range + unit.Radius)
                {
                    Damage(unit, damage, null, style);
                }
            }
            GreatHeroAttacked?.Invoke(target);
        }

        public void SendGreatHero(double x, double y)
        {
            if (CanAct == false)
            {
                return;
            }
            _hasGreatHeroOrder = true;
            _greatHeroHoldRemain = _config.GreatHeroHoldSeconds;
            _greatHeroOrderX = Math.Min(Math.Max(x, 0d), _config.FieldWidth);
            _greatHeroOrderY = Math.Min(Math.Max(y, 0d), FieldHeight);
        }

        private void MoveGreatHero(double dt)
        {
            var arrived = Distance(GreatHeroX, GreatHeroY, _greatHeroOrderX, _greatHeroOrderY) <= _config.ArriveDistance;
            if (_hasGreatHeroOrder && arrived)
            {
                if (FindNearest(GreatHeroX, GreatHeroY, true, _greatHero.Range) != null)
                {
                    _greatHeroHoldRemain = _config.GreatHeroHoldSeconds;
                }
                else
                {
                    _greatHeroHoldRemain -= dt;
                    _hasGreatHeroOrder = _greatHeroHoldRemain > 0d;
                }
            }
            var goalX = _hasGreatHeroOrder ? _greatHeroOrderX : GreatHeroHomeX;
            var goalY = _hasGreatHeroOrder ? _greatHeroOrderY : GreatHeroHomeY;
            var distance = Distance(GreatHeroX, GreatHeroY, goalX, goalY);
            var step = _config.GreatHeroMoveSpeed * dt;
            if (distance <= step)
            {
                GreatHeroX = goalX;
                GreatHeroY = goalY;
                return;
            }
            if (Math.Abs(goalX - GreatHeroX) > 0.5d)
            {
                GreatHeroFacingX = Math.Sign(goalX - GreatHeroX);
            }
            GreatHeroX += (goalX - GreatHeroX) / distance * step;
            GreatHeroY += (goalY - GreatHeroY) / distance * step;
        }

        private void AddUnit(BattleUnit unit)
        {
            _unitList.Add(unit);
            (unit.IsEnemy ? _enemyList : _allyList).Add(unit);
        }

        private void RemoveUnit(BattleUnit unit)
        {
            _unitList.Remove(unit);
            (unit.IsEnemy ? _enemyList : _allyList).Remove(unit);
        }

        private BattleUnit FindNearest(double x, double y, bool findEnemy, double maxDistance)
        {
            var list = findEnemy ? _enemyList : _allyList;
            BattleUnit best = null;
            var bestDistance = maxDistance;
            for(int i = 0; i < list.Count; ++i)
            {
                var unit = list[i];
                if (unit.IsDead || (findEnemy && (IsOnField(unit) == false || unit.IsHidden)))
                {
                    continue;
                }
                var distance = Distance(x, y, unit.X, unit.Y);
                if (distance < bestDistance)
                {
                    best = unit;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private void UpdateUnits(double dt)
        {
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsDead)
                {
                    continue;
                }
                unit.Cooldown -= dt;
                if (unit.IsEnemy)
                {
                    UpdateEnemySummon(unit, dt);
                    unit.DefenseDownSeconds -= dt;
                    if (unit.StunSeconds > 0d)
                    {
                        unit.StunSeconds -= dt;
                        unit.IsMoving = false;
                        continue;
                    }
                    unit.SlowSeconds -= dt;
                    unit.PassiveSlow = _enemySlow;
                    UpdateEnemy(unit, dt);
                }
                else
                {
                    UpdatePoison(unit, dt);
                    if (unit.IsDead)
                    {
                        continue;
                    }
                    if (unit.ShieldSeconds > 0d)
                    {
                        unit.ShieldSeconds -= dt;
                        if (unit.ShieldSeconds <= 0d)
                        {
                            unit.Shield = 0d;
                        }
                    }
                    if (unit.BuffSeconds > 0d)
                    {
                        unit.BuffSeconds -= dt;
                        if (unit.BuffSeconds <= 0d)
                        {
                            unit.BuffDamage = 0d;
                            unit.BuffSpeed = 0d;
                        }
                    }
                    UpdateAlly(unit, dt);
                }
                if (Phase == BattlePhaseType.Ended)
                {
                    return;
                }
            }
        }

        private void UpdateAlly(BattleUnit unit, double dt)
        {
            if (unit.IsHealer)
            {
                UpdateHealer(unit);
                ReturnToCell(unit, dt);
                return;
            }

            GetHome(unit, out var homeX, out var homeY);
            if (Distance(unit.X, unit.Y, homeX, homeY) > _config.ArriveDistance)
            {
                ReturnToCell(unit, dt);
                return;
            }
            var reach = unit.Range + unit.Radius * _config.ReachRadiusRate;
            var target = FindNearest(unit.X, unit.Y, true, reach + unit.Radius * 4d);
            if (target == null || Distance(unit.X, unit.Y, target.X, target.Y) > reach + target.Radius)
            {
                unit.IsMoving = false;
                return;
            }
            Engage(unit, target, target.X, target.Y, target.Radius, false, true, dt);
        }

        private void UpdateEnemy(BattleUnit unit, double dt)
        {
            var target = _tauntSeconds > 0d ? null : FindNearest(unit.X, unit.Y, false, double.MaxValue);
            var canAttack = IsOnField(unit);
            if (target != null)
            {
                Engage(unit, target, target.X, target.Y, target.Radius, false, canAttack, dt);
                return;
            }
            Engage(unit, null, StoneX, StoneY, StoneRadius, true, canAttack, dt);
        }

        private void Engage(BattleUnit unit, BattleUnit target, double targetX, double targetY, double targetRadius, bool isStone, bool canAttack, double dt)
        {
            var distance = Distance(unit.X, unit.Y, targetX, targetY);
            Face(unit, targetX);
            if (distance > unit.Range + targetRadius + unit.Radius * _config.ReachRadiusRate)
            {
                if (unit.IsEnemy)
                {
                    MoveEnemy(unit, targetX, targetY, distance, dt);
                    return;
                }
                unit.X += (targetX - unit.X) / distance * unit.CurrentMoveSpeed * dt;
                unit.Y += (targetY - unit.Y) / distance * unit.CurrentMoveSpeed * dt;
                unit.IsMoving = true;
                return;
            }

            unit.IsMoving = false;
            if (unit.IsHidden)
            {
                Surface(unit);
            }
            if (canAttack == false || unit.Cooldown > 0d || unit.IsResting)
            {
                return;
            }
            unit.Cooldown = unit.IsEnemy ? unit.AttackInterval : unit.AttackInterval / (1d + _teamSpeed + unit.BuffSpeed + unit.WaveSpeed);
            UnitAttacked?.Invoke(unit);
            if (unit.IsEnemy)
            {
                AttackByEnemy(unit, target, isStone);
                return;
            }
            AttackByAlly(unit, target);
            TriggerSkills(unit, target);
        }

        private static void Face(BattleUnit unit, double targetX)
        {
            if (Math.Abs(targetX - unit.X) > 0.5d)
            {
                unit.FacingX = Math.Sign(targetX - unit.X);
            }
        }

        private void ReturnToCell(BattleUnit unit, double dt)
        {
            GetHome(unit, out var homeX, out var homeY);
            var distance = Distance(unit.X, unit.Y, homeX, homeY);
            if (distance <= _config.ArriveDistance)
            {
                unit.IsMoving = false;
                return;
            }
            Face(unit, homeX);
            var step = Math.Min(distance, unit.CurrentMoveSpeed * _config.RepositionSpeedRate * dt);
            unit.X += (homeX - unit.X) / distance * step;
            unit.Y += (homeY - unit.Y) / distance * step;
            unit.IsMoving = true;
        }

        private void UpdateHealer(BattleUnit healer)
        {
            if (healer.Cooldown > 0d)
            {
                return;
            }

            if (HealLowest(healer, (int)ApplyMods(healer.Hero, null, SkillParam.HealTarget, healer.Hero.HealTargetCount), healer.Hero.HealRate, healer.Hero.IsHealAround))
            {
                healer.Cooldown = healer.AttackInterval;
                UnitAttacked?.Invoke(healer);
                TriggerHealerSkills(healer);
            }
        }

        private bool HealLowest(BattleUnit healer, int targetCount, double rate, bool isAround)
        {
            _workList.Clear();
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit != healer && unit.IsEnemy == false && unit.IsDead == false && unit.Health < unit.MaxHealth
                    && (isAround == false || Distance(healer.X, healer.Y, unit.X, unit.Y) <= healer.Range))
                {
                    _workList.Add(unit);
                }
            }
            if (_workList.Count == 0)
            {
                return false;
            }

            _workList.Sort((a, b) => (a.Health / a.MaxHealth).CompareTo(b.Health / b.MaxHealth));
            var count = Math.Min(targetCount, _workList.Count);
            for(int i = 0; i < count; ++i)
            {
                var unit = _workList[i];
                var amount = Math.Ceiling(unit.MaxHealth * rate);
                unit.Health = Math.Min(unit.MaxHealth, unit.Health + amount);
                RaiseFloatText(unit.X, unit.Y - unit.Radius, Localization.GetString(LocalKey.Battle_CoinGain, amount), FloatTextType.Heal);
                UnitHealed?.Invoke(healer, unit);
            }
            return true;
        }

        private double GetHealAroundRange()
        {
            return _cellList.Count == 0 ? 0d : _cellList[0].Radius * 1.8d * 3d;
        }

        private void AttackByAlly(BattleUnit unit, BattleUnit target)
        {
            var damage = (HeroHelper.GetBaseAttack(unit.Hero) + unit.FlatAttack) * GetHeroMultiplier(unit.Hero) * (1d + _teamAttack + unit.BuffDamage + PassiveAttack(unit)) * CritMultiplier(unit);
            var style = HeroHelper.GetAttackStyle(unit.Hero);
            if (unit.Hero.AttackType == AttackType.Melee)
            {
                Damage(target, damage, null, style);
                return;
            }

            var root = GameRoot.Instance;
            var data = root.ProjectileDataContainer.Get(root.RaceDataContainer.Get(unit.Hero.RaceType).ProjectileType);
            SpawnProjectile(data, style, unit.X, unit.Y, target, damage, false, unit.IsMythic);
        }

        private void SpawnProjectile(ProjectileData data, AttackStyleData style, double x, double y, BattleUnit target, double damage, bool isEnemy, bool isMythic)
        {
            var projectile = new BattleProjectile
            {
                Data = data,
                Style = style,
                Target = target,
                IsEnemy = isEnemy,
                IsMythic = isMythic,
                TargetsStone = target == null,
                X = x,
                Y = y - _config.ProjectileSpawnHeight,
                TargetX = target == null ? StoneX : target.X,
                TargetY = target == null ? StoneY : target.Y,
                Damage = damage,
            };
            var launchDistance = Math.Max(0.01d, Distance(projectile.X, projectile.Y, projectile.TargetX, projectile.TargetY));
            projectile.DirectionX = (projectile.TargetX - projectile.X) / launchDistance;
            projectile.DirectionY = (projectile.TargetY - projectile.Y) / launchDistance;
            _projectileList.Add(projectile);
            ProjectileSpawned?.Invoke(projectile);
        }

        private void UpdateProjectiles(double dt)
        {
            for(int i = _projectileList.Count - 1; i >= 0; --i)
            {
                var projectile = _projectileList[i];
                if (projectile.Target != null && projectile.Target.IsDead == false)
                {
                    projectile.TargetX = projectile.Target.X;
                    projectile.TargetY = projectile.Target.Y;
                }

                var distance = Distance(projectile.X, projectile.Y, projectile.TargetX, projectile.TargetY);
                if (distance < _config.ProjectileHitDistance)
                {
                    HitProjectile(projectile);
                    projectile.IsDone = true;
                    _projectileList.RemoveAt(i);
                    if (Phase == BattlePhaseType.Ended)
                    {
                        return;
                    }
                    continue;
                }

                projectile.DirectionX = (projectile.TargetX - projectile.X) / distance;
                projectile.DirectionY = (projectile.TargetY - projectile.Y) / distance;
                projectile.X += projectile.DirectionX * projectile.Data.Speed * dt;
                projectile.Y += projectile.DirectionY * projectile.Data.Speed * dt;
            }
        }

        private void HitProjectile(BattleProjectile projectile)
        {
            if (projectile.TargetsStone)
            {
                DamageStone(projectile.Damage);
                return;
            }

            var splashRadius = projectile.IsMythic ? projectile.Data.MythicSplashRadius : projectile.Data.SplashRadius;
            if (projectile.IsEnemy || splashRadius <= 0d)
            {
                Damage(projectile.Target, projectile.Damage, projectile.Data, projectile.Style);
                return;
            }

            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy == false || unit.IsDead || Distance(unit.X, unit.Y, projectile.TargetX, projectile.TargetY) >= splashRadius)
                {
                    continue;
                }
                Damage(unit, unit == projectile.Target ? projectile.Damage : projectile.Damage * projectile.Data.SplashDamageRate, projectile.Data, projectile.Style);
            }
        }

        private void Damage(BattleUnit target, double damage, ProjectileData projectile = null, AttackStyleData style = null)
        {
            if (target.IsDead || target.IsHidden)
            {
                return;
            }

            if (target.IsEnemy)
            {
                damage *= Math.Max(_config.MinimumDamageRate, 1d - target.Enemy.Defense + _enemyDefenseDown + (target.DefenseDownSeconds > 0d ? target.DefenseDownRate : 0d));
            }
            damage = target.IsEnemy ? Math.Max(1d, Math.Round(damage)) : Math.Max(0.1d, damage);
            if (target.Shield > 0d)
            {
                var absorbed = Math.Min(target.Shield, damage);
                target.Shield -= absorbed;
                damage -= absorbed;
                if (damage <= 0d)
                {
                    target.HitFlashSeconds = 1d;
                    return;
                }
            }
            target.Health -= damage;
            target.HitFlashSeconds = 1d;
            target.HitProjectile = projectile;
            target.HitStyle = style;
            RaiseFloatText(target.X, target.Y - target.Radius, damage.ToString("0"), target.IsEnemy ? FloatTextType.EnemyDamage : FloatTextType.AllyDamage);
            if (target.Health >= 1d)
            {
                return;
            }

            target.Health = 0d;
            target.IsDead = true;
            if (target.IsEnemy == false)
            {
                return;
            }
            OnEnemyKilled();
            AddCoin((int)Math.Round(target.Coin * (1d + _waveCoinRate)), target.X, target.Y - target.Radius * 2d);
            if (target.IsBoss)
            {
                BannerRaised?.Invoke(Localization.GetString(LocalKey.Battle_BossDefeated), null);
            }
        }

        private void DamageStone(double damage)
        {
            if (damage <= 0d)
            {
                return;
            }

            damage = Math.Max(1d, Math.Round(damage));
            StoneHealth = Math.Max(0d, StoneHealth - damage);
            RaiseFloatText(StoneX, StoneY - StoneRadius * 2d, Localization.GetString(LocalKey.Battle_Damage, damage), FloatTextType.AllyDamage);
            StoneDamaged?.Invoke();
            if (StoneHealth <= 0d)
            {
                LoseBattle();
            }
        }

        private void UpdateOverlap()
        {
            var count = _unitList.Count;
            if (_gridNext.Length < count)
            {
                _gridNext = new int[count * 2];
            }
            Array.Fill(_gridHead, -1);
            var maxRadius = 1d;
            for(int i = 0; i < count; ++i)
            {
                maxRadius = Math.Max(maxRadius, _unitList[i].Radius);
            }
            var cell = maxRadius * 2d * _config.OverlapRate;
            for(int i = 0; i < count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsDead)
                {
                    continue;
                }
                var bucket = GridBucket((int)Math.Floor(unit.X / cell), (int)Math.Floor(unit.Y / cell));
                _gridNext[i] = _gridHead[bucket];
                _gridHead[bucket] = i;
            }

            Span<int> visited = stackalloc int[9];
            for(int i = 0; i < count; ++i)
            {
                var a = _unitList[i];
                if (a.IsDead)
                {
                    continue;
                }
                var cx = (int)Math.Floor(a.X / cell);
                var cy = (int)Math.Floor(a.Y / cell);
                var visitedCount = 0;
                for(int oy = -1; oy <= 1; ++oy)
                {
                    for(int ox = -1; ox <= 1; ++ox)
                    {
                        var bucket = GridBucket(cx + ox, cy + oy);
                        var isVisited = false;
                        for(int v = 0; v < visitedCount; ++v)
                        {
                            if (visited[v] == bucket)
                            {
                                isVisited = true;
                                break;
                            }
                        }
                        if (isVisited)
                        {
                            continue;
                        }
                        visited[visitedCount++] = bucket;
                        for(int j = _gridHead[bucket]; j >= 0; j = _gridNext[j])
                        {
                            if (j <= i)
                            {
                                continue;
                            }
                            var b = _unitList[j];
                            if (b.IsDead || (a.IsEnemy == false && b.IsEnemy == false))
                            {
                                continue;
                            }
                            var dx = b.X - a.X;
                            var dy = b.Y - a.Y;
                            var distance = Math.Max(0.01d, Math.Sqrt(dx * dx + dy * dy));
                            var minimum = (a.Radius + b.Radius) * _config.OverlapRate;
                            if (distance >= minimum)
                            {
                                continue;
                            }
                            var push = (minimum - distance) / 2d * (a.IsEnemy == b.IsEnemy ? _config.SameSideOverlapRate : _config.OtherSideOverlapRate);
                            a.X -= dx / distance * push;
                            a.Y -= dy / distance * push;
                            b.X += dx / distance * push;
                            b.Y += dy / distance * push;
                        }
                    }
                }
            }

            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy)
                {
                    continue;
                }
                unit.X = Math.Min(_config.FieldWidth - unit.Radius, Math.Max(unit.Radius, unit.X));
                unit.Y = Math.Min(FieldHeight - unit.Radius, Math.Max(unit.Radius, unit.Y));
            }
        }
    }
}

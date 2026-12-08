using System;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.Utility;

namespace Game.Battle
{
    public partial class BattleManager
    {
        private bool IsOnField(BattleUnit unit)
        {
            var margin = _config.EnemyVisibleMargin;
            return unit.X >= margin && unit.X <= _config.FieldWidth - margin && unit.Y >= margin && unit.Y <= FieldHeight - margin;
        }

        private EnemyData FindEnemyByType(EnemyType enemyType)
        {
            var enemyList = GameRoot.Instance.EnemyDataContainer.AllValueList;
            for(int i = 0; i < enemyList.Count; ++i)
            {
                if (enemyList[i].EnemyType == enemyType)
                {
                    return enemyList[i];
                }
            }
            return null;
        }

        private double GetKindRate(SpawnKindData kind, int waveNumber)
        {
            return Math.Min(kind.RateLimit, kind.RateStep * (waveNumber - kind.OpenWave + 1));
        }

        // 열린 종류가 비율만큼 나오고 나머지는 견습이다. 스테이지가 쓰는 등급 수를 넘는 등급은 열리지 않아 그 몫을 견습이 가져간다
        private EnemyData PickEnemy(int waveNumber, EnemyData apprentice)
        {
            var roll = RandomUtil.Range(0d, 1d);
            for(int i = 0; i < _openKindList.Count; ++i)
            {
                roll -= GetKindRate(_openKindList[i], waveNumber);
                if (roll < 0d)
                {
                    return GameRoot.Instance.EnemyDataContainer.Get(_openKindList[i].EnemyId);
                }
            }
            return apprentice;
        }

        // 한 방향이 MainDirectionRate, 나머지 방향이 같은 몫으로 나눈다
        private int PickDirection()
        {
            if (RandomUtil.Chance(_spawn.MainDirectionRate))
            {
                return _mainDirection;
            }
            var index = RandomUtil.Index(_spawn.DirectionCount - 1);
            return index >= _mainDirection ? index + 1 : index;
        }

        // 웨이브 하나 분량의 악마를 미리 짜 둔다. 호흡, 무리, 질주 떼, 보스를 모두 여기서 정한다
        private void PlanSpawn(int waveNumber)
        {
            _spawnList.Clear();
            var root = GameRoot.Instance;
            var apprentice = FindEnemyByType(EnemyType.Apprentice);
            var rush = FindEnemyByType(EnemyType.Rush);
            _openKindList.Clear();
            var kindList = root.SpawnKindDataContainer.AllValueList;
            for(int i = 0; i < kindList.Count; ++i)
            {
                var enemy = root.EnemyDataContainer.Get(kindList[i].EnemyId);
                if (waveNumber >= kindList[i].OpenWave && (enemy.GradeOrder <= 0 || enemy.GradeOrder <= Stage.EnemyGradeCount))
                {
                    _openKindList.Add(kindList[i]);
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
                // 무리로 나온 만큼 다음 간격을 늘려 초당 마릿수를 지킨다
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

            if (waveNumber == WaveCount)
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

        // 방향 0 위, 1 오른쪽, 2 아래, 3 왼쪽. 한 지점을 고르고 좌우상하로 흩뜨린다
        private void SpawnEnemy(BattleSpawn spawn)
        {
            var enemy = spawn.Enemy;
            if (enemy.EnemyType == EnemyType.Boss)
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

            var unit = new BattleUnit
            {
                Uid = ++_uidSeed,
                Enemy = enemy,
                X = x,
                Y = y,
                Health = spawn.Health,
                MaxHealth = spawn.Health,
                Attack = enemy.Attack * _waveAttackScale,
                Radius = enemy.Radius,
                Range = enemy.Range,
                MoveSpeed = enemy.MoveSpeed * RandomUtil.Range(1d - _config.EnemySpeedJitter, 1d + _config.EnemySpeedJitter),
                AttackInterval = enemy.Cooldown,
                Cooldown = RandomUtil.Range((double)_config.EnemyFirstCooldownMinimum, _config.EnemyFirstCooldownMaximum),
                Coin = enemy.KillCoin,
            };
            _unitList.Add(unit);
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

        // 근접 대영웅은 휘두른 칼이 닿는 사거리 안의 악마를 모두 벤다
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

        // 보낸 자리로 가서 사거리 안에 적이 있으면 머물러 싸우고, 없으면 제자리로 돌아온다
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
                // 도착한 자리에서 적이 있으면 계속 싸우고, 없어진 뒤에도 잠깐 머문 다음 돌아온다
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

        private BattleUnit FindNearest(double x, double y, bool findEnemy, double maxDistance)
        {
            BattleUnit best = null;
            var bestDistance = maxDistance;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsDead || unit.IsEnemy != findEnemy || (findEnemy && IsOnField(unit) == false))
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

            // 영웅은 칸에서 움직이지 않는다. 새로 놓거나 옮긴 영웅만 칸까지 걸어가고, 그 뒤로는 사거리 안의 적만 친다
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

        // 악마는 가장 가까운 영웅을 노리고, 영웅이 없거나 도발에 걸리면 소환석을 노린다. 화면 밖에서는 걷기만 한다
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
                unit.X += (targetX - unit.X) / distance * unit.CurrentMoveSpeed * dt;
                unit.Y += (targetY - unit.Y) / distance * unit.CurrentMoveSpeed * dt;
                unit.IsMoving = true;
                return;
            }

            unit.IsMoving = false;
            if (canAttack == false || unit.Cooldown > 0d)
            {
                return;
            }
            unit.Cooldown = unit.IsEnemy ? unit.AttackInterval : unit.AttackInterval / (1d + _teamSpeed + unit.BuffSpeed);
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
            // 칸으로 돌아갈 때는 답답하지 않게 빨리 걷는다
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

            _workList.Clear();
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit != healer && unit.IsEnemy == false && unit.IsDead == false && unit.Health < unit.MaxHealth
                    && (healer.Hero.IsHealAround == false || Distance(healer.X, healer.Y, unit.X, unit.Y) <= healer.Range))
                {
                    _workList.Add(unit);
                }
            }
            if (_workList.Count == 0)
            {
                return;
            }

            _workList.Sort((a, b) => (a.Health / a.MaxHealth).CompareTo(b.Health / b.MaxHealth));
            healer.Cooldown = healer.AttackInterval;
            UnitAttacked?.Invoke(healer);
            var count = Math.Min(healer.Hero.HealTargetCount, _workList.Count);
            for(int i = 0; i < count; ++i)
            {
                var unit = _workList[i];
                var amount = Math.Ceiling(unit.MaxHealth * healer.Hero.HealRate);
                unit.Health = Math.Min(unit.MaxHealth, unit.Health + amount);
                RaiseFloatText(unit.X, unit.Y - unit.Radius, Localization.GetString(LocalKey.Battle_CoinGain, amount), FloatTextType.Heal);
                UnitHealed?.Invoke(healer, unit);
            }
        }

        // 육각 격자라 붙은 칸의 중심 거리는 반지름의 √3배다. 1.8 은 오차 여유. 주변 치유는 한 줄 끝에서 끝(4칸, 세 걸음)까지 닿는다.
        private double GetHealAroundRange()
        {
            return _cellList.Count == 0 ? 0d : _cellList[0].Radius * 1.8d * 3d;
        }

        private void AttackByAlly(BattleUnit unit, BattleUnit target)
        {
            var damage = HeroHelper.GetBaseAttack(unit.Hero) * GetHeroMultiplier(unit.Hero) * (1d + _teamAttack + unit.BuffDamage);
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

        private void AttackByEnemy(BattleUnit unit, BattleUnit target, bool isStone)
        {
            if (unit.Range > _config.RangedEnemyRangeThreshold)
            {
                var data = GameRoot.Instance.ProjectileDataContainer.Get(ProjectileType.Dark);
                SpawnProjectile(data, null, unit.X, unit.Y, target, isStone && _tauntSeconds > 0d ? 0d : unit.Attack, true, false);
                return;
            }
            if (isStone)
            {
                DamageStone(_tauntSeconds > 0d ? 0d : unit.Attack);
                return;
            }
            if (unit.IsBoss == false)
            {
                Damage(target, unit.Attack);
                return;
            }

            _workList.Clear();
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var ally = _unitList[i];
                if (ally.IsEnemy == false && ally.IsDead == false && Distance(ally.X, ally.Y, target.X, target.Y) < _config.BossSplashWidth)
                {
                    _workList.Add(ally);
                }
            }
            var targetX = target.X;
            var targetY = target.Y;
            _workList.Sort((a, b) => Distance(a.X, a.Y, targetX, targetY).CompareTo(Distance(b.X, b.Y, targetX, targetY)));
            var count = Math.Min(_config.BossSplashTargetCount, _workList.Count);
            for(int i = 0; i < count; ++i)
            {
                Damage(_workList[i], unit.Attack);
            }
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
            if (target.IsDead)
            {
                return;
            }

            if (target.IsEnemy)
            {
                damage *= 1d + _enemyDefenseDown;
            }
            damage = Math.Max(1d, Math.Round(damage));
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
            AddCoin(target.Coin, target.X, target.Y - target.Radius * 2d);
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
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var a = _unitList[i];
                if (a.IsDead)
                {
                    continue;
                }
                for(int j = i + 1; j < _unitList.Count; ++j)
                {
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

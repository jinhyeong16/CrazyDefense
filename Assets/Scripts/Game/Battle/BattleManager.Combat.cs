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
            return ((x * 73856093) ^ (y * 19349663)) & (HashSize - 1);
        }

        private const int NumberCacheLimit = 10000;

        private static readonly string[] NumberCache = new string[NumberCacheLimit];

        private static string GetNumberText(double value)
        {
            var number = (long)Math.Round(value, MidpointRounding.AwayFromZero);
            if (number < 0 || number >= NumberCacheLimit)
            {
                return number.ToString();
            }
            return NumberCache[number] ?? (NumberCache[number] = number.ToString());
        }

        private BattleUnit CreateEnemy(EnemyData enemy, double x, double y, double health)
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
            return unit;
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
                if (unit.IsDead || (findEnemy && unit.IsHidden))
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
                    UpdateBurn(unit, dt);
                    if (unit.IsDead)
                    {
                        continue;
                    }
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
                    if (unit.AmpSeconds > 0d)
                    {
                        unit.AmpSeconds -= dt;
                        unit.AmpElapsed += dt;
                    }
                    if (unit.FlameSeconds > 0d)
                    {
                        unit.FlameSeconds -= dt;
                        if (unit.FlameSeconds <= 0d)
                        {
                            unit.Health = 0d;
                            unit.IsDead = true;
                            continue;
                        }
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
            if (unit.IsTemp)
            {
                UpdateTempAlly(unit, dt);
                return;
            }
            if (unit.IsHealer)
            {
                UpdateHealer(unit);
                if (IsTestMode)
                {
                    ReturnToCell(unit, dt);
                    return;
                }
                var near = HasHurtAlly(unit) ? null : FindNearest(unit.X, unit.Y, true, _config.EnemyAggroRange);
                if (near != null)
                {
                    Engage(unit, near, near.X, near.Y, near.Radius, false, dt);
                    return;
                }
                FollowGroup(unit, dt);
                return;
            }

            if (IsTestMode)
            {
                UpdateHoldAlly(unit, dt);
                return;
            }
            var target = FindNearest(unit.X, unit.Y, true, double.MaxValue);
            if (target == null)
            {
                unit.IsMoving = false;
                return;
            }
            Engage(unit, target, target.X, target.Y, target.Radius, true, dt);
        }

        private void UpdateHoldAlly(BattleUnit unit, double dt)
        {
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
            Engage(unit, target, target.X, target.Y, target.Radius, true, dt);
        }

        private bool HasHurtAlly(BattleUnit healer)
        {
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var ally = _allyList[i];
                if (ally != healer && ally.IsDead == false && ally.Health < ally.MaxHealth)
                {
                    return true;
                }
            }
            return false;
        }

        private void FollowGroup(BattleUnit healer, double dt)
        {
            var count = 0;
            var x = 0d;
            var y = 0d;
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var ally = _allyList[i];
                if (ally.IsDead || ally.IsTemp || ally.IsHealer)
                {
                    continue;
                }
                x += ally.X;
                y += ally.Y;
                ++count;
            }
            if (count == 0)
            {
                healer.IsMoving = false;
                return;
            }
            x /= count;
            y = y / count + _config.HealerFollowDistance;
            var distance = Distance(healer.X, healer.Y, x, y);
            if (distance <= _config.ArriveDistance)
            {
                healer.IsMoving = false;
                return;
            }
            Face(healer, x);
            var step = Math.Min(distance, healer.CurrentMoveSpeed * dt);
            healer.X += (x - healer.X) / distance * step;
            healer.Y += (y - healer.Y) / distance * step;
            healer.IsMoving = true;
        }

        private void UpdateEnemy(BattleUnit unit, double dt)
        {
            var target = FindNearest(unit.X, unit.Y, false, double.MaxValue);
            if (target == null)
            {
                unit.IsMoving = false;
                return;
            }
            if (unit.IsAggro == false)
            {
                if (FightSeconds < _config.EnemyForceAggroSeconds && Distance(unit.X, unit.Y, target.X, target.Y) > _config.EnemyAggroRange)
                {
                    unit.IsMoving = false;
                    return;
                }
                unit.IsAggro = true;
            }
            Engage(unit, target, target.X, target.Y, target.Radius, true, dt);
        }

        private void Engage(BattleUnit unit, BattleUnit target, double targetX, double targetY, double targetRadius, bool canAttack, double dt)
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
            unit.Cooldown = unit.IsEnemy ? unit.AttackInterval : unit.AttackInterval / (1d + _teamSpeed + unit.BuffSpeed + unit.WaveSpeed + SpeedExtra(unit));
            UnitAttacked?.Invoke(unit);
            if (unit.IsEnemy)
            {
                AttackByEnemy(unit, target);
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
                OnHealed(healer, unit);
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
            if (TryStepStrike(unit, target))
            {
                return;
            }
            var damage = (HeroHelper.GetBaseAttack(unit.Hero) + unit.FlatAttack) * GetHeroMultiplier(unit.Hero) * (1d + _teamAttack + unit.BuffDamage + PassiveAttack(unit) + AttackExtra(unit)) * CritMultiplier(unit);
            damage = ApplyAttackEffects(unit, target, damage);
            if (TryReleaseAttack(unit, target, damage))
            {
                return;
            }
            var style = HeroHelper.GetAttackStyle(unit.Hero);
            if (unit.Hero.AttackType == AttackType.Melee)
            {
                Lifesteal(unit, Damage(target, damage, null, style));
                return;
            }

            var root = GameRoot.Instance;
            var data = root.ProjectileDataContainer.Get(root.RaceDataContainer.Get(unit.Hero.RaceType).ProjectileType);
            SpawnProjectile(data, style, unit.X, unit.Y, target, damage, false, unit.IsMythic);
        }

        private void SpawnProjectile(ProjectileData data, AttackStyleData style, double x, double y, BattleUnit target, double damage, bool isEnemy, bool isMythic, bool isVisualOnly = false)
        {
            var projectile = new BattleProjectile
            {
                Data = data,
                Style = style,
                Target = target,
                IsEnemy = isEnemy,
                IsMythic = isMythic,
                X = x,
                Y = y - _config.ProjectileSpawnHeight,
                TargetX = target.X,
                TargetY = target.Y,
                Damage = damage,
                IsVisualOnly = isVisualOnly,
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
            if (projectile.IsVisualOnly)
            {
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

        private double Damage(BattleUnit target, double damage, ProjectileData projectile = null, AttackStyleData style = null)
        {
            if (target.IsDead || target.IsHidden)
            {
                return 0d;
            }
            if (target.FlameSeconds > 0d)
            {
                target.HitFlashSeconds = 1d;
                return 0d;
            }

            if (target.IsEnemy)
            {
                target.IsAggro = true;
                damage *= Math.Max(_config.MinimumDamageRate, 1d - target.Enemy.Defense + _enemyDefenseDown + (target.DefenseDownSeconds > 0d ? target.DefenseDownRate : 0d));
            }
            damage = target.IsEnemy ? Math.Max(1d, Math.Round(damage)) : Math.Max(0.1d, damage);
            var dealt = damage;
            if (target.Shield > 0d)
            {
                var absorbed = Math.Min(target.Shield, damage);
                target.Shield -= absorbed;
                damage -= absorbed;
                if (damage <= 0d)
                {
                    target.HitFlashSeconds = 1d;
                    return dealt;
                }
            }
            target.Health -= damage;
            target.HitFlashSeconds = 1d;
            target.HitProjectile = projectile;
            target.HitStyle = style;
            RaiseFloatText(target.X, target.Y - target.Radius, GetNumberText(damage), target.IsEnemy ? FloatTextType.EnemyDamage : FloatTextType.AllyDamage);
            if (target.Health >= 1d)
            {
                return dealt;
            }

            if (target.IsEnemy == false && TryLastFlame(target))
            {
                return dealt;
            }
            target.Health = 0d;
            target.IsDead = true;
            if (target.IsEnemy == false)
            {
                return dealt;
            }
            KillEnemy(target, 1d);
            return dealt;
        }

        private void KillEnemy(BattleUnit target, double coinRate)
        {
            target.Health = 0d;
            target.IsDead = true;
            OnEnemyKilled();
            var rate = _waveCoinRate + (_chestCoinSeconds > 0d ? _chestCoinRate : 0d);
            var bonus = 0;
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var ally = _allyList[i];
                if (ally.IsDead || ally.CellIndex < 0 || ally.SkillList == null)
                {
                    continue;
                }
                for(int j = 0; j < ally.SkillList.Count; ++j)
                {
                    var skill = ally.SkillList[j];
                    if (skill.IsCoin == false)
                    {
                        continue;
                    }
                    if (skill.HasParam(SkillParam.ChanceAlt))
                    {
                        bonus += RandomUtil.Chance(Param(ally, skill, SkillParam.ChanceAlt) / 100d) ? (int)Param(ally, skill, SkillParam.Count) : 0;
                        continue;
                    }
                    rate += Param(ally, skill, SkillParam.Percent) / 100d;
                }
            }
            var gold = (int)Math.Round(target.Coin * (1d + rate) * coinRate) + bonus;
            Coin += gold;
            CoinDropped?.Invoke(target, gold);
            Touch();
            if (target.IsBoss)
            {
                BannerRaised?.Invoke(Localization.GetString(LocalKey.Battle_BossDefeated), null);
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

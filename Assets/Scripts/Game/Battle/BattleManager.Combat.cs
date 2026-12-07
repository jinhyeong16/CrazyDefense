using System;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.Utility;

namespace Game.Battle
{
    public partial class BattleManager
    {
        private bool HasEnemy()
        {
            for(int i = 0; i < _unitList.Count; ++i)
            {
                if (_unitList[i].IsEnemy && _unitList[i].IsDead == false)
                {
                    return true;
                }
            }
            return false;
        }

        private void UpdateSpawn(double dt)
        {
            _spawnSeconds -= dt;
            if (_spawnList.Count == 0 || _spawnSeconds > 0d)
            {
                return;
            }

            var spawn = _spawnList[0];
            _spawnList.RemoveAt(0);
            SpawnEnemy(spawn.Enemy);
            _spawnSeconds = spawn.Gap * RandomUtil.Range(1d - _config.SpawnIntervalJitter, 1d + _config.SpawnIntervalJitter);
        }

        private void SpawnEnemy(EnemyData enemy)
        {
            var isBoss = enemy.EnemyType == EnemyType.Boss;
            var healthScale = _stageMultiplier * (1d + WaveIndex * (double)_config.EnemyGrowthPerWave) * _config.EnemyHealthRate;
            var attackScale = _stageMultiplier * (1d + WaveIndex * (double)_config.EnemyGrowthPerWave) * _config.EnemyAttackRate;
            if (isBoss)
            {
                healthScale = _stageMultiplier * (WaveIndex + 1 >= WaveCount ? _config.FinalBossMultiplier : 1d);
                attackScale = healthScale;
                BannerRaised?.Invoke(enemy.Name, Localization.GetString(LocalKey.Battle_BossAppear));
            }

            var health = enemy.Health * healthScale;
            var unit = new BattleUnit
            {
                Uid = ++_uidSeed,
                Enemy = enemy,
                X = _config.FieldWidth + _config.EnemySpawnOffset + RandomUtil.Range(0d, _config.EnemySpawnJitter),
                Y = RandomUtil.Range(FieldTop, FieldBottom),
                Health = health,
                MaxHealth = health,
                Attack = enemy.Attack * attackScale,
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
            _greatHeroCooldown -= dt;
            if (_greatHeroCooldown > 0d)
            {
                return;
            }

            var target = FindNearest(GreatHeroX, GreatHeroY, true, _greatHero.Range, double.MaxValue);
            if (target == null)
            {
                return;
            }
            _greatHeroCooldown = _greatHero.Cooldown;
            var data = GameRoot.Instance.ProjectileDataContainer.Get(_greatHero.ProjectileType);
            SpawnProjectile(data, null, GreatHeroX, GreatHeroY, target, _greatHero.Attack * _stageMultiplier, false, false);
        }

        private BattleUnit FindNearest(double x, double y, bool findEnemy, double maxDistance, double maxX, double homeX = 0d, double homeY = 0d, double maxHomeDistance = double.MaxValue)
        {
            BattleUnit best = null;
            var bestDistance = maxDistance;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsDead || unit.IsEnemy != findEnemy || unit.X >= maxX)
                {
                    continue;
                }
                if (maxHomeDistance < double.MaxValue && Distance(homeX, homeY, unit.X, unit.Y) - unit.Radius > maxHomeDistance)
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
                    UpdateEnemy(unit, dt);
                }
                else
                {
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

            BattleUnit target = null;
            if (Phase == BattlePhaseType.Wave)
            {
                var search = Math.Max(unit.Range + unit.Radius + _config.SearchRangeBonus, _config.SearchRangeMinimum);
                var home = _cellList[unit.CellIndex];
                var leash = _config.HeroLeashDistance + unit.Range + unit.Radius * _config.ReachRadiusRate;
                target = FindNearest(unit.X, unit.Y, true, search, _config.FieldWidth - _config.EnemyVisibleMargin, home.X, home.Y, leash);
            }
            if (target == null)
            {
                // 웨이브 중에는 싸우던 자리에 그대로 서 있고, 정비 단계가 되면 제 칸으로 돌아온다
                if (Phase == BattlePhaseType.Wave)
                {
                    unit.IsMoving = false;
                    return;
                }
                ReturnToCell(unit, dt);
                return;
            }
            Engage(unit, target, target.X, target.Y, target.Radius, false, dt);
        }

        private void UpdateEnemy(BattleUnit unit, double dt)
        {
            // 화면 밖에서는 쏘지 않고 걸어 들어온다. 아군이 화면 안의 적만 찾는 것과 같은 기준이다
            if (unit.X > _config.FieldWidth - _config.EnemyVisibleMargin)
            {
                unit.X -= unit.MoveSpeed * dt;
                unit.IsMoving = true;
                return;
            }
            var target = FindNearest(unit.X, unit.Y, false, _config.AggroRange + unit.Range, double.MaxValue);
            if (target != null)
            {
                Engage(unit, target, target.X, target.Y, target.Radius, false, dt);
                return;
            }
            if (unit.X - unit.Range - unit.Radius * _config.ReachRadiusRate <= _config.FrontLineX)
            {
                Engage(unit, null, unit.X, unit.Y, _greatHero.Radius, true, dt);
                return;
            }
            unit.X -= unit.MoveSpeed * dt;
            unit.IsMoving = true;
        }

        private void Engage(BattleUnit unit, BattleUnit target, double targetX, double targetY, double targetRadius, bool isGreatHero, double dt)
        {
            var distance = isGreatHero ? 0d : Distance(unit.X, unit.Y, targetX, targetY);
            if (distance > unit.Range + targetRadius + unit.Radius * _config.ReachRadiusRate)
            {
                unit.X += (targetX - unit.X) / distance * unit.MoveSpeed * dt;
                unit.Y += (targetY - unit.Y) / distance * unit.MoveSpeed * dt;
                unit.IsMoving = true;
                return;
            }

            unit.IsMoving = false;
            if (unit.Cooldown > 0d)
            {
                return;
            }
            unit.Cooldown = unit.AttackInterval;
            UnitAttacked?.Invoke(unit);
            if (unit.IsEnemy)
            {
                AttackByEnemy(unit, target, isGreatHero);
                return;
            }
            AttackByAlly(unit, target);
        }

        private void ReturnToCell(BattleUnit unit, double dt)
        {
            var cell = _cellList[unit.CellIndex];
            var distance = Distance(unit.X, unit.Y, cell.X, cell.Y);
            if (distance <= _config.ArriveDistance)
            {
                unit.IsMoving = false;
                return;
            }
            var step = Math.Min(distance, unit.MoveSpeed * dt);
            unit.X += (cell.X - unit.X) / distance * step;
            unit.Y += (cell.Y - unit.Y) / distance * step;
            unit.IsMoving = true;
        }

        private void UpdateHealer(BattleUnit healer)
        {
            if (healer.Cooldown > 0d || Phase != BattlePhaseType.Wave)
            {
                return;
            }

            _workList.Clear();
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit != healer && unit.IsEnemy == false && unit.IsDead == false && unit.Health < unit.MaxHealth
                    && (healer.Hero.IsHealAround == false || IsAdjacentCell(healer.CellIndex, unit.CellIndex)))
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

        // 육각 격자라 붙은 칸의 중심 거리는 반지름의 √3배다. 1.8 은 오차 여유.
        private bool IsAdjacentCell(int a, int b)
        {
            if (a < 0 || b < 0 || a >= _cellList.Count || b >= _cellList.Count)
            {
                return false;
            }

            var dx = _cellList[a].X - _cellList[b].X;
            var dy = _cellList[a].Y - _cellList[b].Y;
            var reach = _cellList[a].Radius * 1.8d;
            return dx * dx + dy * dy <= reach * reach;
        }

        private void AttackByAlly(BattleUnit unit, BattleUnit target)
        {
            var damage = HeroHelper.GetBaseAttack(unit.Hero) * GetHeroMultiplier(unit.Hero);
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

        private void AttackByEnemy(BattleUnit unit, BattleUnit target, bool isGreatHero)
        {
            if (unit.Range > _config.RangedEnemyRangeThreshold)
            {
                var data = GameRoot.Instance.ProjectileDataContainer.Get(ProjectileType.Dark);
                SpawnProjectile(data, null, unit.X, unit.Y, target, unit.Attack, true, false);
                return;
            }
            if (isGreatHero)
            {
                DamageGreatHero(unit.Attack);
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
                if (ally.IsEnemy == false && ally.IsDead == false && Math.Abs(ally.X - target.X) < _config.BossSplashWidth)
                {
                    _workList.Add(ally);
                }
            }
            var targetX = target.X;
            _workList.Sort((a, b) => Math.Abs(a.X - targetX).CompareTo(Math.Abs(b.X - targetX)));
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
                TargetsGreatHero = target == null,
                X = x,
                Y = y - _config.ProjectileSpawnHeight,
                TargetX = target == null ? GreatHeroX : target.X,
                TargetY = target == null ? y : target.Y,
                DirectionX = isEnemy ? -1d : 1d,
                Damage = damage,
            };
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
            if (projectile.TargetsGreatHero)
            {
                DamageGreatHero(projectile.Damage);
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

        private void DamageGreatHero(double damage)
        {
            damage = Math.Max(1d, Math.Round(damage));
            GreatHeroHealth = Math.Max(0d, GreatHeroHealth - damage);
            RaiseFloatText(GreatHeroX, GreatHeroY - _greatHero.Radius * 2d, Localization.GetString(LocalKey.Battle_Damage, damage), FloatTextType.AllyDamage);
            GreatHeroDamaged?.Invoke();
            if (GreatHeroHealth <= 0d)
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
                unit.X = Math.Min(_config.FieldWidth + _config.FieldRightMargin, Math.Max(_config.FieldLeftLimit, unit.X));
                unit.Y = Math.Min(FieldBottom, Math.Max(FieldTop, unit.Y));
            }
        }
    }
}

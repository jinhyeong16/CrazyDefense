using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Battle
{
    public partial class BattleManager
    {
        private void BuildStageEnemies()
        {
            _stageEnemyDict.Clear();
            _burstEnemy = null;
            var list = GameRoot.Instance.EnemyDataContainer.AllValueList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].StageId != Stage.Id)
                {
                    continue;
                }
                _stageEnemyDict[(list[i].Tier, list[i].TierOrder)] = list[i];
                if (list[i].IsBurst)
                {
                    _burstEnemy = list[i];
                }
            }
        }

        private EnemyData FindStageEnemy(EnemyTierType tier, int order)
        {
            return _stageEnemyDict.TryGetValue((tier, order), out var enemy) ? enemy : null;
        }

        private void MoveEnemy(BattleUnit unit, double targetX, double targetY, double distance, double dt)
        {
            var m = _monster;
            var dirX = (targetX - unit.X) / distance;
            var dirY = (targetY - unit.Y) / distance;
            var rate = 1d;
            var side = 0d;
            switch (unit.Enemy.MovePattern)
            {
                case EnemyMoveType.Zigzag:
                    side = Math.Sin(_battleSeconds * m.ZigzagSpeed + unit.Uid) * m.ZigzagSide;
                    break;
                case EnemyMoveType.Wave:
                    side = Math.Sin(_battleSeconds * m.WaveSpeed + unit.Uid) * m.WaveSide;
                    break;
                case EnemyMoveType.Spiral:
                    side = (unit.Uid % 2 == 0 ? 1d : -1d) * m.SpiralSide;
                    break;
                case EnemyMoveType.Roll:
                    rate = m.RollMinRate + (m.RollMaxRate - m.RollMinRate) * (1d - Math.Min(1d, distance / m.RollDistance));
                    break;
                case EnemyMoveType.Leap:
                    rate = (_battleSeconds + unit.Uid * 0.37d) % m.LeapCycleSeconds < m.LeapSeconds ? m.LeapSpeedRate : 1d;
                    break;
                case EnemyMoveType.Burrow:
                    if (unit.MoveState == 0)
                    {
                        if (distance <= m.BurrowSurfaceDistance)
                        {
                            Surface(unit);
                        }
                        else
                        {
                            unit.IsHidden = true;
                            rate = m.BurrowSpeedRate;
                        }
                    }
                    break;
                case EnemyMoveType.Charge:
                    rate = UpdateCharge(unit, distance, ref dirX, ref dirY);
                    break;
            }
            var step = unit.CurrentMoveSpeed * rate * dt / Math.Sqrt(1d + side * side);
            unit.X += (dirX - dirY * side) * step;
            unit.Y += (dirY + dirX * side) * step;
            unit.IsMoving = rate > 0d;
        }

        private double UpdateCharge(BattleUnit unit, double distance, ref double dirX, ref double dirY)
        {
            var m = _monster;
            if (unit.MoveState == 0)
            {
                if (distance >= m.ChargeTriggerDistance || _battleSeconds < unit.MoveClock)
                {
                    return 1d;
                }
                unit.MoveState = 1;
                unit.MoveClock = _battleSeconds + m.ChargeWindupSeconds;
                return 0d;
            }
            if (unit.MoveState == 1)
            {
                if (_battleSeconds < unit.MoveClock)
                {
                    return 0d;
                }
                unit.MoveState = 2;
                unit.MoveClock = _battleSeconds + m.ChargeSeconds;
                unit.MoveDirX = dirX;
                unit.MoveDirY = dirY;
            }
            dirX = unit.MoveDirX;
            dirY = unit.MoveDirY;
            if (_battleSeconds < unit.MoveClock)
            {
                return m.ChargeSpeedRate;
            }
            unit.MoveState = 0;
            unit.MoveClock = _battleSeconds + m.ChargeCooldownSeconds;
            return 1d;
        }

        private void Surface(BattleUnit unit)
        {
            unit.MoveState = 1;
            unit.IsHidden = false;
            if (unit.Enemy.AttackPattern == EnemyAttackType.Shockwave)
            {
                Blast(unit.X, unit.Y, _monster.ShockwaveRadius, unit.Attack * _monster.ShockwaveDamageRate, AreaEffectType.Shockwave);
            }
        }

        private void AttackByEnemy(BattleUnit unit, BattleUnit target, bool isStone)
        {
            var m = _monster;
            var damage = isStone && _tauntSeconds > 0d ? 0d : unit.Attack;
            var x = target == null ? StoneX : target.X;
            var y = target == null ? StoneY : target.Y;
            switch (unit.Enemy.AttackPattern)
            {
                case EnemyAttackType.Projectile:
                    SpawnProjectile(GameRoot.Instance.ProjectileDataContainer.Get(ProjectileType.Dark), null, unit.X, unit.Y, target, damage, true, false);
                    break;
                case EnemyAttackType.Lob:
                    AddZone(x, y, m.LobRadius, damage * m.LobDamageRate, m.LobDelaySeconds, 0d, 0d);
                    break;
                case EnemyAttackType.Zone:
                    AddZone(x, y, m.ZoneRadius, damage * m.ZoneDamageRate, m.LobDelaySeconds, m.ZoneSeconds, m.ZoneTickSeconds);
                    break;
                case EnemyAttackType.Shockwave:
                    Blast(unit.X, unit.Y, m.ShockwaveRadius, damage * m.ShockwaveDamageRate, AreaEffectType.Shockwave);
                    break;
                case EnemyAttackType.Explode:
                    Blast(unit.X, unit.Y, m.ExplodeRadius, damage * m.ExplodeDamageRate, AreaEffectType.Blast);
                    Damage(unit, unit.MaxHealth);
                    break;
                case EnemyAttackType.PoisonBite:
                    HitTarget(target, isStone, damage);
                    if (isStone == false)
                    {
                        target.PoisonSeconds = m.PoisonSeconds;
                        target.PoisonTick = m.PoisonTickSeconds;
                        target.PoisonDamage = damage * m.PoisonDamageRate;
                    }
                    break;
                default:
                    HitTarget(target, isStone, damage);
                    break;
            }
        }

        private void HitTarget(BattleUnit target, bool isStone, double damage)
        {
            if (isStone)
            {
                DamageStone(damage);
                return;
            }
            Damage(target, damage);
        }

        private void Blast(double x, double y, double radius, double damage, AreaEffectType effect)
        {
            AreaEffectRaised?.Invoke(effect, x, y, radius);
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var ally = _unitList[i];
                if (ally.IsEnemy || ally.IsDead || Distance(ally.X, ally.Y, x, y) > radius + ally.Radius)
                {
                    continue;
                }
                Damage(ally, damage);
            }
            if (Distance(StoneX, StoneY, x, y) <= radius + StoneRadius)
            {
                DamageStone(_tauntSeconds > 0d ? 0d : damage);
            }
        }

        private void AddZone(double x, double y, double radius, double damage, double delay, double seconds, double tickSeconds)
        {
            _zoneList.Add(new BattleZone { X = x, Y = y, Radius = radius, Damage = damage, Delay = delay, Seconds = seconds, TickSeconds = tickSeconds });
            AreaEffectRaised?.Invoke(AreaEffectType.Telegraph, x, y, radius);
        }

        private void UpdateZones(double dt)
        {
            for(int i = _zoneList.Count - 1; i >= 0; --i)
            {
                var zone = _zoneList[i];
                if (zone.Delay > 0d)
                {
                    zone.Delay -= dt;
                    if (zone.Delay > 0d)
                    {
                        continue;
                    }
                    if (zone.Seconds <= 0d)
                    {
                        Blast(zone.X, zone.Y, zone.Radius, zone.Damage, AreaEffectType.Blast);
                        _zoneList.RemoveAt(i);
                        continue;
                    }
                }
                zone.Seconds -= dt;
                zone.TickLeft -= dt;
                if (zone.TickLeft <= 0d)
                {
                    zone.TickLeft += zone.TickSeconds;
                    Blast(zone.X, zone.Y, zone.Radius, zone.Damage, AreaEffectType.Poison);
                }
                if (zone.Seconds <= 0d)
                {
                    _zoneList.RemoveAt(i);
                }
            }
        }

        private void UpdatePoison(BattleUnit unit, double dt)
        {
            if (unit.PoisonSeconds <= 0d)
            {
                return;
            }
            unit.PoisonSeconds -= dt;
            unit.PoisonTick -= dt;
            if (unit.PoisonTick > 0d)
            {
                return;
            }
            unit.PoisonTick += _monster.PoisonTickSeconds;
            Damage(unit, unit.PoisonDamage);
        }

        private void UpdateEnemySummon(BattleUnit unit, double dt)
        {
            if (unit.Enemy.SummonEnemyId <= 0 || unit.IsHidden || IsOnField(unit) == false)
            {
                return;
            }
            unit.SummonClock -= dt;
            if (unit.SummonClock > 0d)
            {
                return;
            }
            unit.SummonClock = _spawn.SummonInterval;
            var enemy = GameRoot.Instance.EnemyDataContainer.Get(unit.Enemy.SummonEnemyId);
            for(int i = 0; i < _spawn.SummonCount; ++i)
            {
                var spread = (double)_monster.SummonSpread;
                CreateEnemy(enemy, unit.X + RandomUtil.Range(-spread, spread), unit.Y + RandomUtil.Range(-spread, spread), enemy.Health * _waveHealthScale);
            }
        }
    }
}

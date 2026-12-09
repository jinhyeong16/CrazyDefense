using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.Utility;

namespace Game.Battle
{
    public partial class BattleManager
    {
        private double _performSeconds;
        private double _performSpeed;
        private double _performChance;
        private int _performCasts;
        private BattleUnit _performOwner;
        private double _huntSeconds;
        private double _huntAttack;

        private HeroAbilityData FindAbility(HeroData hero, AbilityEffectType type, int skillId = -1)
        {
            if (_effectAbilityDict.TryGetValue(hero.Id, out var list) == false)
            {
                list = new List<HeroAbilityData>(4);
                var level = HeroHelper.GetLevel(hero);
                var abilityList = GameRoot.Instance.HeroAbilityDataContainer.GetHeroList(hero.Id);
                for(int i = 0; i < abilityList.Count; ++i)
                {
                    if (abilityList[i].NeedLevel <= level && abilityList[i].EffectType != AbilityEffectType.None)
                    {
                        list.Add(abilityList[i]);
                    }
                }
                _effectAbilityDict.Add(hero.Id, list);
            }
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].EffectType == type && (skillId < 0 || list[i].EffectSkillId == skillId))
                {
                    return list[i];
                }
            }
            return null;
        }

        private static SkillData FindEffectSkill(BattleUnit unit, SkillEffectType type)
        {
            if (unit.SkillList == null)
            {
                return null;
            }
            for(int i = 0; i < unit.SkillList.Count; ++i)
            {
                if (unit.SkillList[i].SkillEffectType == type)
                {
                    return unit.SkillList[i];
                }
            }
            return null;
        }

        private double SkillAttack(BattleUnit unit, double rate)
        {
            return HeroHelper.GetBaseAttack(unit.Hero) * GetHeroMultiplier(unit.Hero) * (1d + _teamAttack + unit.BuffDamage + PassiveAttack(unit)) * (1d + CardBonus(unit)) * rate / 100d;
        }

        private void AnnounceCast(BattleUnit unit, SkillData skill)
        {
            RaiseFloatText(unit.X, unit.Y - unit.Radius * 2d, skill.Name, FloatTextType.Notice);
            SkillCast?.Invoke(unit);
            OnSkillCast(unit);
            OnAbilityCast(unit, skill);
        }

        private void OnAbilityCast(BattleUnit unit, SkillData skill)
        {
            if (skill.IsProc && skill.SkillEffectType == SkillEffectType.None)
            {
                GainEnergy(unit);
            }
            var cut = FindAbility(unit.Hero, AbilityEffectType.CastCooldownCut, skill.Id);
            if (cut == null)
            {
                return;
            }
            for(int i = 0; i < unit.SkillList.Count; ++i)
            {
                if (unit.SkillList[i] != skill)
                {
                    unit.SkillReadyAt[i] -= cut.EffectValue;
                }
            }
        }

        private void OnAttackEffects(BattleUnit unit, BattleUnit target)
        {
            var charge = FindEffectSkill(unit, SkillEffectType.EnergyCharge);
            if (charge != null)
            {
                var robot = 0;
                for(int i = 0; i < _allyList.Count; ++i)
                {
                    var ally = _allyList[i];
                    if (ally.IsDead == false && ally.CellIndex >= 0 && ally.Hero.RaceType == RaceType.Robot)
                    {
                        ++robot;
                    }
                }
                var max = Param(unit, charge, SkillParam.Count);
                unit.Gauge = Math.Min(max, unit.Gauge + Param(unit, charge, SkillParam.GaugeAttack) + robot * Param(unit, charge, SkillParam.GaugeRobot));
                if (unit.Gauge >= max)
                {
                    FireOrb(unit, target);
                }
            }
            var fairy = FindEffectSkill(unit, SkillEffectType.FairyCall);
            if (fairy != null && ++unit.FairyCount >= Param(unit, fairy, SkillParam.Count))
            {
                unit.FairyCount = 0;
                CallFairy(unit, fairy);
            }
        }

        private void OnWaveStartEffects(BattleUnit unit)
        {
            var charge = FindEffectSkill(unit, SkillEffectType.EnergyCharge);
            var ability = charge == null ? null : FindAbility(unit.Hero, AbilityEffectType.WaveStartGauge, charge.Id);
            if (ability != null)
            {
                unit.Gauge = Math.Min(Param(unit, charge, SkillParam.Count), Math.Max(unit.Gauge, ability.EffectValue));
            }
        }

        private void TriggerEffectSkill(BattleUnit unit, SkillData skill, int index, BattleUnit target)
        {
            switch (skill.SkillEffectType)
            {
                case SkillEffectType.Hatch:
                    if (_battleSeconds >= unit.SkillReadyAt[index] && RandomUtil.Chance(Chance(unit, skill) / 100d))
                    {
                        unit.SkillReadyAt[index] = _battleSeconds + skill.Cooldown;
                        AnnounceCast(unit, skill);
                        Hatch(unit, skill);
                    }
                    break;
                case SkillEffectType.GoldTouch:
                case SkillEffectType.Amplify:
                case SkillEffectType.Release:
                case SkillEffectType.Perform:
                    if (IsEffectBlocked(unit, skill) || TryUseUltimate(unit, skill, index) == false)
                    {
                        break;
                    }
                    AnnounceCast(unit, skill);
                    CastEffect(unit, skill, target);
                    break;
            }
        }

        private bool IsEffectBlocked(BattleUnit unit, SkillData skill)
        {
            switch (skill.SkillEffectType)
            {
                case SkillEffectType.Amplify:
                    return unit.AmpSeconds > 0d;
                case SkillEffectType.Release:
                    return unit.ReleaseOn || unit.Energy <= 0d;
                case SkillEffectType.Perform:
                    return _performSeconds > 0d;
            }
            return false;
        }

        private void CastEffect(BattleUnit unit, SkillData skill, BattleUnit target)
        {
            switch (skill.SkillEffectType)
            {
                case SkillEffectType.GoldTouch:
                    GoldTouch(unit, skill, target);
                    break;
                case SkillEffectType.Amplify:
                    unit.AmpSeconds = Param(unit, skill, SkillParam.Duration);
                    unit.AmpElapsed = 0d;
                    unit.AmpHold = 0d;
                    unit.AmpTargetUid = 0;
                    break;
                case SkillEffectType.Release:
                    unit.ReleaseOn = true;
                    break;
                case SkillEffectType.Perform:
                    _performOwner = unit;
                    _performSeconds = Param(unit, skill, SkillParam.Duration);
                    _performSpeed = Param(unit, skill, SkillParam.SpeedBonus) / 100d;
                    _performChance = Param(unit, skill, SkillParam.ChanceBonus);
                    _performCasts = 0;
                    break;
            }
        }

        private void GoldTouch(BattleUnit unit, SkillData skill, BattleUnit target)
        {
            var radius = _heroConfig.SkillSplashRadius * (1d + Param(unit, skill, SkillParam.AreaRadius));
            var coinRate = Param(unit, skill, SkillParam.CoinRate, 1d);
            var boss = FindAbility(unit.Hero, AbilityEffectType.MidasBoss, skill.Id);
            _workList.Clear();
            for(int i = 0; i < _enemyList.Count; ++i)
            {
                var enemy = _enemyList[i];
                if (enemy.IsDead == false && Distance(enemy.X, enemy.Y, target.X, target.Y) < radius)
                {
                    _workList.Add(enemy);
                }
            }
            for(int i = 0; i < _workList.Count; ++i)
            {
                var enemy = _workList[i];
                if (enemy.IsBoss == false)
                {
                    KillEnemy(enemy, coinRate);
                }
                else if (boss != null)
                {
                    Damage(enemy, enemy.MaxHealth * boss.EffectValue / 100d);
                }
            }
        }

        private void Hatch(BattleUnit owner, SkillData skill)
        {
            var baby = CreateAlly(owner.Hero);
            baby.SkillList = null;
            baby.SkillReadyAt = null;
            baby.IsTemp = true;
            baby.TempSeconds = Param(owner, skill, SkillParam.Duration);
            baby.TempRate = Param(owner, skill, SkillParam.Damage) / 100d;
            baby.X = owner.X;
            baby.Y = owner.Y;
            AddUnit(baby);
            UnitSpawned?.Invoke(baby);
            var buff = FindAbility(owner.Hero, AbilityEffectType.HatchBuff, skill.Id);
            if (buff == null)
            {
                return;
            }
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var ally = _allyList[i];
                if (ally.IsDead || ally.CellIndex < 0)
                {
                    continue;
                }
                ally.BuffDamage = Math.Max(ally.BuffDamage, buff.EffectValue / 100d);
                ally.BuffSeconds = Math.Max(ally.BuffSeconds, buff.EffectSub);
            }
        }

        private void UpdateTempAlly(BattleUnit unit, double dt)
        {
            unit.TempSeconds -= dt;
            if (unit.TempSeconds <= 0d)
            {
                unit.IsDead = true;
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

        private void CallFairy(BattleUnit unit, SkillData skill)
        {
            RaiseFloatText(unit.X, unit.Y - unit.Radius * 2d, skill.Name, FloatTextType.Notice);
            ApplyWaveBuff(RandomUtil.Index(3));
            var shield = FindAbility(unit.Hero, AbilityEffectType.FairyShield, skill.Id);
            if (shield == null)
            {
                return;
            }
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var ally = _allyList[i];
                if (ally.IsDead || ally.CellIndex < 0)
                {
                    continue;
                }
                ally.Shield = Math.Max(ally.Shield, Math.Round(ally.MaxHealth * shield.EffectValue / 100d));
                ally.ShieldSeconds = shield.EffectSub;
            }
        }

        private void ApplyWaveBuff(int kind)
        {
            switch (kind)
            {
                case 0:
                    _waveTeamAttack += 0.1d;
                    break;
                case 1:
                    _waveTeamSpeed += 0.1d;
                    break;
                default:
                    _waveCoinRate += 0.2d;
                    break;
            }
        }

        private void FireOrb(BattleUnit unit, BattleUnit target)
        {
            var orb = FindEffectSkill(unit, SkillEffectType.EnergyOrb);
            if (orb == null)
            {
                return;
            }
            unit.Gauge = 0d;
            RaiseFloatText(unit.X, unit.Y - unit.Radius * 2d, orb.Name, FloatTextType.Notice);
            SkillCast?.Invoke(unit);
            OnSkillCast(unit);
            var root = GameRoot.Instance;
            var speed = Math.Max(1d, root.ProjectileDataContainer.Get(root.RaceDataContainer.Get(unit.Hero.RaceType).ProjectileType).Speed);
            var interval = Math.Max(0.01d, Param(unit, orb, SkillParam.Interval, 0.1d));
            var distance = Distance(unit.X, unit.Y, target.X, target.Y);
            var tickCount = Math.Max(1, (int)Math.Ceiling(distance / speed / interval));
            SpawnProjectile(root.ProjectileDataContainer.Get(root.RaceDataContainer.Get(unit.Hero.RaceType).ProjectileType), null, unit.X, unit.Y, target, 0d, false, true, true);
            var pathDamage = SkillAttack(unit, Param(unit, orb, 2)) * tickCount;
            var blastDamage = SkillAttack(unit, Param(unit, orb, SkillParam.Damage));
            var width = _heroConfig.SkillSplashRadius * 0.5d;
            var blastRadius = _heroConfig.SkillSplashRadius * (1d + Param(unit, orb, SkillParam.AreaRadius));
            AreaEffectRaised?.Invoke(AreaEffectType.Blast, target.X, target.Y, blastRadius);
            _workList.Clear();
            for(int i = 0; i < _enemyList.Count; ++i)
            {
                var enemy = _enemyList[i];
                if (enemy.IsDead == false)
                {
                    _workList.Add(enemy);
                }
            }
            for(int i = 0; i < _workList.Count; ++i)
            {
                var enemy = _workList[i];
                if (DistanceToSegment(enemy.X, enemy.Y, unit.X, unit.Y, target.X, target.Y) < width)
                {
                    Damage(enemy, pathDamage);
                }
                if (enemy.IsDead == false && Distance(enemy.X, enemy.Y, target.X, target.Y) < blastRadius)
                {
                    SkillHit?.Invoke(enemy);
                    Damage(enemy, blastDamage);
                }
            }
        }

        private static double DistanceToSegment(double px, double py, double ax, double ay, double bx, double by)
        {
            var dx = bx - ax;
            var dy = by - ay;
            var length = dx * dx + dy * dy;
            var t = length <= 0d ? 0d : Math.Max(0d, Math.Min(1d, ((px - ax) * dx + (py - ay) * dy) / length));
            return Distance(px, py, ax + dx * t, ay + dy * t);
        }

        private bool TryStepStrike(BattleUnit unit, BattleUnit target)
        {
            if (unit.StepReady == false)
            {
                return false;
            }
            var skill = FindEffectSkill(unit, SkillEffectType.StepStrike);
            if (skill == null)
            {
                return false;
            }
            unit.StepReady = false;
            var cut = Param(unit, skill, SkillParam.Duration);
            for(int i = 0; i < unit.SkillList.Count; ++i)
            {
                if (unit.SkillList[i].IsUltimate)
                {
                    unit.SkillReadyAt[i] -= cut;
                }
            }
            CastSkill(unit, skill, target);
            return true;
        }

        private double SpeedExtra(BattleUnit unit)
        {
            var speed = _performSeconds > 0d ? _performSpeed : 0d;
            if (unit.SkillList != null)
            {
                for(int i = 0; i < unit.SkillList.Count; ++i)
                {
                    var skill = unit.SkillList[i];
                    if (skill.HasParam(SkillParam.RageRate))
                    {
                        speed += LostRate(unit) * Param(unit, skill, SkillParam.RageRate) / 100d;
                    }
                }
            }
            if (unit.FlameSeconds > 0d)
            {
                var flame = FindEffectSkill(unit, SkillEffectType.LastFlame);
                speed += flame == null ? 0d : Param(unit, flame, SkillParam.SpeedBonus) / 100d;
            }
            if (unit.ReleaseOn)
            {
                var release = FindEffectSkill(unit, SkillEffectType.Release);
                speed += release == null ? 0d : Param(unit, release, SkillParam.SpeedBonus) / 100d;
            }
            return speed;
        }

        private double AttackExtra(BattleUnit unit)
        {
            var bonus = 0d;
            if (unit.AmpSeconds > 0d)
            {
                var amp = FindEffectSkill(unit, SkillEffectType.Amplify);
                bonus += amp == null ? 0d : Param(unit, amp, SkillParam.AttackBonus) / 100d;
            }
            if (unit.ReleaseOn)
            {
                var release = FindEffectSkill(unit, SkillEffectType.Release);
                bonus += release == null ? 0d : unit.Energy * Param(unit, release, SkillParam.AttackBonus) / 100d;
            }
            if (unit.IsTemp)
            {
                bonus += unit.TempRate - 1d;
            }
            return bonus;
        }

        private double ApplyAttackEffects(BattleUnit unit, BattleUnit target, double damage)
        {
            if (unit.AmpSeconds <= 0d)
            {
                return damage;
            }
            var amp = FindEffectSkill(unit, SkillEffectType.Amplify);
            if (amp == null)
            {
                return damage;
            }
            var sameTarget = unit.AmpTargetUid == target.Uid && _battleSeconds - unit.AmpLastTime <= unit.AttackInterval * 3d;
            unit.AmpHold = sameTarget ? unit.AmpHold + (_battleSeconds - unit.AmpLastTime) : 0d;
            unit.AmpTargetUid = target.Uid;
            unit.AmpLastTime = _battleSeconds;
            var step = Math.Max(0.01d, Param(unit, amp, SkillParam.Interval, 0.5d));
            var stack = Math.Floor(Math.Min(unit.AmpHold, Param(unit, amp, SkillParam.AmpHoldMax)) / step);
            return damage * (1d + stack * Param(unit, amp, SkillParam.AmpHoldBonus) / 100d);
        }

        private bool TryReleaseAttack(BattleUnit unit, BattleUnit target, double damage)
        {
            if (unit.ReleaseOn == false)
            {
                return false;
            }
            var release = FindEffectSkill(unit, SkillEffectType.Release);
            if (release == null || unit.Energy <= 0d)
            {
                unit.ReleaseOn = false;
                return false;
            }
            var radius = _heroConfig.SkillSplashRadius * (1d + Param(unit, release, SkillParam.AreaRadius));
            var hit = damage * Param(unit, release, SkillParam.Damage) / 100d;
            AreaEffectRaised?.Invoke(AreaEffectType.Blast, target.X, target.Y, radius);
            if (RandomUtil.Chance((FindAbility(unit.Hero, AbilityEffectType.EnergySave, release.Id)?.EffectValue ?? 0d) / 100d) == false)
            {
                unit.Energy = Math.Max(0d, unit.Energy - 1d);
            }
            _workList.Clear();
            for(int i = 0; i < _enemyList.Count; ++i)
            {
                var enemy = _enemyList[i];
                if (enemy.IsDead == false && (enemy == target || Distance(enemy.X, enemy.Y, target.X, target.Y) < radius))
                {
                    _workList.Add(enemy);
                }
            }
            for(int i = 0; i < _workList.Count; ++i)
            {
                Damage(_workList[i], hit);
            }
            if (unit.Energy <= 0d)
            {
                unit.ReleaseOn = false;
            }
            return true;
        }

        private void GainEnergy(BattleUnit unit)
        {
            var release = FindEffectSkill(unit, SkillEffectType.Release);
            if (release != null)
            {
                unit.Energy = Math.Min(Param(unit, release, SkillParam.EnergyMax), unit.Energy + 1d);
            }
        }

        private double FlameExtra(BattleUnit unit, SkillData flame, BattleUnit enemy)
        {
            var extra = enemy.MaxHealth * Param(unit, flame, SkillParam.Percent) / 100d;
            var finish = FindAbility(unit.Hero, AbilityEffectType.FlameFinish, flame.Id);
            if (finish != null && enemy.Health / enemy.MaxHealth <= finish.EffectValue / 100d)
            {
                extra *= finish.EffectSub;
            }
            return extra;
        }

        private void ExtendAmp(BattleUnit unit)
        {
            if (unit.AmpSeconds <= 0d)
            {
                return;
            }
            var amp = FindEffectSkill(unit, SkillEffectType.Amplify);
            var ability = amp == null ? null : FindAbility(unit.Hero, AbilityEffectType.AmpExtend, amp.Id);
            if (ability == null)
            {
                return;
            }
            var room = ability.EffectSub - (unit.AmpElapsed + unit.AmpSeconds);
            unit.AmpSeconds += Math.Max(0d, Math.Min(ability.EffectValue, room));
        }

        private void UpdatePerform(double dt)
        {
            if (_performSeconds <= 0d)
            {
                return;
            }
            _performSeconds -= dt;
            if (_performSeconds <= 0d)
            {
                _performCasts = 0;
                _performOwner = null;
            }
        }

        private void CountEncore()
        {
            if (_performSeconds <= 0d || _performOwner == null)
            {
                return;
            }
            var perform = FindEffectSkill(_performOwner, SkillEffectType.Perform);
            var ability = perform == null ? null : FindAbility(_performOwner.Hero, AbilityEffectType.EncoreSpin, perform.Id);
            if (ability != null && ++_performCasts >= ability.EffectValue)
            {
                _performCasts = 0;
                IsFreeSpin = true;
                Touch();
            }
        }

        private void UpdateBurn(BattleUnit unit, double dt)
        {
            if (unit.BurnSeconds <= 0d)
            {
                return;
            }
            unit.BurnSeconds -= dt;
            unit.BurnTick -= dt;
            if (unit.BurnTick > 0d)
            {
                return;
            }
            unit.BurnTick += _monster.PoisonTickSeconds;
            Damage(unit, unit.BurnDamage * _monster.PoisonTickSeconds);
        }

        private void OnHealed(BattleUnit healer, BattleUnit unit)
        {
            var shield = FindAbility(healer.Hero, AbilityEffectType.HealShield);
            if (shield != null)
            {
                unit.Shield = Math.Max(unit.Shield, Math.Round(unit.MaxHealth * shield.EffectValue / 100d));
                unit.ShieldSeconds = shield.EffectSub;
            }
            if (FindAbility(healer.Hero, AbilityEffectType.HealCleanse) != null)
            {
                unit.PoisonSeconds = 0d;
            }
        }
    }
}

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
        private IReadOnlyList<AbilityMod> GetAbilityMods(HeroData hero)
        {
            if (_abilityModDict.TryGetValue(hero.Id, out var modList))
            {
                return modList;
            }
            modList = new List<AbilityMod>(4);
            var level = HeroHelper.GetLevel(hero);
            var abilityList = GameRoot.Instance.HeroAbilityDataContainer.GetHeroList(hero.Id);
            for(int i = 0; i < abilityList.Count; ++i)
            {
                if (abilityList[i].NeedLevel <= level)
                {
                    modList.AddRange(abilityList[i].ModList);
                }
            }
            _abilityModDict.Add(hero.Id, modList);
            return modList;
        }

        private double ApplyMods(HeroData hero, SkillData skill, int type, double value)
        {
            var modList = GetAbilityMods(hero);
            for(int i = 0; i < modList.Count; ++i)
            {
                var mod = modList[i];
                if (mod.Param == type && (skill == null || mod.SkillName.Length == 0 || mod.SkillName == skill.Name))
                {
                    value = value * (1d + mod.Rate) + mod.Add;
                }
            }
            return value;
        }

        private double Param(BattleUnit unit, SkillData skill, int type, double fallback = 0d)
        {
            return ApplyMods(unit.Hero, skill, type, skill.GetParam(type, fallback));
        }

        private double Chance(BattleUnit unit, SkillData skill)
        {
            return ApplyMods(unit.Hero, skill, SkillParam.Chance, skill.GetChance(_heroConfig.SkillDefaultChance)) + (_performSeconds > 0d ? _performChance : 0d);
        }

        private void UpdateTeamPassives()
        {
            _teamAttack = 0d;
            _teamSpeed = 0d;
            _teamMana = 0d;
            _enemyDefenseDown = 0d;
            _enemySlow = 0d;
            _teamHealth = 0d;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy || unit.IsDead || unit.CellIndex < 0 || unit.SkillList == null)
                {
                    continue;
                }
                for(int j = 0; j < unit.SkillList.Count; ++j)
                {
                    var skill = unit.SkillList[j];
                    if (skill.IsPassive == false)
                    {
                        continue;
                    }
                    switch (skill.SkillEffectType)
                    {
                        case SkillEffectType.TeamAttack:
                            _teamAttack += Param(unit, skill, SkillParam.AttackBonus) / 100d;
                            break;
                        case SkillEffectType.TeamSpeed:
                            _teamSpeed += Param(unit, skill, SkillParam.SpeedBonus) / 100d;
                            break;
                        case SkillEffectType.TeamMana:
                            _teamMana += Param(unit, skill, SkillParam.ManaRegen) / 100d;
                            break;
                        case SkillEffectType.EnemyDefenseDown:
                            _enemyDefenseDown += Param(unit, skill, SkillParam.Defense) / 100d;
                            break;
                        case SkillEffectType.EnemySlow:
                            _enemySlow = Math.Max(_enemySlow, Param(unit, skill, SkillParam.Slow) / 100d);
                            break;
                    }
                    if (skill.HasParam(SkillParam.MaxHealth))
                    {
                        _teamHealth += Param(unit, skill, SkillParam.MaxHealth) / 100d;
                    }
                }
            }
            _teamAttack += _waveTeamAttack;
            _teamSpeed += _waveTeamSpeed;
            _enemySlow = Math.Min(0.9d, _enemySlow);
            ApplyTeamHealth();
        }

        private void ApplyTeamHealth()
        {
            if (Math.Abs(_teamHealth - _appliedTeamHealth) < 0.0001d)
            {
                return;
            }
            var rate = (1d + _teamHealth) / (1d + _appliedTeamHealth);
            _appliedTeamHealth = _teamHealth;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                ScaleAllyHealth(_unitList[i], rate);
            }
            for(int i = 0; i < _benchArray.Length; ++i)
            {
                ScaleAllyHealth(_benchArray[i], rate);
            }
        }

        private static void ScaleAllyHealth(BattleUnit unit, double rate)
        {
            if (unit == null || unit.IsEnemy)
            {
                return;
            }
            unit.Health = Math.Round(unit.Health * rate);
            unit.MaxHealth = Math.Round(unit.MaxHealth * rate);
        }

        private void TriggerHealerSkills(BattleUnit healer)
        {
            for(int i = 0; i < healer.SkillList.Count; ++i)
            {
                var skill = healer.SkillList[i];
                if (skill.IsProc == false || (skill.HasParam(SkillParam.Heal) == false && skill.HasParam(SkillParam.Shield) == false)
                    || _battleSeconds < healer.SkillReadyAt[i] || RandomUtil.Chance(Chance(healer, skill) / 100d) == false)
                {
                    continue;
                }
                healer.SkillReadyAt[i] = _battleSeconds + skill.Cooldown;
                RaiseFloatText(healer.X, healer.Y - healer.Radius * 2d, skill.Name, FloatTextType.Notice);
                if (skill.HasParam(SkillParam.Heal))
                {
                    _songList.Add(new HealSong
                    {
                        Healer = healer,
                        Seconds = Param(healer, skill, SkillParam.Duration, 3d),
                        Interval = Param(healer, skill, SkillParam.Interval, 0.5d),
                        Count = (int)Param(healer, skill, SkillParam.Count, 1d),
                        Rate = Param(healer, skill, SkillParam.Heal) / 100d,
                    });
                    continue;
                }
                CastShield(healer, skill);
            }
        }

        private void CastShield(BattleUnit healer, SkillData skill)
        {
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var ally = _unitList[i];
                if (ally.IsEnemy || ally.IsDead || ally.CellIndex < 0)
                {
                    continue;
                }
                ally.Shield = Math.Max(ally.Shield, Math.Round(ally.MaxHealth * Param(healer, skill, SkillParam.Shield) / 100d));
                ally.ShieldSeconds = Param(healer, skill, SkillParam.Duration, 5d);
            }
        }

        private void UpdateSongs(double dt)
        {
            for(int i = _songList.Count - 1; i >= 0; --i)
            {
                var song = _songList[i];
                if (song.Healer.IsDead || song.Seconds <= 0d)
                {
                    _songList.RemoveAt(i);
                    continue;
                }
                song.Seconds -= dt;
                song.TickLeft -= dt;
                if (song.TickLeft <= 0d)
                {
                    song.TickLeft += song.Interval;
                    HealLowest(song.Healer, song.Count, song.Rate, false);
                }
            }
        }

        private void TriggerSkills(BattleUnit unit, BattleUnit target)
        {
            if (unit.SkillList == null || unit.SkillList.Count == 0 || target == null)
            {
                return;
            }

            unit.Mana += _heroConfig.ManaPerAttack * (1d + _teamMana);
            OnAttackEffects(unit, target);
            var isReleaseOwner = FindEffectSkill(unit, SkillEffectType.Release) != null;
            for(int i = 0; i < unit.SkillList.Count; ++i)
            {
                var skill = unit.SkillList[i];
                if (skill.SkillEffectType != SkillEffectType.None)
                {
                    TriggerEffectSkill(unit, skill, i, target);
                    continue;
                }
                if (CanCast(unit, skill) == false && (isReleaseOwner == false || skill.IsProc == false))
                {
                    continue;
                }

                if (skill.IsUltimate)
                {
                    if (TryUseUltimate(unit, skill, i))
                    {
                        CastSkill(unit, skill, target);
                    }
                    continue;
                }
                if (skill.IsProc == false || _battleSeconds < unit.SkillReadyAt[i])
                {
                    continue;
                }
                if (RandomUtil.Chance(Chance(unit, skill) / 100d))
                {
                    unit.SkillReadyAt[i] = _battleSeconds + skill.Cooldown;
                    CastSkill(unit, skill, target);
                }
            }
        }

        private bool TryUseUltimate(BattleUnit unit, SkillData skill, int index)
        {
            var isReady = unit.Hero.Mana > 0f ? unit.Mana >= unit.Hero.Mana * (1d + Param(unit, skill, SkillParam.ManaCost)) : skill.Cooldown > 0f && _battleSeconds >= unit.SkillReadyAt[index];
            if (isReady == false)
            {
                return false;
            }
            unit.Mana = unit.Hero.Mana > 0f ? 0d : unit.Mana;
            unit.SkillReadyAt[index] = _battleSeconds + skill.Cooldown;
            return true;
        }

        private bool CanCast(BattleUnit unit, SkillData skill)
        {
            return Param(unit, skill, SkillParam.Damage) > 0d || Param(unit, skill, SkillParam.Stun) > 0d || Param(unit, skill, SkillParam.Slow) > 0d
                || skill.IsBuff || skill.IsCoin || Param(unit, skill, SkillParam.ManaGain) > 0d;
        }

        private void CastSkill(BattleUnit unit, SkillData skill, BattleUnit target)
        {
            RaiseFloatText(unit.X, unit.Y - unit.Radius * 2d, skill.Name, FloatTextType.Notice);
            SkillCast?.Invoke(unit);
            OnSkillCast(unit);
            OnAbilityCast(unit, skill);
            if (skill.IsCoin)
            {
                AddCoin((int)Param(unit, skill, SkillParam.Count), unit.X, unit.Y - unit.Radius * 2d);
                return;
            }
            if (skill.IsBuff || Param(unit, skill, SkillParam.ManaGain) > 0d)
            {
                CastBuff(unit, skill);
            }
            if (Param(unit, skill, SkillParam.Damage) <= 0d && Param(unit, skill, SkillParam.Stun) <= 0d && Param(unit, skill, SkillParam.Slow) <= 0d)
            {
                return;
            }

            var hitCount = skill.HasParam(SkillParam.Interval) ? Math.Max(1, (int)Param(unit, skill, SkillParam.Count, 1d)) : 1;
            var damage = HeroHelper.GetBaseAttack(unit.Hero) * GetHeroMultiplier(unit.Hero) * (1d + _teamAttack + unit.BuffDamage + PassiveAttack(unit)) * (1d + CardBonus(unit)) * Param(unit, skill, SkillParam.Damage) / 100d * hitCount;
            var stun = Param(unit, skill, SkillParam.Stun);
            var slow = Param(unit, skill, SkillParam.Slow);
            var slowSeconds = Param(unit, skill, SkillParam.Duration, 2d);

            var radius = _heroConfig.SkillSplashRadius * (1d + Param(unit, skill, SkillParam.AreaRadius));
            var defenseDown = Param(unit, skill, SkillParam.Defense) / 100d;
            var flame = FindEffectSkill(unit, SkillEffectType.Flame);
            var burn = FindAbility(unit.Hero, AbilityEffectType.BombBurn, skill.Id);
            _workList.Clear();
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var enemy = _unitList[i];
                if (enemy.IsEnemy == false || enemy.IsDead)
                {
                    continue;
                }
                if (enemy == target
                    || (skill.IsAllEnemy && IsOnField(enemy))
                    || ((skill.IsArea || Param(unit, skill, SkillParam.ForceArea) > 0d) && Distance(enemy.X, enemy.Y, target.X, target.Y) < radius))
                {
                    _workList.Add(enemy);
                }
            }

            for(int i = 0; i < _workList.Count; ++i)
            {
                var enemy = _workList[i];
                SkillHit?.Invoke(enemy);
                if (stun > 0d)
                {
                    enemy.StunSeconds = Math.Max(enemy.StunSeconds, stun);
                }
                if (slow > 0d)
                {
                    enemy.SlowRate = Math.Min(0.9d, slow / 100d);
                    enemy.SlowSeconds = slowSeconds;
                }
                if (defenseDown > 0d)
                {
                    enemy.DefenseDownRate = defenseDown;
                    enemy.DefenseDownSeconds = slowSeconds;
                }
                if (damage > 0d)
                {
                    var hit = damage;
                    if (flame != null)
                    {
                        hit += FlameExtra(unit, flame, enemy);
                    }
                    Damage(enemy, hit);
                    if (burn != null && enemy.IsDead == false)
                    {
                        enemy.BurnSeconds = burn.EffectSub;
                        enemy.BurnDamage = damage * burn.EffectValue / 100d;
                    }
                }
            }
        }

        private void CastBuff(BattleUnit unit, SkillData skill)
        {
            var seconds = Param(unit, skill, SkillParam.Duration, 3d);
            var damageBonus = Param(unit, skill, SkillParam.AttackBonus) + (skill.HasParam(SkillParam.AttackBonus) ? 0d : Param(unit, skill, SkillParam.Percent));
            var speedBonus = Param(unit, skill, SkillParam.SpeedBonus);
            var mana = Param(unit, skill, SkillParam.ManaGain);
            var range = skill.IsAllAllies ? double.MaxValue : _heroConfig.SkillSplashRadius * 2d;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var ally = _unitList[i];
                if (ally.IsEnemy || ally.IsDead || ally.CellIndex < 0)
                {
                    continue;
                }
                var isTarget = ally == unit || (skill.IsAllyArea && Distance(ally.X, ally.Y, unit.X, unit.Y) < range);
                if (isTarget == false)
                {
                    continue;
                }
                ally.BuffDamage = Math.Max(ally.BuffDamage, damageBonus / 100d);
                ally.BuffSpeed = Math.Max(ally.BuffSpeed, speedBonus / 100d);
                ally.BuffSeconds = Math.Max(ally.BuffSeconds, seconds);
                if (mana > 0d && ally.Hero.Mana > 0f)
                {
                    ally.Mana = Math.Min(ally.Hero.Mana, ally.Mana + mana);
                }
            }
        }
    }
}

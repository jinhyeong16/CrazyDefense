using System;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.Utility;

namespace Game.Battle
{
    public partial class BattleManager
    {
        private double _waveTeamAttack;
        private double _waveTeamSpeed;
        private double _waveCoinRate;

        private double PassiveAttack(BattleUnit unit)
        {
            var bonus = unit.WaveAttack;
            if (unit.SkillList == null)
            {
                return bonus;
            }
            for(int i = 0; i < unit.SkillList.Count; ++i)
            {
                var skill = unit.SkillList[i];
                if (skill.HasParam(SkillParam.SameCellRate))
                {
                    bonus += CountSameCell(unit) * Param(unit, skill, SkillParam.SameCellRate) / 100d;
                }
                if (skill.HasParam(SkillParam.KillStep))
                {
                    var step = Math.Max(1d, Param(unit, skill, SkillParam.KillStep));
                    bonus += Math.Min(Param(unit, skill, SkillParam.KillMax), Math.Floor(unit.Kills / step)) * Param(unit, skill, SkillParam.KillBonus) / 100d;
                }
                if (skill.HasParam(SkillParam.RageRate))
                {
                    bonus += LostRate(unit) * Param(unit, skill, SkillParam.RageRate) / 100d;
                }
                if (skill.HasParam(SkillParam.StarChance))
                {
                    bonus += unit.Stars * Param(unit, skill, SkillParam.StarBonus) / 100d;
                }
            }
            return bonus;
        }

        private double CardBonus(BattleUnit unit)
        {
            var bonus = 0d;
            if (unit.SkillList == null)
            {
                return bonus;
            }
            for(int i = 0; i < unit.SkillList.Count; ++i)
            {
                var skill = unit.SkillList[i];
                if (skill.HasParam(SkillParam.CardBonus))
                {
                    bonus += unit.CardScore * Param(unit, skill, SkillParam.CardBonus) / 100d;
                }
            }
            return bonus;
        }

        private int CountSameCell(BattleUnit unit)
        {
            var count = 0;
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var other = _allyList[i];
                if (other != unit && other.IsDead == false && other.CellIndex == unit.CellIndex && other.Hero.Id == unit.Hero.Id)
                {
                    ++count;
                }
            }
            return count;
        }

        private double CritMultiplier(BattleUnit unit)
        {
            if (unit.SkillList == null)
            {
                return 1d;
            }
            var chance = 0d;
            var extra = 0d;
            for(int i = 0; i < unit.SkillList.Count; ++i)
            {
                var skill = unit.SkillList[i];
                if (skill.HasParam(SkillParam.Crit))
                {
                    chance += Param(unit, skill, SkillParam.Crit);
                    extra += Param(unit, skill, SkillParam.CritDamage);
                }
            }
            return chance > 0d && RandomUtil.Chance(chance / 100d) ? _heroConfig.CritDamageRate + extra / 100d : 1d;
        }

        private void OnEnemyKilled()
        {
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var unit = _allyList[i];
                if (unit.IsDead || unit.SkillList == null)
                {
                    continue;
                }
                ++unit.Kills;
                ExtendAmp(unit);
                for(int j = 0; j < unit.SkillList.Count; ++j)
                {
                    if (unit.SkillList[j].HasParam(SkillParam.KillAttack) && unit.SkillList[j].Kind == SkillKindType.Passive)
                    {
                        unit.FlatAttack += Param(unit, unit.SkillList[j], SkillParam.KillAttack) * HeroHelper.GetBaseAttack(unit.Hero) / 1000d;
                    }
                }
            }
        }

        private void OnHeroSummoned(BattleUnit summoned)
        {
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var unit = _allyList[i];
                if (unit.IsDead || unit.SkillList == null)
                {
                    continue;
                }
                for(int j = 0; j < unit.SkillList.Count; ++j)
                {
                    var skill = unit.SkillList[j];
                    if (skill.HasParam(SkillParam.StarChance) && RandomUtil.Chance(Param(unit, skill, SkillParam.StarChance) / 100d))
                    {
                        unit.Stars = Math.Min(Param(unit, skill, SkillParam.StarMax), unit.Stars + 1d);
                    }
                }
            }
            if (summoned.SkillList == null)
            {
                return;
            }
            for(int j = 0; j < summoned.SkillList.Count; ++j)
            {
                if (summoned.SkillList[j].IsSummonCoin)
                {
                    AddCoin((int)Param(summoned, summoned.SkillList[j], SkillParam.Count), summoned.X, summoned.Y - summoned.Radius * 2d);
                }
            }
        }

        private void OnSkillCast(BattleUnit unit)
        {
            CountEncore();
            if (unit.SkillList == null)
            {
                return;
            }
            for(int i = 0; i < unit.SkillList.Count; ++i)
            {
                var skill = unit.SkillList[i];
                if (skill.HasParam(SkillParam.CardBonus))
                {
                    unit.CardScore = Math.Min(Param(unit, skill, SkillParam.CardMax), unit.CardScore + 1d);
                }
            }
        }

        private void RollWavePassives()
        {
            _waveTeamAttack = 0d;
            _waveTeamSpeed = 0d;
            _waveCoinRate = 0d;
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var unit = _allyList[i];
                if (unit.IsDead || unit.SkillList == null || unit.CellIndex < 0)
                {
                    continue;
                }
                unit.Kills = 0;
                unit.FlameUsed = false;
                unit.WaveAttack = 0d;
                unit.WaveSpeed = 0d;
                unit.IsResting = false;
                OnWaveStartEffects(unit);
                for(int j = 0; j < unit.SkillList.Count; ++j)
                {
                    var skill = unit.SkillList[j];
                    if (skill.HasParam(SkillParam.WaveChance))
                    {
                        RollWaveChance(unit, skill);
                    }
                    if (skill.HasParam(SkillParam.BatChance))
                    {
                        RollBat(unit, skill);
                    }
                    if (skill.HasParam(SkillParam.Treasure))
                    {
                        RollTreasure(unit, skill);
                    }
                }
            }
            UpdateTeamPassives();
        }

        private void RollWaveChance(BattleUnit unit, SkillData skill)
        {
            RaiseFloatText(unit.X, unit.Y - unit.Radius * 2d, skill.Name, FloatTextType.Notice);
            if (RandomUtil.Chance(Param(unit, skill, SkillParam.WaveChance) / 100d))
            {
                unit.WaveAttack += Param(unit, skill, SkillParam.WaveAttack) / 100d;
                unit.WaveSpeed += Param(unit, skill, SkillParam.WaveSpeed) / 100d;
                return;
            }
            var blast = Param(unit, skill, SkillParam.FailBlast);
            if (blast <= 0d)
            {
                return;
            }
            var damage = HeroHelper.GetBaseAttack(unit.Hero) * GetHeroMultiplier(unit.Hero) * blast / 100d;
            for(int i = 0; i < _enemyList.Count; ++i)
            {
                var enemy = _enemyList[i];
                if (enemy.IsDead == false && Distance(enemy.X, enemy.Y, unit.X, unit.Y) < _heroConfig.SkillSplashRadius)
                {
                    Damage(enemy, damage);
                }
            }
            unit.IsResting = true;
        }

        private void RollBat(BattleUnit unit, SkillData skill)
        {
            RaiseFloatText(unit.X, unit.Y - unit.Radius * 2d, skill.Name, FloatTextType.Notice);
            if (RandomUtil.Chance(Param(unit, skill, SkillParam.BatChance) / 100d))
            {
                unit.BatLevel = Math.Min(Param(unit, skill, SkillParam.BatMax), unit.BatLevel + 1d);
                unit.BuffDamage = Math.Max(unit.BuffDamage, 0.3d);
                unit.BuffSeconds = Math.Max(unit.BuffSeconds, Param(unit, skill, SkillParam.BatSeconds));
                var batMax = FindAbility(unit.Hero, AbilityEffectType.BatMaxSpeed, skill.Id);
                if (batMax != null && unit.BatLevel >= Param(unit, skill, SkillParam.BatMax))
                {
                    unit.WaveSpeed += batMax.EffectValue / 100d;
                }
            }
            else
            {
                unit.BatLevel = Math.Max(0d, unit.BatLevel - Math.Max(0d, Param(unit, skill, SkillParam.BatDrop)));
            }
            unit.WaveAttack += unit.BatLevel * Param(unit, skill, SkillParam.BatStep) / 100d;
        }

        private void RollTreasure(BattleUnit unit, SkillData skill)
        {
            RaiseFloatText(unit.X, unit.Y - unit.Radius * 2d, skill.Name, FloatTextType.Notice);
            var count = Math.Min(3, (int)Param(unit, skill, SkillParam.Treasure));
            var first = RandomUtil.Index(3);
            for(int k = 0; k < count; ++k)
            {
                ApplyWaveBuff((first + k) % 3);
            }
        }
    }
}

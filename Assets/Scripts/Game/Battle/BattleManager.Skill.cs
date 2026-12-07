using System;
using Game.DataLoader;
using Game.UI;
using Game.Utility;

namespace Game.Battle
{
    public partial class BattleManager
    {
        // 전장에 선 신화 영웅의 패시브를 모아 팀 전체 보너스로 쌓는다
        private void UpdateTeamPassives()
        {
            _teamAttack = 0d;
            _teamSpeed = 0d;
            _teamMana = 0d;
            _enemyDefenseDown = 0d;
            _enemySlow = 0d;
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
                    var description = skill.Description;
                    if (description.Contains("모든 아군") && description.Contains("공격력"))
                    {
                        _teamAttack += skill.GetParam(SkillParam.AttackBonus) / 100d;
                    }
                    if (description.Contains("모든 아군") && description.Contains("공격속도"))
                    {
                        _teamSpeed += skill.GetParam(SkillParam.SpeedBonus) / 100d;
                    }
                    if (description.Contains("모든 아군") && description.Contains("마나 회복 속도"))
                    {
                        _teamMana += skill.GetParam(SkillParam.ManaRegen) / 100d;
                    }
                    if (description.Contains("모든 적") && description.Contains("방어력"))
                    {
                        _enemyDefenseDown += skill.GetParam(SkillParam.Defense) / 100d;
                    }
                    if (description.Contains("모든 적") && description.Contains("이동속도"))
                    {
                        _enemySlow = Math.Max(_enemySlow, skill.GetParam(SkillParam.Slow) / 100d);
                    }
                }
            }
            _enemySlow = Math.Min(0.9d, _enemySlow);
        }

        // 영웅의 개인 스킬. 공격할 때마다 발동 스킬은 확률로, 궁수가 아닌 마나가 찬 궁극기는 바로 나간다.
        private void TriggerSkills(BattleUnit unit, BattleUnit target)
        {
            if (unit.SkillList == null || unit.SkillList.Count == 0 || target == null)
            {
                return;
            }

            unit.Mana += _heroConfig.ManaPerAttack * (1d + _teamMana);
            for(int i = 0; i < unit.SkillList.Count; ++i)
            {
                var skill = unit.SkillList[i];
                if (CanCast(skill) == false)
                {
                    continue;
                }

                if (skill.IsUltimate)
                {
                    // 마나가 있는 신화는 마나가 차면, 마나가 없는 궁극기는 쿨타임이 차면 쓴다
                    var isReady = unit.Hero.Mana > 0f ? unit.Mana >= unit.Hero.Mana : skill.Cooldown > 0f && _battleSeconds >= unit.SkillReadyAt[i];
                    if (isReady)
                    {
                        unit.Mana = unit.Hero.Mana > 0f ? 0d : unit.Mana;
                        unit.SkillReadyAt[i] = _battleSeconds + skill.Cooldown;
                        CastSkill(unit, skill, target);
                    }
                    continue;
                }
                if (skill.IsProc == false || _battleSeconds < unit.SkillReadyAt[i])
                {
                    continue;
                }
                if (RandomUtil.Chance(skill.GetChance(_heroConfig.SkillDefaultChance) / 100d))
                {
                    unit.SkillReadyAt[i] = _battleSeconds + skill.Cooldown;
                    CastSkill(unit, skill, target);
                }
            }
        }

        private static bool CanCast(SkillData skill)
        {
            return skill.GetParam(SkillParam.Damage) > 0d || skill.GetParam(SkillParam.Stun) > 0d || skill.GetParam(SkillParam.Slow) > 0d
                || skill.IsBuff || skill.GetParam(SkillParam.ManaGain) > 0d;
        }

        private void CastSkill(BattleUnit unit, SkillData skill, BattleUnit target)
        {
            RaiseFloatText(unit.X, unit.Y - unit.Radius * 2d, skill.Name, FloatTextType.Notice);
            if (skill.IsBuff || skill.GetParam(SkillParam.ManaGain) > 0d)
            {
                CastBuff(unit, skill);
            }
            if (skill.GetParam(SkillParam.Damage) <= 0d && skill.GetParam(SkillParam.Stun) <= 0d && skill.GetParam(SkillParam.Slow) <= 0d)
            {
                return;
            }

            var hitCount = skill.HasParam(SkillParam.Interval) ? Math.Max(1, (int)skill.GetParam(SkillParam.Count, 1d)) : 1;
            var damage = HeroHelper.GetBaseAttack(unit.Hero) * GetHeroMultiplier(unit.Hero) * (1d + _teamAttack + unit.BuffDamage) * skill.GetParam(SkillParam.Damage) / 100d * hitCount;
            var stun = skill.GetParam(SkillParam.Stun);
            var slow = skill.GetParam(SkillParam.Slow);
            var slowSeconds = skill.GetParam(SkillParam.Duration, 2d);

            _workList.Clear();
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var enemy = _unitList[i];
                if (enemy.IsEnemy == false || enemy.IsDead)
                {
                    continue;
                }
                if (enemy == target
                    || (skill.IsAllEnemy && enemy.X < _config.FieldWidth - _config.EnemyVisibleMargin)
                    || (skill.IsArea && Distance(enemy.X, enemy.Y, target.X, target.Y) < _heroConfig.SkillSplashRadius))
                {
                    _workList.Add(enemy);
                }
            }

            for(int i = 0; i < _workList.Count; ++i)
            {
                var enemy = _workList[i];
                if (stun > 0d)
                {
                    enemy.StunSeconds = Math.Max(enemy.StunSeconds, stun);
                }
                if (slow > 0d)
                {
                    enemy.SlowRate = Math.Min(0.9d, slow / 100d);
                    enemy.SlowSeconds = slowSeconds;
                }
                if (damage > 0d)
                {
                    Damage(enemy, damage);
                }
            }
        }

        // 아군(또는 자신)에게 거는 피해, 공격속도 증가와 마나 회복
        private void CastBuff(BattleUnit unit, SkillData skill)
        {
            var seconds = skill.GetParam(SkillParam.Duration, 3d);
            var damageBonus = skill.GetParam(SkillParam.AttackBonus) + (skill.HasParam(SkillParam.AttackBonus) ? 0d : skill.GetParam(SkillParam.Percent));
            var speedBonus = skill.GetParam(SkillParam.SpeedBonus);
            var mana = skill.GetParam(SkillParam.ManaGain);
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

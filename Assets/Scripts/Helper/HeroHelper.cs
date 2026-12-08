using System;
using UnityEngine;
using Game.Core;
using Game.DataLoader;

namespace Game.UI
{
    public static class HeroHelper
    {
        public static int GetLevel(HeroData hero)
        {
            return GameManager.Instance.SaveMgr.GetHeroLevel(hero.Id);
        }

        // 레벨까지 풀린 능력 가운데 공격력/공격속도 증가를 모두 더한다
        public static double GetLevelRate(HeroData hero, bool isSpeed)
        {
            var list = GameRoot.Instance.HeroAbilityDataContainer.GetHeroList(hero.Id);
            var level = GetLevel(hero);
            var rate = 0d;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].NeedLevel <= level)
                {
                    rate += isSpeed ? list[i].SpeedRate : list[i].AttackRate;
                }
            }
            return rate;
        }

        // 원본 표대로 레벨마다 UpAttack 을 더하고, 풀린 공격력 증가 능력을 곱한다
        public static double GetLevelAttack(HeroData hero)
        {
            return (hero.Attack + hero.UpAttack * (GetLevel(hero) - 1)) * (1d + GetLevelRate(hero, false));
        }

        public static double GetBaseAttack(HeroData hero)
        {
            var config = GameRoot.Instance.HeroConfigDataContainer.Data;
            // 등급 차이만 지수로 누르고, 레벨로 오른 몫은 누르지 않고 그대로 곱한다
            var attack = config.AttackScale * Math.Pow(hero.Attack / config.AttackBase, config.AttackExponent) * (GetLevelAttack(hero) / hero.Attack);
            return Math.Round(attack, 1);
        }

        public static double GetBaseHealth(HeroData hero)
        {
            var config = GameRoot.Instance.HeroConfigDataContainer.Data;
            var multiplier = hero.AttackType == AttackType.Melee ? config.MeleeHealthMultiplier : config.RangedHealthMultiplier;
            return Math.Round(GetBaseAttack(hero) * multiplier);
        }

        public static double GetAttackInterval(HeroData hero)
        {
            var config = GameRoot.Instance.HeroConfigDataContainer.Data;
            return Math.Max(config.MinimumCooldown, Math.Round(1d / (hero.AttackSpeed * (1d + GetLevelRate(hero, true))), 2));
        }

        public static double GetRadius(HeroData hero)
        {
            var config = GameRoot.Instance.HeroConfigDataContainer.Data;
            return hero.GradeType == GradeType.Mythic ? config.MythicRadius : config.Radius;
        }

        public static AttackStyleData GetAttackStyle(HeroData hero)
        {
            return GameRoot.Instance.AttackStyleDataContainer.Get(hero.AttackStyleType);
        }

        public static GradeData GetGrade(HeroData hero)
        {
            return GameRoot.Instance.GradeDataContainer.Get(hero.GradeType);
        }

        public static Color GetGradeColor(HeroData hero)
        {
            return ParseColor(GetGrade(hero).Color);
        }

        public static string GetAttackTypeName(HeroData hero)
        {
            return Localization.GetString(hero.AttackType switch
            {
                AttackType.Melee => LocalKey.Hero_Melee,
                AttackType.Healer => LocalKey.Hero_Healer,
                _ => LocalKey.Hero_Ranged
            });
        }

        public static Color ParseColor(string html)
        {
            ColorUtility.TryParseHtmlString(html, out var color);
            return color;
        }
    }
}

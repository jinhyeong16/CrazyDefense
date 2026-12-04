using System;
using UnityEngine;
using Game.Core;
using Game.DataLoader;

namespace Game.UI
{
    public static class HeroHelper
    {
        public static double GetBaseAttack(HeroData hero)
        {
            var config = GameRoot.Instance.HeroConfigDataContainer.Data;
            var attack = config.AttackScale * Math.Pow(hero.Attack / (double)config.AttackBase, config.AttackExponent);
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
            return Math.Max(config.MinimumCooldown, Math.Round(1d / hero.AttackSpeed, 2));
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

using UnityEngine;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public static class EffectHelper
    {
        public const string WorldHit = "World/Effect/fx_hit";
        public const string WorldSlash = "World/Effect/fx_slash";
        public const string WorldHitArrow = "World/Effect/fx_hit_arrow";
        public const string WorldHitMagic = "World/Effect/fx_hit_magic";
        public const string WorldHitDark = "World/Effect/fx_hit_dark";
        public const string WorldHealGround = "World/Effect/fx_heal_ground";
        public const string WorldPoof = "World/Effect/fx_poof";
        public const string WorldExplosion = "World/Effect/fx_explosion";
        public const string WorldMerge = "World/Effect/fx_merge";
        public const string WorldCoreGlow = "World/Effect/fx_core_glow";
        public const string WorldCoreBreak = "World/Effect/fx_core_break";
        public const string WorldCoreBreakEnd = "World/Effect/fx_core_break_end";
        public const string UIWin = "UI/Effect/fx_win";
        public const string UISlotWin = "UI/Effect/fx_slot_win";
        public const string UISummon = "UI/Effect/fx_summon";
        public const string UITrail = "UI/Effect/fx_trail";
        public const string UIConfetti = "UI/Effect/fx_confetti";

        public static string GetHitPath(AttackStyleData style, ProjectileData projectile)
        {
            if (style != null)
            {
                return style.HitEffectPath;
            }
            if (projectile == null)
            {
                return WorldSlash;
            }
            switch (projectile.ProjectileType)
            {
                case ProjectileType.Arrow: return WorldHitArrow;
                case ProjectileType.Bullet: return WorldHit;
                case ProjectileType.Rocket: return WorldExplosion;
                case ProjectileType.Sphere: return WorldHitMagic;
                case ProjectileType.Dark: return WorldHitDark;
                default: return null;
            }
        }

        public static int WorldActiveCount;

        public static void PlayWorld(string path, Transform parent, Vector3 localPosition, float size, Transform follow = null, bool isScaled = false)
        {
            if (WorldActiveCount >= GameRoot.Instance.GameConfigDataContainer.Data.BattleWorldEffectLimit)
            {
                return;
            }
            ++WorldActiveCount;
            var effect = PrefabLoader.Get<FlipbookEffect>(path);
            effect.IsCounted = true;
            effect.CachedTransform.SetParent(parent, false);
            effect.CachedTransform.localPosition = localPosition;
            effect.gameObject.SetActive(true);
            effect.Play(size, isScaled);
            effect.Follow(follow);
        }

        public static FlipbookEffect PlayUI(string path, Transform parent, Vector3 worldPosition, float size)
        {
            var effect = PrefabLoader.Get<FlipbookEffect>(path);
            effect.CachedTransform.SetParent(parent, false);
            effect.CachedTransform.position = new Vector3(worldPosition.x, worldPosition.y, parent.position.z);
            effect.gameObject.SetActive(true);
            effect.Play(size);
            return effect;
        }
    }
}

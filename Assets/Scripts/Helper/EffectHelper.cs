using UnityEngine;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public static class EffectHelper
    {
        public const string WorldHitSword = "World/Effect/fx_hit_sword";
        public const string WorldHitArrow = "World/Effect/fx_hit_arrow";
        public const string WorldHitMagic = "World/Effect/fx_hit_magic";
        public const string WorldHeal = "World/Effect/fx_heal";
        public const string WorldTelegraph = "World/Effect/fx_telegraph";
        public const string WorldPoof = "World/Effect/fx_poof";
        public const string WorldExplosion = "World/Effect/fx_explosion";
        public const string WorldMerge = "World/Effect/fx_merge";
        public const string WorldSkillBurst = "World/Effect/fx_skill_burst";
        public const string WorldSkillAura = "World/Effect/fx_skill_aura";
        public const string WorldCoreGlow = "World/Effect/fx_core_glow";
        public const string WorldCoreBreak = "World/Effect/fx_core_break";
        public const string WorldCoreBreakEnd = "World/Effect/fx_core_break_end";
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
                return WorldHitSword;
            }
            switch (projectile.ProjectileType)
            {
                case ProjectileType.Arrow:
                case ProjectileType.Bullet: return WorldHitArrow;
                case ProjectileType.Rocket: return WorldExplosion;
                case ProjectileType.Sphere:
                case ProjectileType.Dark: return WorldHitMagic;
                default: return null;
            }
        }

        public static int WorldActiveCount;

        public static void PlayWorld(string path, Transform parent, Vector3 localPosition, float size, Transform follow = null, bool isScaled = false, Vector3 followOffset = default)
        {
            if (WorldActiveCount >= GameRoot.Instance.GameConfigDataContainer.Data.BattleWorldEffectLimit)
            {
                return;
            }
            ++WorldActiveCount;
            var effect = PrefabLoader.Get<ParticleFx>(path);
            effect.IsCounted = true;
            effect.CachedTransform.SetParent(parent, false);
            effect.CachedTransform.localPosition = localPosition;
            effect.gameObject.SetActive(true);
            effect.Play(size, isScaled);
            effect.Follow(follow, followOffset);
        }

        public static ParticleFx PlayUIAttached(string path, Transform parent, float size)
        {
            var effect = PrefabLoader.Get<ParticleFx>(path);
            effect.CachedTransform.SetParent(parent, false);
            effect.CachedTransform.localPosition = Vector3.zero;
            effect.SetCanvasSorting(parent);
            effect.gameObject.SetActive(true);
            effect.Play(size, false);
            return effect;
        }

        public static ParticleFx PlayUI(string path, Transform parent, Vector3 worldPosition, float size)
        {
            var effect = PrefabLoader.Get<ParticleFx>(path);
            effect.CachedTransform.SetParent(parent, false);
            effect.CachedTransform.position = new Vector3(worldPosition.x, worldPosition.y, parent.position.z);
            effect.SetCanvasSorting(parent);
            effect.gameObject.SetActive(true);
            effect.Play(size, false);
            return effect;
        }
    }
}

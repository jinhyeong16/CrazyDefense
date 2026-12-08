using UnityEngine;
using Game.Battle;
using Game.Core;
using Game.DataLoader;

namespace Game.UI
{
    public static class BattleHelper
    {
        public static BattleManager Manager => GameManager.Instance.BattleMgr;

        public static Sprite GetSprite(string iconPath)
        {
            return SpriteLoader.Instance.Get(iconPath);
        }

        public static Sprite GetHeroSprite(HeroData hero)
        {
            var loader = SpriteLoader.Instance;
            if (loader.TryGet(hero.IconPath, out var sprite))
            {
                return sprite;
            }
            return loader.Get(System.IO.Path.GetFileName(hero.IconPath) + "_idle_0");
        }

        public static Sprite GetGreatHeroSprite()
        {
            return SpriteLoader.Instance.Get(GameRoot.Instance.GreatHero.IconPath);
        }
    }
}

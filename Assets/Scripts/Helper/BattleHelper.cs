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
            return SpriteLoader.Instance.Get(hero.IconPath);
        }

        public static Sprite GetGreatHeroSprite()
        {
            return SpriteLoader.Instance.Get(GameRoot.Instance.GreatHeroConfigDataContainer.Data.IconPath);
        }
    }
}

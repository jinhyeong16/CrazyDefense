using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.Battle
{
    public partial class BattleManager
    {
        private const int ShopPickAttempt = 50;

        private HeroData[] _shopArray;

        public IReadOnlyList<HeroData> ShopCardList => _shopArray;

        public int GetShopPrice(HeroData hero)
        {
            return GameRoot.Instance.GradeDataContainer.Get(hero.GradeType).ShopPrice;
        }

        public bool CanShop => IsFighting && Step == BattleStepType.Place && IsIntro == false && IsReturning == false && IsPreview == false;

        public ShopBuyResult CanBuyShop(int index)
        {
            if (CanShop == false)
            {
                return ShopBuyResult.Locked;
            }
            var hero = _shopArray[index];
            if (hero == null)
            {
                return ShopBuyResult.Empty;
            }
            if (IsHeroFull)
            {
                return ShopBuyResult.Full;
            }
            return Coin < GetShopPrice(hero) ? ShopBuyResult.NoGold : ShopBuyResult.Ok;
        }

        public ShopBuyResult BuyShop(int index)
        {
            var result = CanBuyShop(index);
            if (result != ShopBuyResult.Ok)
            {
                return result;
            }
            var hero = _shopArray[index];
            Coin -= GetShopPrice(hero);
            _shopArray[index] = null;
            var unit = GainHero(hero);
            if (unit != null)
            {
                OnHeroSummoned(unit);
            }
            Touch();
            return result;
        }

        private void RefreshShop()
        {
            var count = _config.ShopCardCount;
            if (_shopArray == null || _shopArray.Length != count)
            {
                _shopArray = new HeroData[count];
            }
            for(int i = 0; i < count; ++i)
            {
                _shopArray[i] = null;
                for(int attempt = 0; attempt < ShopPickAttempt; ++attempt)
                {
                    var hero = i < _config.ShopHealerCount ? RollHealer() : RollHero();
                    if (System.Array.IndexOf(_shopArray, hero) < 0)
                    {
                        _shopArray[i] = hero;
                        break;
                    }
                }
            }
        }
    }
}

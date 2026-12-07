namespace Game.DataLoader
{
    public class BattleConfigDataContainer : BattleConfigDataSingleContainer
    {
        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }
            if (DataManager.Instance.GetContainer<GreatHeroDataContainer>().ContainsKey(_data.GreatHeroId) == false)
            {
                errorMessage = $"GreatHeroId {_data.GreatHeroId} 가 GreatHeroData 에 없다";
                return false;
            }
            return true;
        }
    }
}

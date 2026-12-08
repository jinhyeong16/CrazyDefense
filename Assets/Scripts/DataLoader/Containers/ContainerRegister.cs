namespace Game.DataLoader
{
    public static class ContainerRegister
    {
        public static void Register(DataManager manager)
        {
            manager.Register(new AttackStyleDataContainer());
            manager.Register(new BattleConfigDataContainer());
            manager.Register(new EnemyDataContainer());
            manager.Register(new GameConfigDataContainer());
            manager.Register(new GradeDataContainer());
            manager.Register(new GreatHeroDataContainer());
            manager.Register(new HeroConfigDataContainer());
            manager.Register(new HeroDataContainer());
            manager.Register(new ProjectileDataContainer());
            manager.Register(new RaceDataContainer());
            manager.Register(new RewardRouletteDataContainer());
            manager.Register(new RouletteConfigDataContainer());
            manager.Register(new RouletteLineDataContainer());
            manager.Register(new SkillDataContainer());
            manager.Register(new HeroAbilityDataContainer());
            manager.Register(new HeroLevelDataContainer());
            manager.Register(new StageDataContainer());
            manager.Register(new UpgradeDataContainer());
            manager.Register(new SpawnConfigDataContainer());
            manager.Register(new SpawnKindDataContainer());
            manager.Register(new ChapterStageDataContainer());
            manager.Register(new MonsterConfigDataContainer());
        }
    }
}

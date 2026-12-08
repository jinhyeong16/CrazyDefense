using Game.DataLoader;

namespace Game.Core
{
    public sealed class GameRoot
    {
        private static GameRoot _instance;

        public AttackStyleDataContainer AttackStyleDataContainer => GetContainer<AttackStyleDataContainer>();
        public BattleConfigDataContainer BattleConfigDataContainer => GetContainer<BattleConfigDataContainer>();
        public EnemyDataContainer EnemyDataContainer => GetContainer<EnemyDataContainer>();
        public GameConfigDataContainer GameConfigDataContainer => GetContainer<GameConfigDataContainer>();
        public GradeDataContainer GradeDataContainer => GetContainer<GradeDataContainer>();
        public GreatHeroDataContainer GreatHeroDataContainer => GetContainer<GreatHeroDataContainer>();
        public GreatHeroData GreatHero
        {
            get
            {
                var savedId = GameManager.Instance.SaveMgr.GreatHeroId;
                return GreatHeroDataContainer.Get(GreatHeroDataContainer.ContainsKey(savedId) ? savedId : BattleConfigDataContainer.Data.GreatHeroId);
            }
        }
        public HeroConfigDataContainer HeroConfigDataContainer => GetContainer<HeroConfigDataContainer>();
        public HeroDataContainer HeroDataContainer => GetContainer<HeroDataContainer>();
        public ProjectileDataContainer ProjectileDataContainer => GetContainer<ProjectileDataContainer>();
        public RaceDataContainer RaceDataContainer => GetContainer<RaceDataContainer>();
        public RewardRouletteDataContainer RewardRouletteDataContainer => GetContainer<RewardRouletteDataContainer>();
        public RouletteConfigDataContainer RouletteConfigDataContainer => GetContainer<RouletteConfigDataContainer>();
        public RouletteLineDataContainer RouletteLineDataContainer => GetContainer<RouletteLineDataContainer>();
        public SkillDataContainer SkillDataContainer => GetContainer<SkillDataContainer>();
        public HeroAbilityDataContainer HeroAbilityDataContainer => GetContainer<HeroAbilityDataContainer>();
        public HeroLevelDataContainer HeroLevelDataContainer => GetContainer<HeroLevelDataContainer>();
        public StageDataContainer StageDataContainer => GetContainer<StageDataContainer>();
        public UpgradeDataContainer UpgradeDataContainer => GetContainer<UpgradeDataContainer>();
        public SpawnConfigDataContainer SpawnConfigDataContainer => GetContainer<SpawnConfigDataContainer>();
        public SpawnKindDataContainer SpawnKindDataContainer => GetContainer<SpawnKindDataContainer>();
        public ChapterStageDataContainer ChapterStageDataContainer => GetContainer<ChapterStageDataContainer>();
        public MonsterConfigDataContainer MonsterConfigDataContainer => GetContainer<MonsterConfigDataContainer>();

        public static GameRoot Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new GameRoot();
                }
                return _instance;
            }
        }

        private GameRoot()
        {
        }

        private T GetContainer<T>() where T : class, IDataContainer => DataManager.Instance.GetContainer<T>();
    }
}

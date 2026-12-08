using System;
using System.Collections.Generic;
using Game.DataLoader;

namespace Game.Battle
{
    public enum SpinBlockType
    {
        None,
        Coin,
        Full,
    }

    public enum BattlePhaseType
    {
        None,
        Wave,
        Ended,
    }

    public enum FloatTextType
    {
        EnemyDamage,
        AllyDamage,
        Coin,
        Heal,
        Notice,
        Warning,
    }

    public struct BattleFloatText
    {
        public double X;
        public double Y;
        public string Text;
        public FloatTextType Type;
    }

    public struct FieldCell
    {
        public double X;
        public double Y;
        public double Radius;
    }

    public struct BattleSpawn
    {
        public EnemyData Enemy;
        public double Time;
        public int Direction;
        public double Along;
        public double Health;
    }

    public struct CraftMaterialEntry
    {
        public HeroData Hero;
        public int HaveCount;
        public int NeedCount;
    }

    public class CraftEntry
    {
        public HeroData Hero;
        public bool IsReady;
        public List<CraftMaterialEntry> MaterialList = new List<CraftMaterialEntry>(4);
    }

    public class BattleRewardOffer
    {
        public List<HeroData> HeroList = new List<HeroData>(2);
        public RewardRouletteData Roulette;
    }

    public class BattleUnit
    {
        public int Uid;
        public HeroData Hero;
        public EnemyData Enemy;
        public double X;
        public double Y;
        public double Health;
        public double MaxHealth;
        public double Radius;
        public double Range;
        public double MoveSpeed;
        // 마지막으로 향한 가로 방향. 0 이면 아직 정하지 않은 기본 방향이다
        public double FacingX;
        public double Attack;
        public double AttackInterval;
        public double Cooldown;
        public double AttackMotionSeconds;
        public double HitFlashSeconds;
        public ProjectileData HitProjectile;
        public AttackStyleData HitStyle;
        public int CellIndex = -1;
        public double Mana;
        public double StunSeconds;
        public double SlowSeconds;
        public double SlowRate;
        public double PassiveSlow;
        public double BuffDamage;
        public double BuffSpeed;
        public double BuffSeconds;
        public IReadOnlyList<SkillData> SkillList;
        public double[] SkillReadyAt;
        public int Coin;
        public bool IsDead;
        public bool IsMoving;

        public double CurrentMoveSpeed => MoveSpeed * (1d - Math.Max(PassiveSlow, SlowSeconds > 0d ? SlowRate : 0d));
        public bool IsEnemy => Enemy != null;
        public bool IsMythic => Hero != null && Hero.GradeType == GradeType.Mythic;
        public bool IsBoss => Enemy != null && Enemy.EnemyType == EnemyType.Boss;
        public bool IsHealer => Hero != null && Hero.HealTargetCount > 0;
    }

    public class BattleProjectile
    {
        public ProjectileData Data;
        public AttackStyleData Style;
        public BattleUnit Target;
        public bool IsEnemy;
        public bool IsMythic;
        public bool TargetsStone;
        public bool IsDone;
        public double X;
        public double Y;
        public double TargetX;
        public double TargetY;
        public double DirectionX;
        public double DirectionY;
        public double Damage;
    }
}

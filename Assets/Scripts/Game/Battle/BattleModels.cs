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
        public double DefenseDownSeconds;
        public double DefenseDownRate;
        public double PassiveSlow;
        public double BuffDamage;
        public double BuffSpeed;
        public double BuffSeconds;
        public double WaveAttack;
        public double WaveSpeed;
        public double Kills;
        public double FlatAttack;
        public double Stars;
        public double CardScore;
        public double BatLevel;
        public bool IsResting;
        public double Shield;
        public bool IsHidden;
        public int MoveState;
        public double MoveClock;
        public double MoveDirX;
        public double MoveDirY;
        public double SummonClock;
        public double PoisonSeconds;
        public double PoisonTick;
        public double PoisonDamage;
        public double ShieldSeconds;
        public IReadOnlyList<SkillData> SkillList;
        public double[] SkillReadyAt;
        public int Coin;
        public bool IsDead;
        public bool IsMoving;
        public double Gauge;
        public double Energy;
        public bool ReleaseOn;
        public int FairyCount;
        public bool StepReady;
        public double AmpSeconds;
        public double AmpElapsed;
        public double AmpHold;
        public double AmpLastTime;
        public int AmpTargetUid;
        public bool IsTemp;
        public double TempSeconds;
        public double TempRate;
        public double BurnSeconds;
        public double BurnDamage;
        public double BurnTick;

        public double CurrentMoveSpeed => MoveSpeed * (1d - Math.Max(PassiveSlow, SlowSeconds > 0d ? SlowRate : 0d));
        public bool IsEnemy => Enemy != null;
        public bool IsMythic => Hero != null && Hero.GradeType == GradeType.Mythic;
        public bool IsBoss => Enemy != null && Enemy.Tier == EnemyTierType.Boss;
        public bool IsHealer => Hero != null && Hero.HealTargetCount > 0;
    }

    public enum AreaEffectType
    {
        Telegraph,
        Shockwave,
        Blast,
        Poison,
    }

    public class BattleZone
    {
        public double X;
        public double Y;
        public double Radius;
        public double Damage;
        public double Delay;
        public double Seconds;
        public double TickSeconds;
        public double TickLeft;
    }

    public class HealSong
    {
        public BattleUnit Healer;
        public double Seconds;
        public double Interval;
        public double TickLeft;
        public int Count;
        public double Rate;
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
        public bool IsVisualOnly;
        public double X;
        public double Y;
        public double TargetX;
        public double TargetY;
        public double DirectionX;
        public double DirectionY;
        public double Damage;
    }
}

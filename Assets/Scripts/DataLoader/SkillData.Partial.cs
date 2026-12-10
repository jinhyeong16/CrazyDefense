using System.Collections.Generic;
using System.Globalization;

namespace Game.DataLoader
{
    public static class SkillParam
    {
        public const int Damage = 1;
        public const int Stun = 5;
        public const int Slow = 6;
        public const int Chance = 8;
        public const int Duration = 11;
        public const int Interval = 13;
        public const int Count = 15;
        public const int ChanceAlt = 19;
        public const int AttackBonus = 3;
        public const int SpeedBonus = 4;
        public const int Defense = 7;
        public const int ManaGain = 24;
        public const int ManaRegen = 25;
        public const int Percent = 28;
        public const int Heal = 40;
        public const int Shield = 41;
        public const int MaxHealth = 42;
        public const int HealTarget = 43;
        public const int Range = 44;
        public const int AreaRadius = 45;
        public const int ForceArea = 46;
        public const int ManaCost = 47;
        public const int SameCellRate = 48;
        public const int KillStep = 49;
        public const int KillBonus = 50;
        public const int KillMax = 51;
        public const int StarChance = 53;
        public const int StarBonus = 54;
        public const int StarMax = 55;
        public const int CardBonus = 56;
        public const int CardMax = 57;
        public const int WaveChance = 58;
        public const int WaveAttack = 59;
        public const int WaveSpeed = 60;
        public const int FailBlast = 61;
        public const int BatChance = 62;
        public const int BatStep = 63;
        public const int BatMax = 64;
        public const int BatSeconds = 66;
        public const int BatDrop = 67;
        public const int Treasure = 68;
        public const int CritDamage = 69;
        public const int GaugeAttack = 70;
        public const int GaugeRobot = 71;
        public const int ChanceBonus = 72;
        public const int CoinRate = 73;
        public const int EnergyMax = 74;
        public const int Lifesteal = 75;
        public const int ChainCount = 76;
        public const int SelfCost = 77;
        public const int SelfCostGate = 78;
        public const int RageRate = 79;
        public const int RageDamage = 80;
        public const int CastHeal = 81;
        public const int LowestTarget = 82;
        public const int KillTeamAttack = 83;
        public const int LowHealthRate = 84;
        public const int LowHealthBonus = 85;
        public const int ChestDelay = 86;
        public const int ChestCoinRate = 87;
        public const int AmpHoldBonus = 36;
        public const int AmpHoldMax = 35;
        public const int Crit = 23;
        public const int KillAttack = 27;
    }

    public partial class SkillData
    {
        private Dictionary<int, double> _paramDict;

        public bool IsUltimate => Kind == SkillKindType.Ultimate;
        public bool IsProc => Kind == SkillKindType.Proc || (Kind == SkillKindType.Passive && HasParam(SkillParam.Damage) && (HasParam(SkillParam.Chance) || HasParam(SkillParam.ChanceAlt)) && IsExpire == false);
        public bool IsPassive => Kind == SkillKindType.Passive && IsProc == false;

        public bool HasParam(int type)
        {
            return GetParamDict().ContainsKey(type);
        }

        public double GetParam(int type, double fallback = 0d)
        {
            return GetParamDict().TryGetValue(type, out var value) ? value : fallback;
        }

        public double GetChance(double fallback)
        {
            return HasParam(SkillParam.Chance) ? GetParam(SkillParam.Chance) : GetParam(SkillParam.ChanceAlt, fallback);
        }

        private Dictionary<int, double> GetParamDict()
        {
            if (_paramDict != null)
            {
                return _paramDict;
            }

            _paramDict = new Dictionary<int, double>(8);
            if (string.IsNullOrEmpty(RawParams))
            {
                return _paramDict;
            }
            var pairArray = RawParams.Split(',');
            for(int i = 0; i < pairArray.Length; ++i)
            {
                var pair = pairArray[i].Split(':');
                if (pair.Length == 2 && int.TryParse(pair[0], out var type) && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                {
                    _paramDict.TryAdd(type, value);
                }
            }
            return _paramDict;
        }
    }
}

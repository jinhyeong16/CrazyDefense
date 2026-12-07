using System.Collections.Generic;
using System.Globalization;

namespace Game.DataLoader
{
    // 운빨존많겜 Skill 표의 파라미터 번호. RawParams 는 "번호:값,번호:값" 이다.
    public static class SkillParam
    {
        public const int Damage = 1;       // 공격력의 %
        public const int Stun = 5;         // 초
        public const int Slow = 6;         // 이동속도 감소 %
        public const int Chance = 8;       // 발동 확률 %
        public const int Duration = 11;    // 초
        public const int Interval = 13;    // 초
        public const int Count = 15;
        public const int ChanceAlt = 19;
        public const int AttackBonus = 3;  // 공격력 증가 %
        public const int SpeedBonus = 4;   // 공격속도 증가 %
        public const int Defense = 7;      // 방어력 감소 %
        public const int ManaGain = 24;
        public const int ManaRegen = 25;   // 마나 회복 속도 %
        public const int Percent = 28;     // 피해 증가 % 등
    }

    public partial class SkillData
    {
        private Dictionary<int, double> _paramDict;

        public bool IsUltimate => Kind == "Ultimate";
        // 패시브라도 확률로 피해를 주는 것(아이엠나무 특급 영양제)은 발동 스킬처럼 쓴다. 실패하면 소멸하는 도박 스킬은 뺀다.
        public bool IsProc => Kind == "Proc" || (Kind == "Passive" && HasParam(SkillParam.Damage) && (HasParam(SkillParam.Chance) || HasParam(SkillParam.ChanceAlt)) && Description.Contains("소멸") == false);
        public bool IsPassive => Kind == "Passive" && IsProc == false;
        public bool IsAllAllies => Description.Contains("모든 아군");
        public bool IsAllyArea => Description.Contains("아군");
        // 아군이나 자신에게 거는 피해, 공격속도 증가
        public bool IsBuff => HasParam(SkillParam.Damage) == false && Description.Contains("증가")
            && (HasParam(SkillParam.AttackBonus) || HasParam(SkillParam.SpeedBonus) || (HasParam(SkillParam.Percent) && Description.Contains("피해")));
        public bool IsArea => Description.Contains("범위") || Description.Contains("모든 적") || Description.Contains("무작위");
        public bool IsAllEnemy => Description.Contains("모든 적") || Description.Contains("무작위");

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

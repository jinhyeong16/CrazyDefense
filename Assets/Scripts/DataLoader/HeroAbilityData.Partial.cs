using System.Collections.Generic;
using System.Globalization;

namespace Game.DataLoader
{
    public readonly struct AbilityMod
    {
        public readonly string SkillName;
        public readonly int Param;
        public readonly double Add;
        public readonly double Rate;

        public AbilityMod(string skillName, int param, double add, double rate)
        {
            SkillName = skillName;
            Param = param;
            Add = add;
            Rate = rate;
        }
    }

    public partial class HeroAbilityData
    {
        private static readonly IReadOnlyList<AbilityMod> EmptyModList = new List<AbilityMod>(0);

        private List<AbilityMod> _modList;

        public IReadOnlyList<AbilityMod> ModList
        {
            get
            {
                if (string.IsNullOrEmpty(ModRaw))
                {
                    return EmptyModList;
                }
                if (_modList == null)
                {
                    _modList = new List<AbilityMod>(2);
                    var entryArray = ModRaw.Split(';');
                    for(int i = 0; i < entryArray.Length; ++i)
                    {
                        var nameSplit = entryArray[i].Split('~');
                        var valueSplit = nameSplit[1].Split(':');
                        _modList.Add(new AbilityMod(nameSplit[0], int.Parse(valueSplit[0], CultureInfo.InvariantCulture),
                            double.Parse(valueSplit[1], CultureInfo.InvariantCulture), double.Parse(valueSplit[2], CultureInfo.InvariantCulture)));
                    }
                }
                return _modList;
            }
        }
    }
}

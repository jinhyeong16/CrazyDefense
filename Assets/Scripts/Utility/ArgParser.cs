using System.Globalization;

namespace Game.Utility
{
    public static class ArgParser
    {
        private static readonly NumberStyles _integerStyles = NumberStyles.Integer;

        private static readonly CultureInfo _invariantCulture = CultureInfo.InvariantCulture;

        public static string GetValueString(string[] args, int index, string defaultValue)
        {
            if (args.IsValidIndex(index) == false)
                return defaultValue;

            return args[index];
        }

        public static int GetValueInt(string[] args, int index, int defaultValue)
        {
            if (args.IsValidIndex(index) == false)
                return defaultValue;

            return GetValueInt(args[index], defaultValue);
        }

        public static int GetValueInt(string arg, int defaultValue)
        {
            if (arg.IsNullOrEmpty())
                return defaultValue;

            if (int.TryParse(arg, _integerStyles, _invariantCulture, out var value) == false)
                return defaultValue;

            return value;
        }

    }
}

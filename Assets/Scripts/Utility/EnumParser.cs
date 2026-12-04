using System;
using System.Collections.Generic;

namespace Game.Utility
{
    public static class EnumParser<TEnum> where TEnum : struct
    {
        private static string[] _nameArray;

        private static TEnum[] _valueArray;

        private static Dictionary<string, TEnum> _nameValueDict;

        private static Dictionary<TEnum, string> _valueNameDict;

        private static Dictionary<TEnum, int> _valueIndexDict;

        private static Dictionary<string, int> _nameIndexDict;

        static EnumParser()
        {
            if (typeof(TEnum).IsEnum == false)
            {
                _nameArray = Array.Empty<string>();
                _valueArray = Array.Empty<TEnum>();
                _nameValueDict = new Dictionary<string, TEnum>(0, StringComparer.Ordinal);
                _valueNameDict = new Dictionary<TEnum, string>(0);
                _valueIndexDict = new Dictionary<TEnum, int>(0);
                _nameIndexDict = new Dictionary<string, int>(0, StringComparer.Ordinal);
                return;
            }

            _nameArray = Enum.GetNames(typeof(TEnum));
            _valueArray = (TEnum[])Enum.GetValues(typeof(TEnum));

            var count = _nameArray.Length;
            _nameValueDict = new Dictionary<string, TEnum>(count, StringComparer.Ordinal);
            _valueNameDict = new Dictionary<TEnum, string>(count);
            _valueIndexDict = new Dictionary<TEnum, int>(count);
            _nameIndexDict = new Dictionary<string, int>(count, StringComparer.Ordinal);

            for(int i = 0; i < count; ++i)
            {
                _nameValueDict[_nameArray[i]] = _valueArray[i];
                _valueNameDict[_valueArray[i]] = _nameArray[i];
                _valueIndexDict[_valueArray[i]] = i;
                _nameIndexDict[_nameArray[i]] = i;
            }
        }

        public static int Count => _valueArray.Length;

        public static bool TryToParse(string name, out TEnum value)
        {
            if (string.IsNullOrEmpty(name))
            {
                value = default;
                return false;
            }

            return _nameValueDict.TryGetValue(name, out value);
        }

        public static TEnum Parse(string name, TEnum defaultValue = default)
        {
            if (TryToParse(name, out var value) == false)
                return defaultValue;

            return value;
        }
    }
}

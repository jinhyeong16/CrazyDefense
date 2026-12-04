using Game.Utility;
using TMPro;
using Translation.Unity;
using UnityEngine;

namespace Game
{
    public static partial class Localization
    {
        private static string _fontAddress;
        private static TMP_FontAsset _font;

        public static TMP_FontAsset Font
        {
            get
            {
                var address = TranslationRuntime.FontAddress;
                if (address == _fontAddress)
                {
                    return _font;
                }
                _fontAddress = address;
                _font = string.IsNullOrEmpty(address)
                    ? null
                    : Resources.Load<TMP_FontAsset>(address);
                if (_font == null && string.IsNullOrEmpty(address) == false)
                {
                    Log.Error($"[Localization] 폰트를 못 읽는다: '{address}'");
                }
                return _font;
            }
        }

        public static void ApplyFont(TextMeshProUGUI label)
        {
            var font = Font;
            if (font == null)
            {
                return;
            }
            label.font = font;
        }
    }
}

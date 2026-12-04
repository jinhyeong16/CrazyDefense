using Translation.Unity;
using UnityEngine;

namespace Game
{
    // 첫 씬 전에 Resources/Localization 번들을 읽는다. 저장된 언어(PlayerPrefs) → 기기 언어 → 원문 언어 순으로 고른다.
    // 번들 경로가 다르면 Directory 만 바꾼다.
    public static class TranslationBoot
    {
        public const string Directory = "Localization";
        public const string ManifestName = "LocalizationManifest.json"; // translation.config.json 의 output.manifestFileName 과 같아야 한다

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            TranslationLoader.FromResources(Directory, ManifestName);
        }
    }
}

using Translation.Unity;
using UnityEngine;

namespace Game
{
    public static class TranslationBoot
    {
        public const string Directory = "Localization";
        public const string ManifestName = "LocalizationManifest.json";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            TranslationLoader.FromResources(Directory, ManifestName);
        }
    }
}

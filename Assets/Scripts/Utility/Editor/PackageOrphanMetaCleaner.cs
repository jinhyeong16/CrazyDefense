using System.IO;
using UnityEditor;

namespace Game.Utility
{
    [InitializeOnLoad]
    internal static class PackageOrphanMetaCleaner
    {
        private const string CacheDirectory = "Library/PackageCache";

        static PackageOrphanMetaCleaner()
        {
            if (Directory.Exists(CacheDirectory) == false)
                return;

            foreach (var package in Directory.GetDirectories(CacheDirectory, "com.gear2.*"))
            {
                foreach (var meta in Directory.GetFiles(package, "*.meta", SearchOption.AllDirectories))
                {
                    var target = meta.Substring(0, meta.Length - ".meta".Length);
                    if (File.Exists(target) == false && Directory.Exists(target) == false)
                        File.Delete(meta);
                }
            }
        }
    }
}

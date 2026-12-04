using System.IO;
using UnityEditor;

namespace Game.Utility
{
    // Gear2 패키지가 짝 없는 .meta(package-lock.json.meta 등)를 담고 배포돼 매번 콘솔 경고가 난다.
    // 패키지 캐시는 유니티가 못 지우므로(immutable) 에디터가 뜰 때 직접 지운다. 캐시를 다시 받아도 알아서 다시 지워진다.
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

using System;
using System.Collections.Generic;
using Translation;
using Translation.Unity;

namespace Game
{
    // 언어 선택 저장(PlayerPrefs)과 재로딩은 TranslationRuntime 이 한다. 여기는 목록 조회와 전환 중 가드만 둔다.
    public class LocaleManager
    {
        private static LocaleManager _instance;
        public static LocaleManager Instance => _instance ??= new LocaleManager();

        private bool _switching;

        public IReadOnlyList<BundleLanguageInfo> LanguageList =>
            (IReadOnlyList<BundleLanguageInfo>)TranslationRuntime.Manifest?.Languages ?? Array.Empty<BundleLanguageInfo>();
        public string CurrentId => TranslationRuntime.LanguageId;
        public bool IsSwitching => _switching;

        public int CurrentIndex
        {
            get
            {
                var list = LanguageList;
                for (int i = 0; i < list.Count; ++i)
                    if (list[i].Id == CurrentId) return i;
                return 0;
            }
        }

        public void SetLanguage(int index, Action<bool> done = null)
        {
            var list = LanguageList;
            if (index < 0 || index >= list.Count) { done?.Invoke(false); return; }
            SetLanguage(list[index].Id, done);
        }

        public void SetLanguage(string languageId, Action<bool> done = null)
        {
            if (_switching || string.IsNullOrEmpty(languageId) || languageId == CurrentId)
            {
                done?.Invoke(false);
                return;
            }

            _switching = true;
            TranslationRuntime.SetLanguage(languageId, ok => { _switching = false; done?.Invoke(ok); });
        }
    }
}

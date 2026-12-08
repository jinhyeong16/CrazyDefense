using Game.Utility;
using TMPro;
using Translation.Unity;
using UnityEngine;

namespace Game
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    [AddComponentMenu("Translation/Localize Text")]
    public class LocalizeText : MonoBehaviour
    {
        [SerializeField, SearchableEnum(typeof(LocalKey))] private string _key;

        private TextMeshProUGUI _text;
        private object[] _argArray;

        public LocalKey Key
        {
            get => LocalKeys.TryParse(_key, out var key) ? key : LocalKey.None;
            set => _key = value == LocalKey.None ? string.Empty : LocalKeys.Name(value);
        }

        public TextMeshProUGUI Text
        {
            get
            {
                if (_text == null)
                    _text = GetComponent<TextMeshProUGUI>();

                return _text;
            }
        }

        private void OnEnable()
        {
            TranslationRuntime.OnLanguageChanged += OnLanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            TranslationRuntime.OnLanguageChanged -= OnLanguageChanged;
        }

        public void SetArgs(params object[] args)
        {
            _argArray = args;
            Refresh();
        }

        public void Refresh()
        {
            if (string.IsNullOrEmpty(_key) || Text == null || TranslationRuntime.IsLoaded == false)
                return;

            Localization.ApplyFont(Text);
            Text.SetText(_argArray == null || _argArray.Length == 0
                ? Localization.GetString(_key)
                : Localization.GetString(_key, _argArray));
        }

        private void OnLanguageChanged(string languageId)
        {
            Refresh();
        }
    }
}

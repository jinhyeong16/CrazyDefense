using System;
using System.Globalization;
using Translation;
using Translation.Unity;

namespace Game.DataLoader
{
    public class LocalizeLookup
    {
        private TranslationCatalog _catalog;

        public int MissCount { get; private set; }

        public static LocalizeLookup Create()
        {
            var catalog = TranslationRuntime.Catalog;
            if (catalog == null)
            {
                return null;
            }
            return new LocalizeLookup { _catalog = catalog };
        }

        public string Text(string table, string column, int id, string source)
        {
            return Text(table, column, id.ToString(CultureInfo.InvariantCulture), source);
        }

        public string Text(string table, string column, Enum id, string source)
        {
            return Text(table, column, id.ToString(), source);
        }

        public string Text(string table, string column, string id, string source)
        {
            if (_catalog.TryGet(new TranslateKey(table, column, id), out var value))
            {
                return value;
            }
            if (string.IsNullOrEmpty(source) == false)
            {
                MissCount++;
            }
            return source;
        }
    }
}

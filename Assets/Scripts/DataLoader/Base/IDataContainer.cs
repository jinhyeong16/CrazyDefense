namespace Game.DataLoader
{
    public interface IDataContainer
    {
        string Name { get; }
        bool Loaded { get; }
        void LoadJson(string text);
        void Clear();
        bool Validate(out string errorMessage);
        void AfterAllTableLoaded();
        bool TryGetIdByCode(string code, out int id);
        bool HasId(int id);
        string CodeListing();
        void ReapplyLocalize(LocalizeLookup lookup);
    }
}

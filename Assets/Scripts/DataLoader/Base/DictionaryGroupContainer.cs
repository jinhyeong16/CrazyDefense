namespace Game.DataLoader
{
    public abstract class DictionaryGroupContainer<TKey, TValue>
        : DictionaryContainer<TKey, TValue>
        where TValue : class, IDataKey<TKey>, IData
    {
    }
}

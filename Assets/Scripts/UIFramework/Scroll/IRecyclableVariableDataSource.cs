namespace Game.UIFramework
{
    public interface IRecyclableVariableDataSource : IRecyclableScrollDataSource
    {
        float GetCellLength(int index);
    }
}

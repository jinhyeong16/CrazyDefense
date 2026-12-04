namespace Game.UIFramework
{
    public interface IWindowObserver
    {
        void OnWindowStateChanged(BaseWindow window, WindowStateType state);
    }
}

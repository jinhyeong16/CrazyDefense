
namespace Game.UIFramework
{
    public interface IWindowController
    {
        T GetWindow<T>(WindowKey<T> key, bool createIfNotExists = true) where T : BaseWindow;

        void CloseWindow<T>(WindowKey<T> key) where T : BaseWindow;

        void ForceCloseWindow<T>(WindowKey<T> key) where T : BaseWindow;

        bool IsWindowOpen<T>(WindowKey<T> key) where T : BaseWindow;

        bool IsAnyPopupOpen(IBaseWindow except = null);
    }
}

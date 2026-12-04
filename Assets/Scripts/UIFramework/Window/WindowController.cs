
namespace Game.UIFramework
{
    public class WindowController : IWindowController
    {
        private WindowManagement _windowManagement;

        public WindowController(WindowManagement windowManagement)
        {
            _windowManagement = windowManagement;
        }

        public T GetWindow<T>(WindowKey<T> key, bool createIfNotExists = true) where T : BaseWindow
        {
            return _windowManagement?.GetWindow(key, createIfNotExists);
        }

        public void CloseWindow<T>(WindowKey<T> key) where T : BaseWindow
        {
            _windowManagement?.CloseWindow(key);
        }

        public void ForceCloseWindow<T>(WindowKey<T> key) where T : BaseWindow
        {
            _windowManagement?.ForceCloseWindow(key);
        }

        public bool IsWindowOpen<T>(WindowKey<T> key) where T : BaseWindow
        {
            return _windowManagement != null && _windowManagement.IsWindowOpen(key);
        }

        public bool IsAnyPopupOpen(IBaseWindow except = null)
        {
            return _windowManagement != null && _windowManagement.IsAnyPopupOpen(except);
        }
    }
}

namespace Game.Core
{
    public abstract class BaseManager
    {
        public bool IsInitialized { get; private set; }

        public void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }
            OnInitialize();
            IsInitialized = true;
        }

        public void Dispose()
        {
            if (!IsInitialized)
            {
                return;
            }
            OnDispose();
            IsInitialized = false;
        }

        protected virtual void OnInitialize()
        {
        }

        protected virtual void OnDispose()
        {
        }
    }
}

namespace Game.Core
{
    public interface IGameUpdate
    {
        public void OnUpdate(float deltaTime);
        public void OnFixedUpdate(float fixedDeltaTime);
    }
}

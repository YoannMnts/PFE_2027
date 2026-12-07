namespace PFE.Core.ECS
{
    public interface ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime);
    }
}
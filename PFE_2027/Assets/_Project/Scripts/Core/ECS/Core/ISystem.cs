namespace PFE.Core.ECS
{
    public interface ISystem
    {
        public void OnUpdate(World world, float deltaTime);
    }
}

namespace CustomECS
{
    public interface ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime);
    }
}
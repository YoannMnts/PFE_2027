using PFE.Core.ECS;
using PFE.Gameplay.Entities;



namespace PFE.Gameplay.Npcs
{
    public class RuntimeEntityRegistry : SparseSet<IRuntimeEntity>
    {
        public RuntimeEntityRegistry(int capacity) : base(capacity)
        {
        }
    }
}
using CustomECS;
using PFE.Gameplay.Entities;



namespace PFE.Gameplay.Npcs
{
    public class RuntimeEntityRegistry : SparseSet<IRuntimeCharacterEntity>
    {
        public RuntimeEntityRegistry(int capacity) : base(capacity)
        {
        }
    }
}
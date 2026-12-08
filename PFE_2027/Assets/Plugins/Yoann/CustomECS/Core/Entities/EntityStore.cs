
namespace CustomECS
{
    public class EntityStore : SparseSet<EntityMeta>
    {
        public EntityStore(int capacity) : base(capacity)
        {
        }
    }
}
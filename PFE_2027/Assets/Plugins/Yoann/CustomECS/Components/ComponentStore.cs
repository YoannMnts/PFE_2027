
namespace CustomECS
{
    public sealed class ComponentStore<TComponent> : SparseSet<TComponent>, IComponentStore 
        where TComponent : struct, IEntityComponent
    {
        public ComponentStore(int capacity) : base(capacity)
        {
        }
    }

    public interface IComponentStore
    {
        int Count { get; }
        bool TryRemove(int entityId);
        bool Has(int entityId);
        public void EnsureCapacity(int capacity);
    }
}
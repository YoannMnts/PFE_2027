namespace PFE.Core.ECS
{
    public readonly struct AddComponentCommand<T> : ICommand where T : struct, IEntityComponent
    {
        private readonly Entity entity;
        private readonly T component;

        public AddComponentCommand(Entity entity, in T component)
        {
            this.entity = entity;
            this.component = component;
        }

        // Skipped silently on a dead entity: an earlier command may have destroyed it
        public void Execute(World world)
        {
            if (world.IsAlive(entity))
                world.AddComponent(entity, component);
        }
    }

    public readonly struct RemoveComponentCommand<T> : ICommand where T : struct, IEntityComponent
    {
        private readonly Entity entity;

        public RemoveComponentCommand(Entity entity) => this.entity = entity;

        // No-op when the entity is dead or the component already gone (e.g. removed twice in the same frame)
        public void Execute(World world)
        {
            if (world.HasComponent<T>(entity))
                world.RemoveComponent<T>(entity);
        }
    }

    public readonly struct DestroyEntityCommand : ICommand
    {
        private readonly Entity entity;

        public DestroyEntityCommand(Entity entity) => this.entity = entity;

        // World.DestroyEntity already ignores dead entities
        public void Execute(World world) => world.DestroyEntity(entity);
    }
}

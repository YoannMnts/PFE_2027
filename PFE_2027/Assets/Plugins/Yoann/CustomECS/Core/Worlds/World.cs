using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace CustomECS
{
    public partial class World
    {
        public ReadOnlySpan<EntityMeta> Metas => entityStores.AllElements;
        public ReadOnlySpan<int> Entities => entityStores.AllIDs;
        
        private int maxEntities;
        
        private readonly IComponentStore[] componentStores;
        private readonly EntityStore entityStores;
        private int[] generations;
        
        private readonly Stack<int> freeIds = new ();
        private int nextId;

        public CommandBuffer Commands { get; private set; } = new();
        
        public World(int maxEntities)
        {
            this.maxEntities = Math.Max(maxEntities, 16);
            componentStores = new IComponentStore[ComponentRegistry.MAX_COMPONENTS];
            entityStores = new EntityStore(maxEntities);
            generations = new int[maxEntities];
        }
        
        public int GetGeneration(int entityID) => entityID >= 0 && entityID < generations.Length ? generations[entityID] : 0;

        public ComponentStore<T> GetOrCreateStore<T>() where T : struct, IEntityComponent
        {
            var componentID = ComponentID<T>.Value;
            
            if(componentStores[componentID] is ComponentStore<T> store)
                return store;
            
            var newStore = new ComponentStore<T>(maxEntities);
            componentStores[componentID] = newStore;
            return newStore;
        }

        public bool TryGetStore<T>(out ComponentStore<T> store) where T : struct, IEntityComponent
        {
            var componentStore = componentStores[ComponentID<T>.Value];
            
            if (componentStore == null)
            {
                store = null;
                return false;
            }

            if (componentStore is not ComponentStore<T> compatible)
            {
                store = null;
                return false;
            }
            
            store = compatible;
            return true;
        }
        
        public Entity CreateEntity()
        {
            var id = freeIds.Count > 0 ? freeIds.Pop() : nextId++;
            
            EnsureCapacity(id + 1);
            
            entityStores.Set(id, new EntityMeta(true));
            return new Entity(id, GetGeneration(id));
        }

        public void EnsureCapacity(int required)
        {
            if(required <= maxEntities)
                return;
            
            AssertCanGrow();
            
            var lastCapacity = maxEntities;
            while (lastCapacity < required)
                lastCapacity *= 2;
            
            Array.Resize(ref generations, lastCapacity);
            entityStores.EnsureCapacity(lastCapacity);
            foreach (var store in componentStores)
                store?.EnsureCapacity(lastCapacity);

            maxEntities = lastCapacity;
        }

        public bool IsAlive(in Entity entity)
        {
            return entityStores.Has(entity.id) && GetGeneration(entity.id) == entity.generation;
        }

        public bool IsActive(in Entity entity)
            => IsAlive(entity) && entityStores.GetRef(entity.id).IsActive;

        public void Activate(in Entity entity)
        {
            if(!IsAlive(entity))
                return;
            
            entityStores.GetRef(entity.id).Activate();
        }

        public void Deactivate(in Entity entity)
        {
            if(!IsAlive(entity))
                return;
            
            entityStores.GetRef(entity.id).Deactivate();
        }

        public void DestroyEntity(in Entity entity)
        {
            using (HashSetPool<int>.Get(out var toDestroy))
            {
                if(!IsAlive(entity))
                    return;

                AssertNoActiveQuery(nameof(DestroyEntity));
                
                toDestroy.Add(entity.id);

                foreach (var id in toDestroy)
                    RemoveEntity(id);
                
            }
        }

        private void RemoveEntity(int entityId)
        {
            var mask = entityStores.GetRef(entityId).Mask;

            foreach (var componentID in mask)
                componentStores[componentID].TryRemove(entityId);
            
            
            entityStores.TryRemove(entityId);

            generations[entityId]++;
            freeIds.Push(entityId);
        }
    }
}
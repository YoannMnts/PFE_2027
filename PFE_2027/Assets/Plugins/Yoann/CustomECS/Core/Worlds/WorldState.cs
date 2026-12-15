using System.Buffers;
using UnityEngine;

namespace CustomECS
{
    public readonly struct WorldState
    {
        public const int MAX_EVENT_ARRAY_SIZE = 16;
        
        public readonly World world;
        public readonly WorldUpdateStage updateStage;

        public WorldState(World world, WorldUpdateStage updateStage)
        {
            this.world = world;
            this.updateStage = updateStage;
        }

        public EntityQuery GetEventQuery<T>() where T : IEntityEvent
        {
            return EntityQuery.Base.WithAny<EventContainerComponent<T>>();
        }
        
        public void RegisterEvent<T>(Entity entity, T evt) where T : IEntityEvent
        {
            if (updateStage != WorldUpdateStage.Systems)
            {
                Debug.LogError("Events can be registered only during system updates");
                return;
            }
            
            if (world.TryGetComponentRef<EventContainerComponent<T>>(entity, out var componentRef))
            {
                ref EventContainerComponent<T> evtContainer = ref componentRef.GetValue();
                evtContainer.RegisterEvent(evt);
                return;
            }

            T[] array = ArrayPool<T>.Shared.Rent(MAX_EVENT_ARRAY_SIZE);
            EventContainerComponent<T> containerComponent = new EventContainerComponent<T>(array);
            containerComponent.RegisterEvent(evt);
            world.AddComponent(entity, containerComponent);
            
            //Garanti que l'event est nettoyé en fin de frame
            CleanEventContainersSystem.EnsureCleaning<T>();
        }
    }
}
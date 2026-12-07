using System;
using System.Buffers;
using System.Collections.Generic;
using PFE.Core.ECS.Attributes;
using Unity.Scripting.LifecycleManagement;

namespace PFE.Core.ECS.Events
{
    [UpdateSystem(WorldUpdateStage.Cleaning)]
    [AutoStaticsCleanup]
    public partial struct CleanEventContainersSystem : ISystem
    {
        private static Dictionary<Type, Action<World>> cleanMethods = new();
            
        public static void EnsureCleaning<T>() where T : IEntityEvent
        {
            if (!cleanMethods.ContainsKey(typeof(T)))
            {
                cleanMethods.Add(typeof(T), static (world) =>
                {
                    var query = EntityQuery.Base.WithAny<EventContainerComponent<T>>();
                    foreach (EntityAddress address in world.Query(query))
                    {
                        if (address.TryGetComponent<EventContainerComponent<T>>(out var component))
                        {
                            ArrayPool<T>.Shared.Return(component.events);
                            address.ScheduleRemoveComponent<EventContainerComponent<T>>();
                        }
                    }
                });
            }
        }

        
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            foreach (var action in cleanMethods.Values)
                action(worldState.world);
        }
    }


}
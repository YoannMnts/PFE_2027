using UnityEngine;

namespace PFE.Core.ECS.Events
{
    public struct EventContainerComponent<T> : IEntityComponent
    {
        public readonly T[] events;
        public int Count { get; private set; }
        
        public EventContainerComponent(T[] events)
        {
            this.events = events;
            this.Count = 0;
        }

        public void RegisterEvent(T evt)
        {
            if (Count >= events.Length)
            {
                Debug.LogError($"Event container component is full at {events.Length}");
                return;
            }
            
            events[Count] = evt;
            Count++;
        }
    }
}
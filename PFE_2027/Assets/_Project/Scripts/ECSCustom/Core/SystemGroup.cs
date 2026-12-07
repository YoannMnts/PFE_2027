using System;
using System.Collections.Generic;
using UnityEngine;

namespace PFE.Core.ECS
{
    public sealed partial class SystemGroup
    {
        private List<ISystem> systems = new();

        // Execution order of the group (read by the Systems editor tool)
        public IReadOnlyList<ISystem> Systems => systems;

        public SystemGroup Add(ISystem system)
        {
            systems.Add(system);
            AddStats();
            return this;
        }

        public void Update(in WorldState worldState, float deltaTime)
        {
            foreach (var system in systems)
            {
                BeginSample();
                try
                {
                    system.OnUpdate(worldState, deltaTime);
                }
                catch (Exception e)
                {
                    RecordError(systems.IndexOf(system));
                    Debug.LogError(e);
                }
                EndSample(systems.IndexOf(system));
            }
        }
    }
}
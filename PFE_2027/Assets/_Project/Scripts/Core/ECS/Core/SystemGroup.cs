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

        public void Update(World world, float deltaTime)
        {
            for (int i = 0; i < systems.Count; i++)
            {
                BeginSample();
                try
                {
                    var system = systems[i];
                    system.OnUpdate(world, deltaTime);
                }
                catch (Exception e)
                {
                    RecordError(i);
                    Debug.LogError(e);
                }
                EndSample(i);
            }
        }
    }
}
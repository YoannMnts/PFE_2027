using System;
using System.Collections.Generic;
using UnityEngine;

namespace CustomECS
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
            for (var i = 0; i < systems.Count; i++)
            {
                BeginSample();
                try
                {
                    systems[i].OnUpdate(worldState, deltaTime);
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
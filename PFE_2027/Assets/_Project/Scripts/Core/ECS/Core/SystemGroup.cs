using System;
using System.Collections.Generic;
using UnityEngine;

namespace PFE.Core.ECS
{
    public sealed class SystemGroup
    {
        private List<ISystem> systems = new();

        public SystemGroup Add(ISystem system)
        {
            systems.Add(system);
            return this;
        }

        public void Update(World world, float deltaTime)
        {
            for (int i = 0; i < systems.Count; i++)
            {
                try
                {
                    var system = systems[i];
                    system.OnUpdate(world, deltaTime);
                }
                catch (Exception e)
                {
                    Debug.LogError(e);
                }
            }
        }
    }
}
using UnityEngine;

namespace PFE.Core.ECS
{
    public sealed class WorldRunner
    {
        public World World { get; private set; }
        public SystemGroup FixedUpdateGroup { get; private set; }
        public SystemGroup UpdateGroup { get; private set; }
        public SystemGroup LateUpdateGroup { get; private set; }

        private readonly PlayerLoopHook[] hooks;

        public WorldRunner(World world)
        {
            World = world;
            hooks = new[]
            {
                new PlayerLoopHook(typeof(WorldRunner), typeof(UnityEngine.PlayerLoop.FixedUpdate), TickFixedUpdateGroup),
                new PlayerLoopHook(typeof(WorldRunner), typeof(UnityEngine.PlayerLoop.Update), TickUpdateGroup),
                new PlayerLoopHook(typeof(WorldRunner), typeof(UnityEngine.PlayerLoop.PreLateUpdate), TickLateUpdateGroup),
            };
        }

        private void TickLateUpdateGroup() => LateUpdateGroup.Update(World, Time.deltaTime);
        private void TickUpdateGroup() => UpdateGroup.Update(World, Time.deltaTime);
        private void TickFixedUpdateGroup() => FixedUpdateGroup.Update(World, Time.fixedDeltaTime);
    }
}
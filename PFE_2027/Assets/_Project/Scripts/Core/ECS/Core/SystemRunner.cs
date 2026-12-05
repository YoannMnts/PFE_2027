using System;
using System.Collections.Generic;
using UnityEngine;

namespace PFE.Core.ECS
{
    public sealed partial class SystemRunner : IDisposable
    {
        public World World { get; private set; }
        public SystemGroup FixedUpdateGroup { get; private set; } = new();
        public SystemGroup UpdateGroup { get; private set; } = new();
        public SystemGroup LateUpdateGroup { get; private set; } = new();

        private readonly PlayerLoopHook[] hooks;

        public SystemRunner(World world)
        {
            World = world;
            CreateRegisteredSystem();
            
            hooks = new[]
            {
                new PlayerLoopHook(typeof(SystemRunner), LoopType.FixedUpdate, TickFixedUpdateGroup),
                new PlayerLoopHook(typeof(SystemRunner), LoopType.Update, TickUpdateGroup),
                new PlayerLoopHook(typeof(SystemRunner), LoopType.LateUpdate, TickLateUpdateGroup),
            };

            Track(this);
        }

        private void CreateRegisteredSystem()
        {
            var entries = new List<SystemRegistry.Entry>(SystemRegistry.Entries);
            entries.Sort(static (a, b)
                => a.order != b.order ? 
                    a.order.CompareTo(b.order) //Not the same order => compare with it
                    : string.CompareOrdinal(a.type.FullName, b.type.FullName)); //Same order => compare with FullName

            foreach (var entry in entries)
            {
                GetGroup(entry.updateType).Add(entry.create());
            }
        }

        public SystemGroup GetGroup(LoopType updateType) => updateType switch
            {
                LoopType.FixedUpdate => FixedUpdateGroup,
                LoopType.LateUpdate => LateUpdateGroup,
                _ => UpdateGroup
            };

        private void TickFixedUpdateGroup() => Tick(FixedUpdateGroup);
        private void TickUpdateGroup() => Tick(UpdateGroup);
        private void TickLateUpdateGroup() => Tick(LateUpdateGroup);

        // Structural changes recorded by the group are executed once all its systems ran
        private void Tick(SystemGroup group)
        {
            group.Update(World, Time.deltaTime);
            World.Commands.Playback(World);
        }

        public void Dispose()
        {
            foreach (var hook in hooks)
                hook.Dispose();

            Untrack(this);
        }
    }
}
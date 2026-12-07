using System;
using System.Collections.Generic;
using UnityEngine;

namespace PFE.Core.ECS
{
    public sealed partial class SystemRunner : IDisposable
    {
        public World World { get; private set; }

        private readonly IReadOnlyDictionary<WorldUpdateStage, SystemGroup> groups = 
            new Dictionary<WorldUpdateStage, SystemGroup>()
        {
            { WorldUpdateStage.Initialization, new SystemGroup() },
            { WorldUpdateStage.Systems , new SystemGroup() },
            { WorldUpdateStage.EventReactions , new SystemGroup() },
            { WorldUpdateStage.Cleaning , new SystemGroup() },
        };

        private readonly PlayerLoopHook[] hooks;

        public SystemRunner(World world)
        {
            World = world;
            CreateRegisteredSystem();
            
            hooks = new[]
            {
                //new PlayerLoopHook(typeof(SystemRunner), LoopType.FixedUpdate, TickFixedUpdateGroup),
                new PlayerLoopHook(typeof(SystemRunner), LoopType.Update, Tick),
                //new PlayerLoopHook(typeof(SystemRunner), LoopType.LateUpdate, TickLateUpdateGroup),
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

            foreach (SystemRegistry.Entry entry in entries)
            {
                groups[entry.stage].Add(entry.create());
            }
        }
        //private void TickFixedUpdateGroup() => Tick(FixedUpdateGroup);
        private void Tick()
        {
            foreach (var (worldUpdateStage, systemGroup) in groups)
            {
                WorldState worldState = new WorldState(World, worldUpdateStage);
                systemGroup.Update(in worldState, Time.deltaTime);
            }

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
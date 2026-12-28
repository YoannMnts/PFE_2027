using System;
using System.Collections.Generic;
using PlayerLoopSystemInjector.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace PlayerLoopSystemInjector.Systems
{
    // Sorts the registered phases when Play starts and plugs them into the PlayerLoop:
    // one hook per LoopType that has at least one system, none for the others
    public static class PlayerLoopInjector
    {
        private static readonly List<PlayerLoopHook> Hooks = new();

        // After SubsystemRegistration (where the generated bootstraps fill the registry), before the first scene
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Start()
        {
            // Without domain reload, the statics survive from the previous Play
            Stop();

            using (ListPool<InjectedSystemRegistry.Entry>.Get(out var entries))
            {
                entries.AddRange(InjectedSystemRegistry.Entries);
                entries.Sort(static (a, b) => a.order != b.order
                    ? a.order.CompareTo(b.order)
                    : string.CompareOrdinal(a.type.FullName, b.type.FullName));

                // A hook is added at the end of its phase: the sorted order is the execution order
                foreach (var entry in entries)
                    Plug(entry.type, entry.loopType, entry.tick);
            }
        }

        private static void Stop()
        {
            // Already disposed at the end of the previous Play in the Editor: Dispose does nothing twice
            foreach (var hook in Hooks)
                hook.Dispose();
            Hooks.Clear();
        }

        public static void InjectManually(Action<float> updateAction, LoopType loopType = LoopType.Update)
            => Plug(updateAction.Method.DeclaringType, loopType, updateAction);

        // Time.deltaTime is already the fixed one during FixedUpdate
        private static void Plug(Type owner, LoopType loopType, Action<float> tick)
            => Hooks.Add(new PlayerLoopHook(owner, loopType, () => tick(Time.deltaTime)));
    }
}

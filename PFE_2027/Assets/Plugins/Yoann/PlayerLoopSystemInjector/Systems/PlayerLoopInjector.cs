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
        private static Action<float>[] fixedUpdates = Array.Empty<Action<float>>();
        private static Action<float>[] updates = Array.Empty<Action<float>>();
        private static Action<float>[] lateUpdates = Array.Empty<Action<float>>();

        private static readonly List<PlayerLoopHook> hooks = new();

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

                fixedUpdates = Collect(entries, LoopType.FixedUpdate);
                updates = Collect(entries, LoopType.Update);
                lateUpdates = Collect(entries, LoopType.LateUpdate);
            }

            if (fixedUpdates.Length > 0)
                hooks.Add(new PlayerLoopHook(typeof(PlayerLoopInjector), LoopType.FixedUpdate, () => Tick(fixedUpdates, Time.fixedDeltaTime)));
            if (updates.Length > 0)
                hooks.Add(new PlayerLoopHook(typeof(PlayerLoopInjector), LoopType.Update, () => Tick(updates, Time.deltaTime)));
            if (lateUpdates.Length > 0)
                hooks.Add(new PlayerLoopHook(typeof(PlayerLoopInjector), LoopType.LateUpdate, () => Tick(lateUpdates, Time.deltaTime)));
            Debug.Log("bbbbb");
        }

        private static void Stop()
        {
            // Already disposed at the end of the previous Play in the Editor: Dispose does nothing twice
            foreach (var hook in hooks)
                hook.Dispose();
            hooks.Clear();
        }

        public static void InjectManually(Action<float> updateAction, LoopType loopType = LoopType.Update)
        {
            hooks.Add(new PlayerLoopHook(typeof(PlayerLoopInjector), loopType, () => updateAction(Time.deltaTime)));
            Debug.Log("cccc");
        }

        // 'entries' is already sorted: keeps its order
        private static Action<float>[] Collect(List<InjectedSystemRegistry.Entry> entries, LoopType loopType)
        {
            using (ListPool<Action<float>>.Get(out var ticks))
            {
                foreach (var entry in entries)
                {
                    if (entry.loopType == loopType)
                        ticks.Add(entry.tick);
                }
                return ticks.ToArray();
            }
        }

        private static void Tick(Action<float>[] ticks, float deltaTime)
        {
            foreach (var tick in ticks)
            {
                try
                {
                    tick(deltaTime);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }
    }
}

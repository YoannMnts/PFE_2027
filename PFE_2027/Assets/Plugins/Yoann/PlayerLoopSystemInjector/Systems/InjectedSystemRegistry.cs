using System;
using System.Collections.Generic;
using PlayerLoopSystemInjector.Core;

namespace PlayerLoopSystemInjector.Systems
{
    // Every [InjectIn] phase of every system, filled by the generated RegisterInjectedSystem() methods
    public static class InjectedSystemRegistry
    {
        public readonly struct Entry
        {
            public readonly Type type;
            public readonly LoopType loopType;
            public readonly int order;
            public readonly Action<float> tick;

            public Entry(Type type, LoopType loopType, int order, Action<float> tick)
            {
                this.type = type;
                this.loopType = loopType;
                this.order = order;
                this.tick = tick;
            }
        }

        // Keyed by (type, phase): without domain reload the bootstraps run again on every Play,
        // this replaces the entry (and its instance) instead of duplicating it
        private static readonly Dictionary<(Type, LoopType), Entry> entries = new();

        public static IReadOnlyCollection<Entry> Entries => entries.Values;

        public static void Add(Type type, LoopType loopType, int order, Action<float> tick)
            => entries[(type, loopType)] = new Entry(type, loopType, order, tick);
    }
}

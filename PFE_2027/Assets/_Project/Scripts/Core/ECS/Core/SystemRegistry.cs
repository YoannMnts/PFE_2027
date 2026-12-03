using System;
using System.Collections.Generic;

namespace PFE.Core.ECS
{
    // Every system marked [UpdateIn], registered by the generated bootstrap of its assembly.
    // Each WorldRunner creates its own instances from it.
    public static class SystemRegistry
    {
        public readonly struct Entry
        {
            public readonly Type type;
            public readonly LoopType updateType;
            public readonly int order;
            public readonly Func<ISystem> create;

            public Entry(Type type, LoopType updateType, int order, Func<ISystem> create)
            {
                this.type = type;
                this.updateType = updateType;
                this.order = order;
                this.create = create;
            }
        }

        // Keyed by system type: the bootstraps run again on every Play when the domain isn't reloaded,
        // registering again replaces the entry instead of duplicating it
        private static readonly Dictionary<Type, Entry> entries = new();

        public static IReadOnlyCollection<Entry> Entries => entries.Values;

        public static void Add<TSystem>(LoopType phase, int order, Func<ISystem> create) where TSystem : ISystem
            => entries[typeof(TSystem)] = new Entry(typeof(TSystem), phase, order, create);
    }
}
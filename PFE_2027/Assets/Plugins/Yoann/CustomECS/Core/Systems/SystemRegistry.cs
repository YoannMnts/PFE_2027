using System;
using System.Collections.Generic;

namespace CustomECS
{
    // Every system marked [UpdateSystem], registered by the generated bootstrap of its assembly.
    // Each WorldRunner creates its own instances from it.
    public static class SystemRegistry
    {
        public readonly struct Entry
        {
            public readonly Type type;
            public readonly WorldUpdateStage stage;
            public readonly int order;
            public readonly Func<ISystem> create;

            public Entry(Type type, WorldUpdateStage stage, int order, Func<ISystem> create)
            {
                this.type = type;
                this.stage = stage;
                this.order = order;
                this.create = create;
            }
        }

        // Keyed by system type: the bootstraps run again on every Play when the domain isn't reloaded,
        // registering again replaces the entry instead of duplicating it
        private static readonly Dictionary<Type, Entry> entries = new();

        public static IReadOnlyCollection<Entry> Entries => entries.Values;

        public static void Add<TSystem>(WorldUpdateStage stage, int order, Func<ISystem> create) where TSystem : ISystem
            => entries[typeof(TSystem)] = new Entry(typeof(TSystem), stage, order, create);
    }
}
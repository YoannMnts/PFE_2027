using System;
using System.Diagnostics;

namespace PFE.Core.ECS
{
    // Safety net against structural changes during a query: the SparseSet swap-remove would make it skip entities.
    // The counter is kept by QueryResult.Enumerator; the checks are stripped outside the Editor and development builds.
    public partial class World
    {
        private int activeQueries;

        internal void BeginQuery() => activeQueries++;
        internal void EndQuery() => activeQueries--;

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private void AssertNoActiveQuery(string operation)
        {
            if (activeQueries > 0)
                throw new InvalidOperationException(
                    $"[World] {operation} while a query is iterating: use world.Commands.{operation} instead.");
        }

        // Overwriting the value of a component the entity already has moves nothing, only a new one is checked
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private void AssertCanAddComponent<T>(Entity entity) where T : struct, IEntityComponent
        {
            if (!HasComponent<T>(entity))
                AssertNoActiveQuery(nameof(AddComponent));
        }
    }
}

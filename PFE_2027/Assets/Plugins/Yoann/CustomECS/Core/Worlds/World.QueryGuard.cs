using System;
using System.Diagnostics;

namespace CustomECS
{
    // Safety net against what breaks a query being iterated. The counter is kept by QueryResult.Enumerator;
    // the checks are stripped outside the Editor and development builds.
    // - RemoveComponent / DestroyEntity: the SparseSet swap-remove moves the last element into the hole,
    //   so the query skips an entity and a held ref can point to another entity's data
    // - Growing the World (CreateEntity when full): the arrays are replaced, a held ref points to the old ones
    // Adding a component is not checked: the stores are sized like the World, so it only appends and moves nothing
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

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private void AssertCanGrow()
        {
            if (activeQueries > 0)
                throw new InvalidOperationException(
                    $"[World] Growing past {maxEntities} entities while a query is iterating: create the entity outside the query, or give the World a larger initial capacity.");
        }
    }
}

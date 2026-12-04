using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace PFE.Core.ECS
{
    // Live runners, listed by the Systems editor tool. The calls are stripped outside the Editor.
    public sealed partial class WorldRunner
    {
        private static readonly List<WorldRunner> live = new();

        public static IReadOnlyList<WorldRunner> Live => live;

        [Conditional("UNITY_EDITOR")]
        private static void Track(WorldRunner runner) => live.Add(runner);

        [Conditional("UNITY_EDITOR")]
        private static void Untrack(WorldRunner runner) => live.Remove(runner);

        // Without domain reload, a runner never disposed (Play stopped mid-game) would stay listed
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLive() => live.Clear();
    }
}

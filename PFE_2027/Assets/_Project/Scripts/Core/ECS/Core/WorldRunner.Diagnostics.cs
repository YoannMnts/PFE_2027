using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace PFE.Core.ECS
{
    // Live runners, listed by the Systems editor tool. The calls are stripped outside the Editor.
    public sealed partial class SystemRunner
    {
        private static readonly List<SystemRunner> live = new();

        public static IReadOnlyList<SystemRunner> Live => live;

        [Conditional("UNITY_EDITOR")]
        private static void Track(SystemRunner runner) => live.Add(runner);

        [Conditional("UNITY_EDITOR")]
        private static void Untrack(SystemRunner runner) => live.Remove(runner);

        // Without domain reload, a runner never disposed (Play stopped mid-game) would stay listed
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLive() => live.Clear();
    }
}

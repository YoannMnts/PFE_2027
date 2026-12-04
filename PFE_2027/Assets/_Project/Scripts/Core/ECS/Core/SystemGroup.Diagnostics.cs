using System.Collections.Generic;
using System.Diagnostics;

namespace PFE.Core.ECS
{
    // Per-system timings and errors, read by the Systems editor tool.
    // The calls are stripped outside the Editor: only an empty list remains.
    public sealed partial class SystemGroup
    {
        public struct SystemStats
        {
            public double lastMilliseconds;
            public double averageMilliseconds;   // smoothed, readable while the last value flickers
            public int errorCount;
        }

        private const double AVERAGE_WEIGHT = 0.1;

        private readonly List<SystemStats> stats = new();
        private long sampleStart;

        // Indexed like Systems
        public IReadOnlyList<SystemStats> Stats => stats;

        [Conditional("UNITY_EDITOR")]
        private void AddStats() => stats.Add(default);

        [Conditional("UNITY_EDITOR")]
        private void BeginSample() => sampleStart = Stopwatch.GetTimestamp();

        [Conditional("UNITY_EDITOR")]
        private void EndSample(int index)
        {
            var sample = stats[index];
            sample.lastMilliseconds = (Stopwatch.GetTimestamp() - sampleStart) * 1000.0 / Stopwatch.Frequency;
            sample.averageMilliseconds += (sample.lastMilliseconds - sample.averageMilliseconds) * AVERAGE_WEIGHT;
            stats[index] = sample;
        }

        [Conditional("UNITY_EDITOR")]
        private void RecordError(int index)
        {
            var sample = stats[index];
            sample.errorCount++;
            stats[index] = sample;
        }
    }
}

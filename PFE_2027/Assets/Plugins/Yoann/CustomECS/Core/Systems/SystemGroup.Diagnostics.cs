using System.Collections.Generic;
using System.Diagnostics;

namespace CustomECS
{
    // Per-system timings and errors, read by the Player Loop window.
    // The calls are stripped outside the Editor: only an empty list remains.
    public sealed partial class SystemGroup
    {
        public struct SystemStats
        {
            public double averageMilliseconds;   // smoothed, readable while the real value flickers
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
            double milliseconds = (Stopwatch.GetTimestamp() - sampleStart) * 1000.0 / Stopwatch.Frequency;

            var sample = stats[index];
            sample.averageMilliseconds += (milliseconds - sample.averageMilliseconds) * AVERAGE_WEIGHT;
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

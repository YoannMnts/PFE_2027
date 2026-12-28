using System.Diagnostics;

namespace PlayerLoopSystemInjector.Core
{
    public partial class PlayerLoopHook
    {
        private const double AVERAGE_WEIGHT = 0.1;

        private long sampleStart;

        // Per call, smoothed: readable while the real value flickers
        public double AverageMilliseconds { get; private set; }
        public int ErrorCount { get; private set; }
        
        public ISubSystemProvider SubSystems => action.Target as ISubSystemProvider;

        [Conditional("UNITY_EDITOR")]
        private void BeginSample() => sampleStart = Stopwatch.GetTimestamp();

        [Conditional("UNITY_EDITOR")]
        private void EndSample()
        {
            double milliseconds = (Stopwatch.GetTimestamp() - sampleStart) * 1000.0 / Stopwatch.Frequency;
            AverageMilliseconds += (milliseconds - AverageMilliseconds) * AVERAGE_WEIGHT;
        }

        [Conditional("UNITY_EDITOR")]
        private void RecordError() => ErrorCount++;
    }
}
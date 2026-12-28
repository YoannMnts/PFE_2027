using System;
using System.Collections.Generic;

namespace PlayerLoopSystemInjector.Core
{
    public interface ISubSystemProvider
    {
        void GetSubSystems(List<SubSystemInfo> results);
    }

    public readonly struct SubSystemInfo
    {
        public readonly Type type;
        public readonly double averageMilliseconds;
        public readonly int errorCount;

        public SubSystemInfo(Type type, double averageMilliseconds, int errorCount)
        {
            this.type = type;
            this.averageMilliseconds = averageMilliseconds;
            this.errorCount = errorCount;
        }
    }
}
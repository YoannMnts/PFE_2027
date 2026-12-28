#if UNITY_EDITOR
using System.Collections.Generic;
using PlayerLoopSystemInjector.Core;

namespace CustomECS
{
    public partial class SystemRunner : ISubSystemProvider
    {
        void ISubSystemProvider.GetSubSystems(List<SubSystemInfo> results)
        {
            foreach (SystemGroup group in groups.Values)
            {
                for (int i = 0; i < group.Systems.Count; i++)
                {
                    SystemGroup.SystemStats stats = group.Stats[i];
                    results.Add(new SubSystemInfo(group.Systems[i].GetType(), stats.averageMilliseconds, stats.errorCount));
                }
            }
        }
    }
}
#endif

using System.Collections.Generic;
using PlayerLoopSystemInjector.Core;
using UnityEngine.UIElements;

namespace PlayerLoopSystemInjector.Editor
{
    public sealed class HookView : VisualElement
    {
        private readonly PlayerLoopHook hook;
        private readonly SystemRow hookRow;
        private readonly List<SystemRow> subRows = new();
        private readonly List<SubSystemInfo> subSystems = new();

        public HookView(PlayerLoopHook hook)
        {
            this.hook = hook;

            hookRow = new SystemRow(hook.Owner);
            Add(hookRow);

            ReadSubSystems();
            foreach (SubSystemInfo subSystem in subSystems)
            {
                SystemRow row = new(subSystem.type);
                row.AddToClassList("system-row--sub");
                subRows.Add(row);
                Add(row);
            }

            schedule.Execute(Refresh).Every(PlayerLoopWindow.RefreshIntervalMS);
        }

        private void Refresh()
        {
            hookRow.ShowStats(hook.AverageMilliseconds, hook.ErrorCount);

            ReadSubSystems();
            for (int i = 0; i < subRows.Count; i++)
                subRows[i].ShowStats(subSystems[i].averageMilliseconds, subSystems[i].errorCount);
        }

        private void ReadSubSystems()
        {
            subSystems.Clear();
            hook.SubSystems?.GetSubSystems(subSystems);
        }
    }
}
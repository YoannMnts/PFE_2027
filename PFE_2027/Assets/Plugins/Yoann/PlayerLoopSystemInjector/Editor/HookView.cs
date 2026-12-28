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
        private VisualElement header;
        
        public HookView(PlayerLoopHook hook)
        {
            this.hook = hook;
            hookRow = new SystemRow(hook.Owner);

            ReadSubSystems();
            if (subSystems.Count > 0)
                Add(CreateFoldout());
            else
                Add(hookRow);

            schedule.Execute(Refresh).Every(PlayerLoopWindow.RefreshIntervalMS);
        }

        private void Refresh()
        {
            hookRow.ShowStats(hook.AverageMilliseconds, hook.ErrorCount);

            ReadSubSystems();
            if (subSystems.Count <= 0)
                return;

            int errorCount = hook.ErrorCount;
            for (int i = 0; i < subRows.Count; i++)
            {
                subRows[i].ShowStats(subSystems[i].averageMilliseconds, subSystems[i].errorCount);
                errorCount += subSystems[i].errorCount;
            }
            
            header.EnableInClassList("system-row--error", errorCount > 0);
        }

        private void ReadSubSystems()
        {
            subSystems.Clear();
            hook.SubSystems?.GetSubSystems(subSystems);
        }

        private Foldout CreateFoldout()
        {
            Foldout foldout = new() { viewDataKey = $"sub-systems-{hook.Owner.FullName}" };
            foldout.AddToClassList("hook-foldout");

            header = foldout.Q<Toggle>(className: Foldout.toggleUssClassName);
            header.Add(hookRow);

            foreach (SubSystemInfo subSystem in subSystems)
            {
                SystemRow row = new(subSystem.type);
                subRows.Add(row);
                foldout.Add(row);
            }

            return foldout;
        }
    }
}
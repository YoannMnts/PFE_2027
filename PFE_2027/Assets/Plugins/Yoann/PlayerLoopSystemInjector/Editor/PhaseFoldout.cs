using System;
using System.Collections.Generic;
using System.Linq;
using PlayerLoopSystemInjector.Core;
using UnityEngine.LowLevel;
using UnityEngine.UIElements;

namespace PlayerLoopSystemInjector.Editor
{
    internal sealed class PhaseFoldout : Foldout
    {
        private readonly LoopType loopType;
        private List<PlayerLoopHook> shownHooks;
        private string filter = string.Empty;

        public PhaseFoldout(LoopType loopType)
        {
            this.loopType = loopType;
            AddToClassList("phase");
            viewDataKey = $"player-loop-{loopType}";

            Show(PlayerLoopReader.GetHooks(loopType));
            schedule.Execute(Refresh).Every(PlayerLoopWindow.RefreshIntervalMS);
        }

        public void SetFilter(string newFilter)
        {
            filter = newFilter;
            ApplyFilter();
        }

        private void Refresh()
        {
            List<PlayerLoopHook> hooks = PlayerLoopReader.GetHooks(loopType);

            // Same hooks in the same order: the rows stay as they are
            if (!hooks.SequenceEqual(shownHooks))
                Show(hooks);
        }

        private void Show(List<PlayerLoopHook> hooks)
        {
            shownHooks = hooks;
            text = $"{loopType} ({hooks.Count})";

            Clear();
            foreach (PlayerLoopHook hook in hooks)
                Add(new HookView(hook));

            if (hooks.Count == 0)
                Add(new Label("No system"));

            // The new rows don't know the current search
            ApplyFilter();
        }

        private void ApplyFilter() => this.Query<SystemRow>().ForEach(row => row.ApplyFilter(filter));
    }
}
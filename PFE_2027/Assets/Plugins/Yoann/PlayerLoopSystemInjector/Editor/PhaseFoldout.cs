using System;
using System.Collections.Generic;
using System.Linq;
using PlayerLoopSystemInjector.Core;
using UnityEngine.UIElements;

namespace PlayerLoopSystemInjector.Editor
{
    internal sealed class PhaseFoldout : Foldout
    {

        private readonly LoopType loopType;
        private List<Type> shownSystems;

        public PhaseFoldout(LoopType loopType)
        {
            this.loopType = loopType;
            AddToClassList("phase");

            Show(PlayerLoopReader.GetSystems(loopType));

            // The PlayerLoop has no event to tell that it changed: we have to look at it regularly
            schedule.Execute(Refresh).Every(PlayerLoopWindow.RefreshIntervalMS);
        }

        private void Refresh()
        {
            List<Type> systems = PlayerLoopReader.GetSystems(loopType);

            // Same systems in the same order: the rows stay as they are
            if (!systems.SequenceEqual(shownSystems))
                Show(systems);
        }

        private void Show(List<Type> systems)
        {
            shownSystems = systems;
            text = $"{loopType} ({systems.Count})";

            Clear();
            foreach (Type system in systems)
                Add(new SystemRow(system));

            if (systems.Count == 0)
                Add(new Label("No system"));
        }
    }
}
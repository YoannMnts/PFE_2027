using System.Threading;
using Helteix.Tools.Phases;
using UnityEngine;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Generations
{
    public class GenerateInteractablePhase : Phase
    {
        public readonly CrossRoadGameModeContext context;

        public GenerateInteractablePhase(CrossRoadGameModeContext context)
        {
            this.context = context;
        }

        protected override async Awaitable ExecuteNoResult(CancellationToken token)
        {
            await Awaitable.MainThreadAsync();
        }
    }
}
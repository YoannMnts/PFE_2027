using Helteix.Tools.Phases;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Generations
{
    public class GenerateInteractablePhase : PhaseCompletionSource<bool>
    {
        public readonly CrossRoadGameModeContext context;

        public GenerateInteractablePhase(CrossRoadGameModeContext context)
        {
            this.context = context;
        }
    }
}
using Helteix.Tools.Phases;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Generations
{
    //a faire sauter => pas de clear des instance mais clear des runtimes 
    // a faire dans le NpcGenerator
    public class CleanupPhase : PhaseCompletionSource<bool>
    {
        public readonly CrossRoadGameModeContext context;
        
        public CleanupPhase(CrossRoadGameModeContext context)
        {
            this.context = context;
        }
        
    }
}
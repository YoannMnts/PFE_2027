using Helteix.Tools.Phases;
using PFE.Core.Area;
using PFE.Gameplay.Areas;


namespace PFE.Gameplay.CrossRoadGameModes.Phases.Generations
{
    // The result is the instantiated map, then passed to the GenerateNpcPhase.
    public class GenerateAreaPhase : PhaseCompletionSource<IRuntimeArea>
    {
        public readonly CrossRoadGameModeContext context;
        public readonly IAreaData areaData;

        public GenerateAreaPhase(CrossRoadGameModeContext context, IAreaData areaData)
        {
            this.context = context;
            this.areaData = areaData;
        }
    }
}

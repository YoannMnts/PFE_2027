using System.Threading;
using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Area;
using PFE.Gameplay.Areas;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Generations
{
    public class GenerateNpcPhase : PhaseCompletionSource<bool>
    {
        public readonly IAreaData currentArea;
        public readonly IRuntimeArea area;
        public readonly CrossRoadGameModeContext gameModeContext;

        public GenerateNpcPhase(CrossRoadGameModeContext gameModeContext, IAreaData currentArea, IRuntimeArea area)
        {
            this.currentArea = currentArea;
            this.area = area;
            this.gameModeContext = gameModeContext;
        }
        

        protected override Awaitable Initialize(CancellationToken token)
        {
            
            return base.Initialize(token);
        }
    }
}

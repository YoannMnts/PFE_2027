using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Area;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires;

namespace PFE.Gameplay.Areas
{
    public partial class CampfireArea : IArea<CampfireAreaData>
    {
        public async Awaitable LaunchPhase(CampfireAreaData data, CrossRoadGameModeContext context)
        {
            var campfirePhase = new CampfirePhase(context, data);
            await campfirePhase.Run();         
        }
    }
}
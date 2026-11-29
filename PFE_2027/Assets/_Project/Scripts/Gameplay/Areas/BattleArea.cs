using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Area;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.CrossRoadGameModes.Phases.Battles;

namespace PFE.Gameplay.Areas
{
    public partial class BattleArea : IArea<RoadAreaData>
    {
        public async Awaitable LaunchPhase(RoadAreaData data, CrossRoadGameModeContext context)
        {
            var battlePhase = new BattlePhase(context, data);
            await battlePhase.Run();
        }
    }
}